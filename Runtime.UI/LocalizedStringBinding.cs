using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Dreamy.Localization.UI
{
    public abstract class LocalizedStringBinding : MonoBehaviour, ILocalizationBindingSetup
    {
        // Keep field names and ownership stable for existing scene/prefab references.
        [SerializeField] private LocalizedString localizedString = new();
        [SerializeField] private string fallback;
        [SerializeField, HideInInspector] private bool fallbackCaptured;

        private LocalizedString subscribedReference;
        private LocalizedString.ChangeHandler changeHandler;
        private int bindingVersion;
        protected LocalizedString Reference => localizedString;
        public LocalizedString StringReference
        {
            get => localizedString;
            set => SetReference(value);
        }
        public string Fallback => fallback;
        public bool HasCapturedFallback => fallbackCaptured;

        protected virtual void Awake() => EnsureSetup();
        protected virtual void OnValidate() => EnsureSetup();
        protected virtual void OnEnable() { EnsureSetup(); Bind(); }
        protected virtual void OnDisable() => Unbind();
        protected virtual void OnDestroy() => Unbind();
        protected virtual void ResolveTarget() { }
        protected virtual bool TryReadTarget(out string value) { value = null; return false; }

        /// <summary>Unity authoring callback and explicit setup API. Retains the localization key and listeners.</summary>
        public virtual void Reset()
        {
            ResolveTarget();
            CaptureFallback();
        }

        public void CaptureFallback()
        {
            ResolveTarget();
            if (!TryReadTarget(out var value)) return;
            fallback = value;
            fallbackCaptured = true;
        }

        protected void EnsureSetup()
        {
            localizedString ??= new LocalizedString();
            ResolveTarget();
            if (fallbackCaptured) return;
            // An authored legacy fallback wins over automatic capture.
            if (fallback != null && fallback.Length > 0) fallbackCaptured = true;
            else CaptureFallback();
        }

        public void SetFallback(string value)
        {
            fallback = value;
            fallbackCaptured = true; // An explicitly empty fallback is intentional.
            if (Application.isPlaying && isActiveAndEnabled && localizedString.IsEmpty) ApplyFallback();
        }

        public void ApplyFallback()
        {
            ResolveTarget();
            Apply(fallback);
        }

        public void SetReference(LocalizedString reference)
        {
            if (reference == null) throw new ArgumentNullException(nameof(reference));
            Unbind();
            localizedString = reference;
            EnsureSetup();
            Bind();
        }

        public void SetReference(string table, string entry) => SetReference((TableReference)table, (TableEntryReference)entry);
        public void SetReference(LocalizationKey key) => SetReference(key.Table, key.Entry);
        public void SetReference(TableReference table, TableEntryReference entry)
        {
            EnsureSetup();
            Unbind();
            localizedString.SetReference(table, entry); // Atomic: never load a new table with an old entry.
            Bind();
        }

        public void Configure(LocalizationKey key, string fallbackValue, params object[] arguments)
        {
            EnsureSetup();
            Unbind();
            fallback = fallbackValue;
            fallbackCaptured = true;
            localizedString.Arguments = arguments;
            localizedString.SetReference(key.Table, key.Entry);
            Bind();
        }

        public void ClearReference() => SetReference(new LocalizedString());
        public void SetArguments(params object[] arguments)
        {
            EnsureSetup();
            localizedString.Arguments = arguments;
            Refresh();
        }

        public void Refresh()
        {
            EnsureSetup();
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (localizedString.IsEmpty) { ApplyFallback(); return; }
            if (subscribedReference != localizedString) Bind();
            else localizedString.RefreshString();
        }

        private void Bind()
        {
            Unbind();
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            ApplyFallback();
            if (localizedString.IsEmpty) return;
            var expected = localizedString;
            var version = bindingVersion;
            subscribedReference = expected;
            changeHandler = value =>
            {
                if (this == null || version != bindingVersion || !isActiveAndEnabled || !ReferenceEquals(subscribedReference, expected)) return;
                var handle = expected.CurrentLoadingOperationHandle;
                bool missing = handle.IsValid() && handle.IsDone && handle.Status == AsyncOperationStatus.Succeeded && handle.Result.Entry == null;
                Apply(missing || string.IsNullOrEmpty(value) ? fallback : value);
            };
            subscribedReference.StringChanged += changeHandler;
        }

        private void Unbind()
        {
            bindingVersion++;
            if (subscribedReference != null && changeHandler != null) subscribedReference.StringChanged -= changeHandler;
            subscribedReference = null;
            changeHandler = null;
        }
        protected abstract void Apply(string value);
    }
}
