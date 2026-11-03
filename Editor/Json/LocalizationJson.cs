using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine.Localization.SmartFormat;

namespace Dreamy.Localization.Editor.Json
{
    public static class LocalizationJson
    {
        public static IReadOnlyDictionary<string, string> Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("json.empty_document");
            using var reader = new JsonTextReader(new StringReader(json.TrimStart('\uFEFF')));
            var token = JToken.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            if (reader.Read()) throw new FormatException("json.trailing_content");
            if (token is not JObject obj || obj.Count == 0) throw new FormatException("json.expected_nonempty_object");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in obj.Properties())
            {
                if (string.IsNullOrWhiteSpace(entry.Name) || entry.Name != entry.Name.Trim())
                    throw new FormatException($"json.invalid_key: {entry.Name}");
                if (entry.Value.Type != JTokenType.String || string.IsNullOrWhiteSpace((string)entry.Value))
                    throw new FormatException($"json.expected_nonempty_string: {entry.Name}");
                values.Add(entry.Name, (string)entry.Value);
            }
            return new ReadOnlyDictionary<string, string>(values);
        }

        public static void Validate(IReadOnlyDictionary<string, string> source,
            IReadOnlyDictionary<string, string> translation, ISet<string> smartKeys)
        {
            var missing = source.Keys.Except(translation.Keys, StringComparer.Ordinal).ToArray();
            var extra = translation.Keys.Except(source.Keys, StringComparer.Ordinal).ToArray();
            if (missing.Length + extra.Length > 0)
                throw new FormatException($"json.key_coverage: missing=[{string.Join(",", missing)}] extra=[{string.Join(",", extra)}]");
            foreach (var key in smartKeys)
            {
                if (!source.ContainsKey(key)) throw new FormatException($"json.unknown_smart_key: {key}");
                // Use the same SmartFormat parser as Unity Localization, including nested format clauses.
                var formatter = Smart.CreateDefaultSmartFormat();
                var left = formatter.Parser.ParseFormat(source[key], formatter.GetNotEmptyFormatterExtensionNames());
                var right = formatter.Parser.ParseFormat(translation[key], formatter.GetNotEmptyFormatterExtensionNames());
                try
                {
                    var a = Selectors(left); var b = Selectors(right);
                    if (!a.SetEquals(b)) throw new FormatException($"json.placeholder_mismatch: {key}");
                }
                finally { left.ReleaseToPool(); right.ReleaseToPool(); }
            }
        }

        private static HashSet<string> Selectors(UnityEngine.Localization.SmartFormat.Core.Parsing.Format format)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in format.Items)
            {
                if (item is not UnityEngine.Localization.SmartFormat.Core.Parsing.Placeholder p) continue;
                result.Add(string.Join(".", p.Selectors.Select(s => s.RawText)));
                if (p.Format != null) result.UnionWith(Selectors(p.Format));
            }
            return result;
        }
    }
}
