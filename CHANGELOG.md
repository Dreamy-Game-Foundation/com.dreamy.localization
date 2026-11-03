# Changelog

## [Unreleased]

## [0.2.0] - 2026-11-03

Source version prepared locally; no version tag or published release created.

### Added

- Add the asset-only Country Flags sample: 271 verified MIT-licensed rounded 256px PNG Sprites, pinned source manifest and editable locale-to-country mapping.

- JSON-per-locale parsing and exact key/Smart String selector validation, immutable read-only preview and guarded Unity String Table import with preserved shared entry IDs, fallback metadata, preload flags and file backups.
- Reset, automatic target/fallback setup and public SetTarget/SetFallback/SetReference/Configure/ClearReference/Refresh APIs across text and asset bindings; text arguments and explicit capture/apply fallback support.
- Editable Production Starter: 12 locale JSON files, licensed full-source Latin/CJK/Thai fonts, TMP fallbacks, import/runtime profiles, bootstrap and localized label prefabs for use in game scenes.
- Optional Settings Integration sample with a reusable ISettingsLanguageGateway adapter and an Editor tool to bind the imported Settings prefab to a table/font. Settings remains an optional consumer, not a mandatory package dependency.
- Package setup, ownership/customization, upgrade, lifecycle and sample documentation, plus focused JSON/component regression coverage.

### Changed

- **Breaking:** service async methods return UniTask instead of Task; initialization, locale switching and asset lookup accept CancellationToken. GetStringAsync retains its params-arguments signature.
- **Breaking:** ILocalizationService extends IDisposable. Composition roots must dispose owned services and unsubscribe/unregister owned dependencies.
- Make per-locale JSON the primary string authoring workflow while retaining legacy CSV parser/writer/validator APIs.
- Support shared/retryable initialization, serialized locale changes, string table preload, persisted locale preference and deduplicated commit notifications.
- Normalize package author to Dreamy Game Studio, package type/license metadata and JSON-focused keywords; preserve existing dependency minimums and serialized fields/GUIDs.

### Fixed

- Atomically replace table/entry references, detach old callbacks and guard stale/destroyed binding owners.
- Preserve legacy and intentionally empty/null fallbacks; assigning the same target no longer captures translated output.
- Dispose only bootstrap-owned instances and guard facade replacement; document database-owned asset cache handles and unsupported table retention policies.
- Offer an opt-in default SmartFormatter rebuild after Unity backend initialization to handle observed cold settings deserialization on Unity 6000.4.12f1 / Localization 1.5.8.

### Validation

- Sandbox and independent consumer receipts are maintained in the sandbox evidence folder. The 12-language test scene, Settings UI changes and game bootstrap integration belong to their owning host/Settings sources; they are not hidden dependencies of this package.
- Player/device release gates and complete asset-table/rollback coverage remain open; the new source version does not claim those gates passed.

### Removed

- Remove the documentation-only Basic Localization placeholder sample and its package manifest entry. Use Production Starter for reusable assets.

## [0.1.0] - 2026-06-19

### Added

- Initial Unity 6 UPM package structure.
- Runtime localization contracts and default service.
- Typed localization keys and locale preference storage.
- TMP and UGUI text bindings.
- Versioned CSV parser, writer, and validation domain.
- EditMode CSV tests.
