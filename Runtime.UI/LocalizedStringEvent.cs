using UnityEngine;
using UnityEngine.Events;

namespace Dreamy.Localization.UI
{
    [DisallowMultipleComponent]
    public sealed class LocalizedStringEvent : LocalizedStringBinding
    {
        [SerializeField] private UnityEvent<string> valueChanged = new();

        public UnityEvent<string> ValueChanged => valueChanged;

        // Event components have no text target to inspect; fallback is set explicitly.
        public override void Reset() => base.Reset();

        protected override void Apply(string value)
        {
            this.valueChanged.Invoke(value);
        }
    }
}
