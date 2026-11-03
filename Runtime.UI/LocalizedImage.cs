using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UI;

namespace Dreamy.Localization.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class LocalizedImage : MonoBehaviour, ILocalizationBindingSetup
    {
        [SerializeField] private Image target;
        [SerializeField] private LocalizedSprite localizedSprite = new();
        [SerializeField] private Sprite fallback;
        [SerializeField, HideInInspector] private bool fallbackCaptured;
        private readonly LocalizedAssetSubscription<Sprite> subscription = new();
        public Image Target { get { ResolveTarget(); return target; } }
        public Sprite Fallback => fallback;
        public bool HasCapturedFallback => fallbackCaptured;
        public LocalizedSprite AssetReference { get => localizedSprite; set => SetReference(value); }

        private void Awake() => EnsureSetup();
        private void OnValidate() => EnsureSetup();
        private void OnEnable() { EnsureSetup(); Refresh(); }
        private void OnDisable() => subscription.Unbind();
        private void OnDestroy() => subscription.Unbind();
        private void ResolveTarget() { if (target == null) target = GetComponent<Image>(); }
        private void EnsureSetup()
        {
            localizedSprite ??= new LocalizedSprite();
            ResolveTarget();
            if (fallbackCaptured) return;
            if (fallback != null) fallbackCaptured = true;
            else CaptureFallback();
        }
        public void Reset()
        {
            target = GetComponent<Image>();
            CaptureFallback();
        }
        public void CaptureFallback()
        {
            ResolveTarget();
            if (target == null) return;
            fallback = target.sprite;
            fallbackCaptured = true;
        }
        public void SetTarget(Image value, bool captureFallback = true)
        {
            var previous = target;
            target = value;
            ResolveTarget();
            if (captureFallback && (!ReferenceEquals(previous, target) || !HasCapturedFallback)) CaptureFallback();
            Refresh();
        }
        public void SetFallback(Sprite value)
        {
            fallback = value;
            fallbackCaptured = true;
            if (Application.isPlaying && isActiveAndEnabled && localizedSprite.IsEmpty) ApplyFallback();
        }
        public void ApplyFallback() { ResolveTarget(); if (target != null) target.sprite = fallback; }
        public void SetReference(LocalizedSprite reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            subscription.Unbind();
            localizedSprite = reference;
            Refresh();
        }
        public void SetReference(string table, string entry) => SetReference((TableReference)table, (TableEntryReference)entry);
        public void SetReference(LocalizationKey key) => SetReference(key.Table, key.Entry);
        public void SetReference(TableReference table, TableEntryReference entry)
        {
            EnsureSetup();
            subscription.Unbind();
            localizedSprite.SetReference(table, entry);
            Refresh();
        }
        public void Configure(Image value, LocalizationKey key, Sprite fallbackValue)
        {
            subscription.Unbind();
            target = value;
            ResolveTarget();
            fallback = fallbackValue;
            fallbackCaptured = true;
            localizedSprite ??= new LocalizedSprite();
            localizedSprite.SetReference(key.Table, key.Entry);
            Refresh();
        }
        public void ClearReference() => SetReference(new LocalizedSprite());
        public void Refresh()
        {
            EnsureSetup();
            subscription.Unbind();
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            ApplyFallback();
            if (localizedSprite.IsEmpty) return;
            subscription.Bind(localizedSprite, () => this != null && isActiveAndEnabled, Apply);
        }
        private void Apply(Sprite value)
        {
            ResolveTarget();
            if (target != null) target.sprite = value != null ? value : fallback;
        }
    }
}
