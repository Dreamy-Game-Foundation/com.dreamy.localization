using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Dreamy.Localization
{
    public sealed class LocalizationService : ILocalizationService
    {
        private readonly DreamyLocalizationProfile profile;
        private readonly ILocalePreferenceStore preferenceStore;
        private readonly SemaphoreSlim localeChangeLock = new(1, 1);
        private readonly List<string> availableLocaleCodes = new();
        private Task initializationTask;
        private readonly CancellationTokenSource lifetime = new();
        private bool disposed;
        private bool changing;
        private string publishedLocale;
        public bool IsChanging => changing;
        public Exception LastError { get; private set; }

        public LocalizationService(
            DreamyLocalizationProfile profile,
            ILocalePreferenceStore preferenceStore = null)
        {
            this.profile = profile;
            this.preferenceStore = preferenceStore ??
                new PlayerPrefsLocalePreferenceStore(profile != null
                    ? profile.PreferenceKey
                    : null);
        }

        public bool IsInitialized { get; private set; }

        public string CurrentLocaleCode =>
            LocalizationSettings.SelectedLocale != null
                ? LocalizationSettings.SelectedLocale.Identifier.Code
                : string.Empty;

        public IReadOnlyList<string> AvailableLocaleCodes => this.availableLocaleCodes;

        public event Action<string> LocaleChanged;

        public async UniTask InitializeAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            // Task is internal shared state: callers can cancel their wait without cancelling other callers.
            if (initializationTask == null || initializationTask.IsFaulted || initializationTask.IsCanceled)
                initializationTask = InitializeInternalAsync();
            await initializationTask.AsUniTask().AttachExternalCancellation(cancellationToken);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            lifetime.Cancel();
            LocalizationSettings.SelectedLocaleChanged -= HandleSelectedLocaleChanged;
            LocaleChanged = null;
            IsInitialized = false;
            lifetime.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(LocalizationService));
        }

        private async UniTask PreloadAsync(Locale locale, CancellationToken token)
        {
            if (profile == null) return;
            foreach (var table in profile.Tables)
            {
                if (table.Policy == LocalizationTableLoadPolicy.OnDemand) continue;
                if (table.Policy != LocalizationTableLoadPolicy.Preload)
                    throw new NotSupportedException($"Table policy {table.Policy} requires consumer leases; use OnDemand or Preload.");
                await AsyncOperationTask.Await(LocalizationSettings.StringDatabase.GetTableAsync(table.Table, locale))
                    .AsUniTask().AttachExternalCancellation(token);
            }
        }

        public async UniTask<bool> SetLocaleAsync(string localeCode, CancellationToken cancellationToken = default)
        {
            await InitializeAsync(cancellationToken);
            var ownerToken = lifetime.Token;
            using var request = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ownerToken);
            await localeChangeLock.WaitAsync(request.Token).AsUniTask();
            try
            {
                ThrowIfDisposed();
                var matched = LocaleCodeMatcher.Match(localeCode, availableLocaleCodes, profile != null ? profile.Locales : null);
                var locale = FindLocale(matched);
                if (locale == null) return false;
                if (LocalizationSettings.SelectedLocale == locale) return true;
                changing = true;
                LastError = null;
                // Load and persist before commit. Failed/cancelled requests keep the old selected locale.
                await PreloadAsync(locale, request.Token);
                request.Token.ThrowIfCancellationRequested();
                preferenceStore.SetLocale(locale.Identifier.Code);
                LocalizationSettings.SelectedLocale = locale;
                PublishLocale(locale.Identifier.Code);
                return true;
            }
            catch (Exception exception) { LastError = exception; throw; }
            finally { changing = false; localeChangeLock.Release(); }
        }

        public async UniTask<string> GetStringAsync(
            LocalizationKey key,
            params object[] arguments)
        {
            ValidateKey(key);
            await this.InitializeAsync();

            var locale = LocalizationSettings.SelectedLocale;
            var result = await AsyncOperationTask.Await(LocalizationSettings.StringDatabase.GetTableEntryAsync(key.Table, key.Entry, locale));
            ThrowIfDisposed();
            if (result.Entry == null && profile != null)
                result = await AsyncOperationTask.Await(LocalizationSettings.StringDatabase.GetTableEntryAsync(key.Table, key.Entry, FindLocale(profile.FallbackLocaleCode)));
            ThrowIfDisposed();
            if (result.Entry == null) throw new InvalidOperationException($"localization.missing_entry: {key}, requested={locale?.Identifier.Code}");
            return result.Entry.GetLocalizedString(result.Table.LocaleIdentifier.CultureInfo, arguments);
        }

        // Assets are borrowed from Unity Localization's database cache; consumers must not release its handles.
        public async UniTask<T> GetAssetAsync<T>(LocalizationKey key, CancellationToken cancellationToken = default)
            where T : UnityEngine.Object
        {
            ValidateKey(key);
            await InitializeAsync(cancellationToken);
            var handle = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<T>(key.Table, key.Entry);
            var result = await AsyncOperationTask.Await(handle).AsUniTask().AttachExternalCancellation(cancellationToken);
            ThrowIfDisposed();
            return result;
        }

        private async Task InitializeInternalAsync()
        {
            await AsyncOperationTask.Await(LocalizationSettings.InitializationOperation).AsUniTask().AttachExternalCancellation(lifetime.Token);
            ThrowIfDisposed();
            // Apply only after the backend has loaded its settings asset. Preserve custom formatters by default.
            if (profile != null && profile.UseDefaultSmartFormatterAtRuntime)
                LocalizationSettings.StringDatabase.SmartFormatter = UnityEngine.Localization.SmartFormat.Smart.CreateDefaultSmartFormat();
            this.availableLocaleCodes.Clear();

            foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
            {
                this.availableLocaleCodes.Add(locale.Identifier.Code);
            }

            if (availableLocaleCodes.Count == 0) throw new InvalidOperationException("localization.no_locales");
            var initialCode = this.ResolveInitialLocaleCode();
            var initialLocale = this.FindLocale(initialCode);
            if (initialLocale != null)
            {
                await PreloadAsync(initialLocale, lifetime.Token);
                ThrowIfDisposed();
                LocalizationSettings.SelectedLocale = initialLocale;
            }

            LocalizationSettings.SelectedLocaleChanged +=
                this.HandleSelectedLocaleChanged;
            publishedLocale = CurrentLocaleCode;
            this.IsInitialized = true;
        }

        private void HandleSelectedLocaleChanged(Locale locale)
        {
            if (locale == null)
            {
                return;
            }

            var localeCode = locale.Identifier.Code;
            if (disposed || changing || localeCode == publishedLocale) return;
            this.preferenceStore.SetLocale(localeCode);
            PublishLocale(localeCode);
        }

        private void PublishLocale(string code)
        {
            if (publishedLocale == code) return;
            publishedLocale = code;
            if (LocaleChanged == null) return;
            foreach (Action<string> callback in LocaleChanged.GetInvocationList())
                try { callback(code); } catch (Exception e) { Debug.LogException(e); }
        }

        private string ResolveInitialLocaleCode()
        {
            if (this.preferenceStore.TryGetLocale(out var persistedCode))
            {
                var persistedMatch = LocaleCodeMatcher.Match(
                    persistedCode,
                    this.availableLocaleCodes,
                    this.profile != null ? this.profile.Locales : null);
                if (persistedMatch != null)
                {
                    return persistedMatch;
                }
            }

            if (LocalizationSettings.SelectedLocale != null)
            {
                return LocalizationSettings.SelectedLocale.Identifier.Code;
            }

            if (this.profile != null)
            {
                var configuredMatch = LocaleCodeMatcher.Match(
                    this.profile.DefaultLocaleCode,
                    this.availableLocaleCodes,
                    this.profile.Locales);
                if (configuredMatch != null)
                {
                    return configuredMatch;
                }
            }

            return this.availableLocaleCodes.Count > 0
                ? this.availableLocaleCodes[0]
                : null;
        }

        private Locale FindLocale(string localeCode)
        {
            if (string.IsNullOrWhiteSpace(localeCode))
            {
                return null;
            }

            foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (string.Equals(
                        locale.Identifier.Code,
                        localeCode,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return locale;
                }
            }

            return null;
        }

        private static void ValidateKey(LocalizationKey key)
        {
            if (!key.IsValid)
            {
                throw new ArgumentException(
                    "Localization key must contain both table and entry names.",
                    nameof(key));
            }
        }
    }
}
