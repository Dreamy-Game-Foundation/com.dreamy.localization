using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
namespace Dreamy.Localization
{
    [DefaultExecutionOrder(-10000)]
    public sealed class LocalizationBootstrap : MonoBehaviour
    {
        [SerializeField] private DreamyLocalizationProfile profile;
        [SerializeField] private bool initializeOnAwake = true;
        [SerializeField] private bool persistAcrossScenes = true;
        private LocalizationService ownedService;
        private void Awake()
        {
            if (DreamyLocalization.IsConfigured) { enabled = false; return; }
            if (persistAcrossScenes) DontDestroyOnLoad(gameObject);
            ownedService = new LocalizationService(profile);
            DreamyLocalization.Configure(ownedService);
            if (initializeOnAwake) Initialize().Forget();
        }
        private async UniTaskVoid Initialize()
        {
            try { await ownedService.InitializeAsync(this.GetCancellationTokenOnDestroy()); }
            catch (OperationCanceledException) { }
            catch (Exception e) { Debug.LogException(e, this); }
        }
        private void OnDestroy()
        {
            if (ownedService == null) return;
            DreamyLocalization.Reset(ownedService);
            ownedService.Dispose();
        }
    }
}
