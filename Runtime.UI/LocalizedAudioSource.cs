using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace Dreamy.Localization.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class LocalizedAudioSource : MonoBehaviour, ILocalizationBindingSetup
    {
        [SerializeField] private AudioSource target;
        [SerializeField] private LocalizedAudioClip localizedClip = new();
        [SerializeField] private AudioClip fallback;
        [SerializeField, HideInInspector] private bool fallbackCaptured;
        private readonly LocalizedAssetSubscription<AudioClip> subscription = new();
        public AudioSource Target { get { ResolveTarget(); return target; } }
        public AudioClip Fallback => fallback;
        public bool HasCapturedFallback => fallbackCaptured;
        public LocalizedAudioClip AssetReference { get => localizedClip; set => SetReference(value); }

        private void Awake() => EnsureSetup();
        private void OnValidate() => EnsureSetup();
        private void OnEnable() { EnsureSetup(); Refresh(); }
        private void OnDisable() => subscription.Unbind();
        private void OnDestroy() => subscription.Unbind();
        private void ResolveTarget() { if (target == null) target = GetComponent<AudioSource>(); }
        private void EnsureSetup()
        {
            localizedClip ??= new LocalizedAudioClip();
            ResolveTarget();
            if (fallbackCaptured) return;
            if (fallback != null) fallbackCaptured = true;
            else CaptureFallback();
        }
        public void Reset()
        {
            target = GetComponent<AudioSource>();
            CaptureFallback();
        }
        public void CaptureFallback()
        {
            ResolveTarget();
            if (target == null) return;
            fallback = target.clip;
            fallbackCaptured = true;
        }
        public void SetTarget(AudioSource value, bool captureFallback = true)
        {
            var previous = target;
            target = value;
            ResolveTarget();
            if (captureFallback && (!ReferenceEquals(previous, target) || !HasCapturedFallback)) CaptureFallback();
            Refresh();
        }
        public void SetFallback(AudioClip value)
        {
            fallback = value;
            fallbackCaptured = true;
            if (Application.isPlaying && isActiveAndEnabled && localizedClip.IsEmpty) ApplyFallback();
        }
        public void ApplyFallback() { ResolveTarget(); if (target != null) target.clip = fallback; }
        public void SetReference(LocalizedAudioClip reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            subscription.Unbind();
            localizedClip = reference;
            Refresh();
        }
        public void SetReference(string table, string entry) => SetReference((TableReference)table, (TableEntryReference)entry);
        public void SetReference(LocalizationKey key) => SetReference(key.Table, key.Entry);
        public void SetReference(TableReference table, TableEntryReference entry)
        {
            EnsureSetup();
            subscription.Unbind();
            localizedClip.SetReference(table, entry);
            Refresh();
        }
        public void Configure(AudioSource value, LocalizationKey key, AudioClip fallbackValue)
        {
            subscription.Unbind();
            target = value;
            ResolveTarget();
            fallback = fallbackValue;
            fallbackCaptured = true;
            localizedClip ??= new LocalizedAudioClip();
            localizedClip.SetReference(key.Table, key.Entry);
            Refresh();
        }
        public void ClearReference() => SetReference(new LocalizedAudioClip());
        public void Refresh()
        {
            EnsureSetup();
            subscription.Unbind();
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            ApplyFallback();
            if (localizedClip.IsEmpty) return;
            subscription.Bind(localizedClip, () => this != null && isActiveAndEnabled, Apply);
        }
        private void Apply(AudioClip value)
        {
            ResolveTarget();
            if (target != null) target.clip = value != null ? value : fallback;
        }
    }
}
