using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Dreamy.Localization
{
    public interface ILocalizationService : IDisposable
    {
        bool IsInitialized { get; }

        string CurrentLocaleCode { get; }

        IReadOnlyList<string> AvailableLocaleCodes { get; }

        event Action<string> LocaleChanged;

        UniTask InitializeAsync(CancellationToken cancellationToken = default);

        UniTask<bool> SetLocaleAsync(string localeCode, CancellationToken cancellationToken = default);

        UniTask<string> GetStringAsync(LocalizationKey key, params object[] arguments);

        UniTask<T> GetAssetAsync<T>(LocalizationKey key, CancellationToken cancellationToken = default) where T : UnityEngine.Object;
    }
}
