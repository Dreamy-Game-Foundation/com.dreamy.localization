using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Dreamy.Localization.UI
{
    // Non-serialized lifecycle helper. Concrete components retain their existing serialized fields.
    internal sealed class LocalizedAssetSubscription<T> where T : UnityEngine.Object
    {
        private LocalizedAsset<T> reference;
        private LocalizedAsset<T>.ChangeHandler handler;
        private int version;
        public void Bind(LocalizedAsset<T> value, Func<bool> isActive, Action<T> apply)
        {
            Unbind();
            var expected = version;
            reference = value;
            handler = asset =>
            {
                if (expected == version && isActive()) apply(asset);
            };
            reference.AssetChanged += handler;
        }
        public void Unbind()
        {
            version++;
            if (reference != null && handler != null) reference.AssetChanged -= handler;
            reference = null;
            handler = null;
        }
    }
}
