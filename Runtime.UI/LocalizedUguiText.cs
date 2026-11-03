using UnityEngine.UI;
using UnityEngine;

namespace Dreamy.Localization.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedUguiText : LocalizedStringBinding
    {
        [SerializeField] private Text target;
        public Text Target { get { ResolveTarget(); return target; } }

        protected override void ResolveTarget()
        {
            if (target == null) target = GetComponent<Text>();
        }
        protected override bool TryReadTarget(out string value)
        {
            ResolveTarget();
            value = target != null ? target.text : null;
            return target != null;
        }
        public override void Reset()
        {
            target = GetComponent<Text>();
            base.Reset();
        }
        public void SetTarget(Text value, bool captureFallback = true)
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
