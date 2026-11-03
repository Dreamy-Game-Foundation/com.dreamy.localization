using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Dreamy.Localization.Editor.Json
{
    public sealed class LocalizationJsonImportPlan
    {
        internal readonly LocalizationJsonImportProfile Profile;
        internal readonly string Fingerprint;
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Locales { get; }
        public int EntryCount => Locales[Profile.SourceLocale].Count;
        internal LocalizationJsonImportPlan(LocalizationJsonImportProfile profile, string fingerprint,
            Dictionary<string, IReadOnlyDictionary<string, string>> locales)
        { Profile = profile; Fingerprint = fingerprint; Locales = new ReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>(locales); }
    }

    public static class LocalizationJsonImporter
    {
        private const string AddressableRoot = "Assets/AddressableAssetsData";
        public static LocalizationJsonImportPlan Preview(LocalizationJsonImportProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var output = profile.OutputDirectory.TrimEnd('/');
            if (!output.StartsWith("Assets/", StringComparison.Ordinal) || output.Contains("..") || output.Contains('\\') || output.Length < 12)
                throw new ArgumentException("OutputDirectory must be a dedicated folder inside Assets.");
            if (string.IsNullOrWhiteSpace(profile.Table)) throw new ArgumentException("Table is required.");
            var locales = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
            foreach (var file in profile.LocaleFiles)
            {
                if (file == null) throw new FormatException("json.missing_file");
                var path = AssetDatabase.GetAssetPath(file);
                if (Path.GetExtension(path) != ".json") throw new FormatException($"json.extension: {path}");
                var code = Path.GetFileNameWithoutExtension(path);
                var culture = CultureInfo.GetCultureInfo(code);
                if (string.IsNullOrEmpty(culture.Name) || culture.Name != code) throw new FormatException($"json.locale_code: {path}");
                try { locales.Add(code, LocalizationJson.Parse(File.ReadAllText(path))); }
                catch (Exception e) { throw new FormatException($"{path}: {e.Message}", e); }
            }
            if (!locales.TryGetValue(profile.SourceLocale, out var source) || !locales.ContainsKey(profile.FallbackLocale))
                throw new FormatException("json.source_or_fallback_locale_missing");
            var existing = LocalizationEditorSettings.GetStringTableCollections().FirstOrDefault(c => c.TableCollectionName == profile.Table);
            if (existing != null && !AssetDatabase.GetAssetPath(existing).StartsWith(profile.OutputDirectory + "/", StringComparison.Ordinal))
                throw new InvalidOperationException("json.foreign_table_collection");
            foreach (var locale in LocalizationEditorSettings.GetLocales().Where(l => locales.ContainsKey(l.Identifier.Code)))
                if (!AssetDatabase.GetAssetPath(locale).StartsWith(profile.OutputDirectory + "/", StringComparison.Ordinal))
                    throw new InvalidOperationException($"json.foreign_locale: {locale.Identifier.Code}; import into its owning directory.");
            var smart = new HashSet<string>(profile.SmartKeys, StringComparer.Ordinal);
            foreach (var locale in locales)
            {
                try { LocalizationJson.Validate(source, locale.Value, smart); }
                catch (Exception e) { throw new FormatException($"{locale.Key}: {e.Message}", e); }
            }
            return new LocalizationJsonImportPlan(profile, Fingerprint(profile), locales);
        }

        public static void Apply(LocalizationJsonImportPlan plan)
        {
            if (plan == null) throw new ArgumentNullException(nameof(plan));
            var profile = plan.Profile;
            if (plan.Fingerprint != Fingerprint(profile)) throw new InvalidOperationException("json.stale_import_plan: preview again.");
            var before = Snapshot(profile);
            var backup = "Library/DreamyLocalization/ImportBackups/" + Guid.NewGuid().ToString("N");
            foreach (var file in before)
            {
                var destination = Path.Combine(backup, file.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.WriteAllBytes(destination, file.Value);
            }
            var previousSettings = LocalizationEditorSettings.ActiveLocalizationSettings;
            try
            {
                Directory.CreateDirectory(profile.OutputDirectory);
                AssetDatabase.Refresh();
                if (previousSettings == null)
                {
                    var settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, profile.OutputDirectory + "/LocalizationSettings.asset");
                    LocalizationEditorSettings.ActiveLocalizationSettings = settings;
                }
                var activeSettings = LocalizationEditorSettings.ActiveLocalizationSettings;
                if (AssetDatabase.GetAssetPath(activeSettings).StartsWith(profile.OutputDirectory + "/", StringComparison.Ordinal))
                {
                    activeSettings.GetStringDatabase().UseFallback = true;
                    EditorUtility.SetDirty(activeSettings);
                }
                var locales = new List<Locale>();
                foreach (var code in plan.Locales.Keys.OrderBy(c => c, StringComparer.Ordinal))
                {
                    var locale = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == code);
                    if (locale == null)
                    {
                        locale = Locale.CreateLocale(code);
                        AssetDatabase.CreateAsset(locale, profile.OutputDirectory + "/Locale-" + code + ".asset");
                        LocalizationEditorSettings.AddLocale(locale);
                    }
                    locales.Add(locale);
                }
                var fallback = locales.Single(l => l.Identifier.Code == profile.FallbackLocale);
                foreach (var locale in locales.Where(l => l != fallback))
                {
                    var metadata = locale.Metadata.GetMetadata<FallbackLocale>();
                    if (metadata == null) locale.Metadata.AddMetadata(new FallbackLocale(fallback));
                    else metadata.Locale = fallback;
                    EditorUtility.SetDirty(locale);
                }
                var collection = LocalizationEditorSettings.GetStringTableCollections()
                    .FirstOrDefault(c => c.TableCollectionName == profile.Table);
                if (collection == null) collection = LocalizationEditorSettings.CreateStringTableCollection(profile.Table, profile.OutputDirectory, locales);
                // A collection with the same name must belong to this import target.
                if (!AssetDatabase.GetAssetPath(collection).StartsWith(profile.OutputDirectory + "/", StringComparison.Ordinal))
                    throw new InvalidOperationException("json.foreign_table_collection: choose a distinct table name.");
                foreach (var locale in locales)
                {
                    var table = (StringTable)(collection.GetTable(locale.Identifier) ?? collection.AddNewTable(locale.Identifier));
                    foreach (var pair in plan.Locales[locale.Identifier.Code])
                    {
                        var entry = table.GetEntry(pair.Key);
                        if (entry == null) entry = table.AddEntry(pair.Key, pair.Value);
                        else if (entry.Value != pair.Value) entry.Value = pair.Value;
                        entry.IsSmart = profile.SmartKeys.Contains(pair.Key);
                    }
                    EditorUtility.SetDirty(table);
                }
                collection.SetPreloadTableFlag(true);
                EditorUtility.SetDirty(collection.SharedData);
                EditorUtility.SetDirty(collection);
                foreach (var folder in new[] { profile.OutputDirectory, AddressableRoot })
                    foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
                    {
                        var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                        if (asset != null) AssetDatabase.SaveAssetIfDirty(asset);
                    }
            }
            catch
            {
                // All affected on-disk roots were captured before mutation, including Addressables configuration.
                foreach (var file in Snapshot(profile).Keys.Except(before.Keys).OrderByDescending(p => p.Length))
                    if (File.Exists(file)) File.Delete(file);
                foreach (var file in before)
                { Directory.CreateDirectory(Path.GetDirectoryName(file.Key)); File.WriteAllBytes(file.Key, file.Value); }
                AssetDatabase.Refresh();
                LocalizationEditorSettings.ActiveLocalizationSettings = previousSettings;
                Debug.LogError($"Localization import failed. Original files restored; recovery copy: {backup}");
                throw;
            }
        }

        private static Dictionary<string, byte[]> Snapshot(LocalizationJsonImportProfile profile)
        {
            var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var folder in new[] { profile.OutputDirectory, AddressableRoot })
            {
                if (Directory.Exists(folder)) foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories)) files[path.Replace('\\', '/')] = File.ReadAllBytes(path);
                if (File.Exists(folder + ".meta")) files[folder + ".meta"] = File.ReadAllBytes(folder + ".meta");
            }
            const string buildSettings = "ProjectSettings/EditorBuildSettings.asset";
            if (File.Exists(buildSettings)) files[buildSettings] = File.ReadAllBytes(buildSettings);
            return files;
        }
        private static string Fingerprint(LocalizationJsonImportProfile profile)
        {
            using var hash = SHA256.Create();
            var builder = new StringBuilder(EditorJsonUtility.ToJson(profile));
            foreach (var file in profile.LocaleFiles)
                builder.Append(File.ReadAllText(AssetDatabase.GetAssetPath(file)));
            foreach (var file in Snapshot(profile).OrderBy(f => f.Key, StringComparer.Ordinal))
                builder.Append(file.Key).Append(Convert.ToBase64String(hash.ComputeHash(file.Value)));
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString())));
        }
        [MenuItem("Dreamy/Localization/Validate Selected JSON Profile")]
        private static void ValidateSelected()
        { var plan = Preview(Selection.activeObject as LocalizationJsonImportProfile); Debug.Log($"Localization valid: {plan.Locales.Count} locales, {plan.EntryCount} keys. No assets changed."); }
        [MenuItem("Dreamy/Localization/Import Selected JSON Profile")]
        private static void ImportSelected() => Apply(Preview(Selection.activeObject as LocalizationJsonImportProfile));
    }
}
