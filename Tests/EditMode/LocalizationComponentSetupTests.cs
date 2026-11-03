using System;
using Dreamy.Localization.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Dreamy.Localization.Tests
{
    public sealed class LocalizationComponentSetupTests
    {
        private GameObject owner;
        private Texture2D texture;
        private Sprite sprite;
        private AudioClip clip;
        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("Authored target");
            texture = new Texture2D(2, 2);
            sprite = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);
            clip = AudioClip.Create("Authored clip", 64, 1, 8000, false);
        }
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(owner);
            Object.DestroyImmediate(sprite); Object.DestroyImmediate(texture); Object.DestroyImmediate(clip);
        }
        [Test]
        public void TmpResetFindsTargetCapturesTextAndKeepsKey()
        {
            var text = owner.AddComponent<TextMeshProUGUI>(); text.text = "Authored title";
            var binding = owner.AddComponent<LocalizedTmpText>();
            binding.SetReference("UI", "title"); binding.Reset();
            Assert.That(binding.Target, Is.SameAs(text)); Assert.That(binding.Fallback, Is.EqualTo("Authored title"));
            Assert.That(binding.StringReference.TableEntryReference.Key, Is.EqualTo("title"));
            text.text = "Translated title"; binding.Refresh();
            Assert.That(binding.Fallback, Is.EqualTo("Authored title"));
            binding.ApplyFallback(); Assert.That(text.text, Is.EqualTo("Authored title"));
        }
        [Test]
        public void UguiResetCapturesText()
        {
            var text = owner.AddComponent<Text>(); text.text = "Authored label";
            var binding = owner.AddComponent<LocalizedUguiText>(); binding.Reset();
            Assert.That(binding.Target, Is.SameAs(text)); Assert.That(binding.Fallback, Is.EqualTo("Authored label"));
        }
        [Test]
        public void ImageResetCapturesSpriteAndSupportsReferenceApi()
        {
            var image = owner.AddComponent<Image>(); image.sprite = sprite;
            var binding = owner.AddComponent<LocalizedImage>(); binding.Reset();
            Assert.That(binding.Target, Is.SameAs(image)); Assert.That(binding.Fallback, Is.SameAs(sprite));
            binding.SetReference(new LocalizationKey("Artwork", "logo"));
            Assert.That(binding.AssetReference.TableEntryReference.Key, Is.EqualTo("logo"));
            image.sprite = null; binding.ApplyFallback(); Assert.That(image.sprite, Is.SameAs(sprite));
            binding.ClearReference(); Assert.That(binding.AssetReference.IsEmpty, Is.True);
        }
        [Test]
        public void SpriteRendererResetCapturesSprite()
        {
            var renderer = owner.AddComponent<SpriteRenderer>(); renderer.sprite = sprite;
            var binding = owner.AddComponent<LocalizedSpriteRenderer>(); binding.Reset();
            Assert.That(binding.Target, Is.SameAs(renderer)); Assert.That(binding.Fallback, Is.SameAs(sprite));
            binding.SetReference("Artwork", "logo");
            Assert.That(binding.AssetReference.TableEntryReference.Key, Is.EqualTo("logo"));
        }
        [Test]
        public void AudioResetCapturesClipWithoutPlaying()
        {
            var audio = owner.AddComponent<AudioSource>(); audio.clip = clip; audio.playOnAwake = false;
            var binding = owner.AddComponent<LocalizedAudioSource>(); binding.Reset();
            Assert.That(binding.Target, Is.SameAs(audio)); Assert.That(binding.Fallback, Is.SameAs(clip));
            binding.SetReference("Voice", "welcome");
            Assert.That(binding.AssetReference.TableEntryReference.Key, Is.EqualTo("welcome"));
            Assert.That(audio.isPlaying, Is.False);
        }
        [Test]
        public void StringEventResetPreservesListenersAndExplicitFallback()
        {
            var binding = owner.AddComponent<LocalizedStringEvent>(); string received = null;
            binding.ValueChanged.AddListener(value => received = value);
            binding.SetFallback("Event fallback"); binding.Reset(); binding.ApplyFallback();
            Assert.That(received, Is.EqualTo("Event fallback"));
        }
        [Test]
        public void ExplicitEmptyFallbackIsNotRecaptured()
        {
            var text = owner.AddComponent<TextMeshProUGUI>(); text.text = "Authored text";
            var binding = owner.AddComponent<LocalizedTmpText>();
            binding.SetFallback(""); binding.Refresh();
            Assert.That(binding.HasCapturedFallback, Is.True); Assert.That(binding.Fallback, Is.Empty);
        }
        [Test]
        public void ExplicitNullAssetFallbackIsNotRecaptured()
        {
            var image = owner.AddComponent<Image>(); image.sprite = sprite;
            var binding = owner.AddComponent<LocalizedImage>(); binding.SetFallback(null);
            binding.Refresh();
            Assert.That(binding.Fallback, Is.Null); Assert.That(binding.HasCapturedFallback, Is.True);
        }
        [Test]
        public void LegacySerializedFallbackWinsAndFieldNamesArePreserved()
        {
            owner.AddComponent<TextMeshProUGUI>().text = "Authored text";
            var binding = owner.AddComponent<LocalizedTmpText>();
            var serialized = new SerializedObject(binding);
            Assert.That(serialized.FindProperty("target"), Is.Not.Null);
            Assert.That(serialized.FindProperty("localizedString"), Is.Not.Null);
            serialized.FindProperty("fallback").stringValue = "Existing prefab fallback";
            serialized.FindProperty("fallbackCaptured").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            binding.Refresh();
            Assert.That(binding.Fallback, Is.EqualTo("Existing prefab fallback"));
        }
        [Test]
        public void SetTargetCapturesNewTargetOnlyWhenRequested()
        {
            owner.AddComponent<TextMeshProUGUI>().text = "Original";
            var binding = owner.AddComponent<LocalizedTmpText>();
            var other = new GameObject("External target");
            try
            {
                var text = other.AddComponent<TextMeshProUGUI>(); text.text = "External";
                binding.SetTarget(text, captureFallback: false);
                Assert.That(binding.Target, Is.SameAs(text)); Assert.That(binding.Fallback, Is.EqualTo("Original"));
                binding.CaptureFallback(); Assert.That(binding.Fallback, Is.EqualTo("External"));
                Object.DestroyImmediate(text); // Unity fake-null must resolve to the component on the owner.
                Assert.That(binding.Target, Is.SameAs(owner.GetComponent<TMP_Text>()));
            }
            finally { Object.DestroyImmediate(other); }
        }
        [Test]
        public void AssigningSameTargetDoesNotCaptureTranslatedText()
        {
            var text = owner.AddComponent<TextMeshProUGUI>(); text.text = "Original";
            var binding = owner.AddComponent<LocalizedTmpText>(); binding.Reset();
            text.text = "Translated"; binding.SetTarget(text);
            Assert.That(binding.Fallback, Is.EqualTo("Original"));
            var other = new GameObject("Asset owner");
            try
            {
                var target = other.AddComponent<SpriteRenderer>(); target.sprite = sprite;
                var assetBinding = other.AddComponent<LocalizedSpriteRenderer>(); assetBinding.Reset();
                target.sprite = null; assetBinding.SetTarget(target);
                Assert.That(assetBinding.Fallback, Is.SameAs(sprite));
            }
            finally { Object.DestroyImmediate(other); }
        }
        [Test]
        public void ConfigureSupportsKeyFallbackAndArgumentsBeforeEnable()
        {
            owner.AddComponent<TextMeshProUGUI>();
            var binding = owner.AddComponent<LocalizedTmpText>();
            binding.Configure(new LocalizationKey("UI", "coins"), "Coins", new { amount = 12 });
            Assert.That(binding.StringReference.TableReference.TableCollectionName, Is.EqualTo("UI"));
            Assert.That(binding.StringReference.Arguments.Count, Is.EqualTo(1));
            Assert.That(binding.Fallback, Is.EqualTo("Coins"));
            Assert.Throws<ArgumentNullException>(() => binding.SetReference((UnityEngine.Localization.LocalizedString)null));
        }
    }
}
