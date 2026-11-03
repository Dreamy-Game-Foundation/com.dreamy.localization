# Runtime API — 0.2.0 migration

Public service async methods now return UniTask instead of Task. Add the UniTask package and use `AsTask()` only at a boundary that explicitly needs Task. Existing await call sites continue to work. CancellationToken is accepted for initialization, locale switching and asset lookup. String lookup currently keeps its params-arguments signature.

`ILocalizationService` now extends IDisposable. The composition owner must dispose the service to cancel its lifetime and unsubscribe Unity events. Initialization is shared; cancelling one caller's wait does not cancel another caller. A failed initialization can be retried. Locale switching preloads configured string tables, persists once, commits the locale and publishes one notification. Same-locale requests do not notify again. UI binding updates may complete in later frames.

`ILocalePreferenceStore` is the single persistence boundary. PlayerPrefs is the default; inject a custom store at construction when the host owns settings elsewhere. The host must keep one service owner for the Unity Localization backend.

`DreamyLocalization` is an optional facade. Configure explicitly or use LocalizationBootstrap. Replacing a configured service requires `Reset(expectedService)` first; resetting does not dispose an externally owned instance. Bootstrap disposes only the service it created. A game-owned installer can use dependency injection and its own service registry directly.

Profile fallback locale is used for missing string entry lookup. Imported locales also contain Unity fallback metadata so UI bindings use the same fallback. OnDemand uses Unity Localization's cache; Preload loads required string tables before initialization/locale commit. Retained and ReleaseWhenUnused are explicitly rejected until consumer lease ownership is implemented.

Assets returned by GetAssetAsync are borrowed from Unity Localization's database cache. Do not independently release its operation handles through another loader. Consumer lease support and a complete asset-table authoring pipeline remain outside the string pilot.

Bindings subscribe on enable and unsubscribe on disable. Assign Smart String arguments before enabling the content. The generic variable registry remains separate from Unity persistent variables; use binding SetArguments for the current pilot.

The sandbox profile explicitly enables UseDefaultSmartFormatterAtRuntime. On Unity 6000.4.12f1 with Localization 1.5.8, a cold settings reload was observed to deserialize default source/formatter extension slots as null. This opt-in reconstructs Unity defaults after backend initialization and before preload/bindings; leave it disabled when using custom serialized formatter extensions.
