using TMPro;
using UnityEngine;

namespace Dreamy.Localization.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedTmpText : LocalizedStringBinding
    {
        [SerializeField] private TMP_Text target;
        public TMP_Text Target { get { ResolveTarget(); return target; } }

        protected override void ResolveTarget()
        {
            if (target == null) target = GetComponent<TMP_Text>();
        }
        protected override bool TryReadTarget(out string value)
        {
            ResolveTarget();
            value = target != null ? target.text : null;
            return target != null;
        }
        public override void Reset()
        {
            target = GetComponent<TMP_Text>();
            base.Reset();
        }
        public void SetTarget(TMP_Text value, bool captureFallback = true)
        {
            var previous = target;
            target = value;
            ResolveTarget();
            if (captureFallback && (!ReferenceEquals(previous, target) || !HasCapturedFallback)) CaptureFallback();
            Refresh();
        }
        protected override void Apply(string value)
        {
            ResolveTarget();
            if (target != null) target.text = value;
        }
    }
}
