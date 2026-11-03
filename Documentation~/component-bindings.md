# Component setup and runtime API

The existing components are LocalizedTmpText, LocalizedUguiText, LocalizedStringEvent, LocalizedImage, LocalizedSpriteRenderer and LocalizedAudioSource. Each implements ILocalizationBindingSetup.

## Setup

When added in the Editor, Reset finds the component on the same GameObject and snapshots its authored text, sprite or clip. You can also call Reset manually. It keeps the localization reference and UnityEvent listeners. Reset intentionally captures the current value again; use it while the authored value is shown.

Awake and OnValidate fill a missing target and capture only an unset fallback. An existing serialized fallback is preserved. Explicit empty text or null assets are tracked as intentional. Refresh, language changes and assigning the same target do not replace the fallback snapshot.

LocalizedStringEvent has no target component to inspect; configure its fallback explicitly and subscribe through ValueChanged. TMP binding supports both TMP 3D and uGUI and expects an existing TMP_Text component. Unity cannot instantiate the abstract TMP_Text type through RequireComponent.

## APIs

| Operation | Text components | Asset components |
| --- | --- | --- |
| Automatic setup | Reset(), CaptureFallback() | Reset(), CaptureFallback() |
| Target | Target getter, SetTarget(target, captureFallback: true) | Same, with Image/SpriteRenderer/AudioSource |
| Fallback | Fallback getter, SetFallback(string), ApplyFallback() | Same, with Sprite/AudioClip |
| Key | SetReference(table, entry), SetReference(LocalizationKey) | Same |
| Stable Unity references | SetReference(TableReference, TableEntryReference) | Same |
| Replace reference object | StringReference or SetReference(LocalizedString) | AssetReference or SetReference(LocalizedSprite/LocalizedAudioClip) |
| Batched setup | Configure(key, fallback, arguments) | Configure(target, key, fallback) |
| Arguments | SetArguments(...) | Not applicable |
| Clear / reload | ClearReference(), Refresh() | Same |

Use component SetReference for reassignment, especially when an empty component has not yet subscribed. Configure arguments before enabling a Smart String component. Public setters bind only while the component is active in Play Mode; authoring changes do not start asynchronous localization loading.

```csharp
// The GameObject already contains TextMeshProUGUI or TextMeshPro.
var label = title.GetComponent<LocalizedTmpText>();
label.SetTarget(title, captureFallback: false);
label.Configure(new LocalizationKey("DreamyGame", "demo.reward"),
    "Reward", new { amount = 42 });

// Switch key later without a new-table/old-key intermediate lookup.
label.SetReference("DreamyGame", "settings.title");
label.ApplyFallback();

var imageBinding = icon.GetComponent<LocalizedImage>();
imageBinding.Configure(icon,
    new LocalizationKey("Artwork", "shop.icon"), defaultSprite);
```

SetTarget captures a genuinely new target by default. Pass captureFallback:false when retargeting a pooled view whose fallback has already been configured. CaptureFallback is the explicit overwrite action. Unity destroyed-object references are checked with Unity null semantics and replaced by the component on the owner when available.

Bindings unsubscribe from the old reference before replacement and on disable/destroy. Obsolete callbacks are version-guarded. Asset ownership remains with Unity Localization's loading/cache implementation. These APIs do not play audio automatically or independently release cached assets. Current changes verify setup and fallback ownership; comprehensive real Asset Table load-failure/release coverage remains a separate gate.

The sandbox localization test scene uses a StandaloneSettingsView and direct SettingsPresenter lifecycle. It does not instantiate PanelManager or use UIPanel.Show/Hide. Production SettingsPanel integration is exercised separately in the main game.
