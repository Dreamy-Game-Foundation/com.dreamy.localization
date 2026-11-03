# Customization and long-term updates

## Ownership

Treat Runtime, Runtime.UI, Editor, asmdefs and package.json as package-owned code. Keep consumer-specific changes out of the UPM cache. Engine fixes belong in the package repository with versioning/migration notes.

Import Production Starter into Assets and move the whole folder, preserving .meta, to a game-owned location such as Assets/Game/Localization. That copy is allowed to change: JSON, locale list, fonts/source files/TMP fallbacks, atlases, profiles, prefabs, persistence keys and optional integration code. The supplied runtime prefabs are usable game assets, not a required demo scene.

Generated Unity Tables belong to the game's selected import output directory. JSON remains authoritative. Do not move generated tables/locale assets to another directory without updating ownership/references and the import profile together.

## Package update

1. Record the package commit/version and review CHANGELOG for public API or serialization changes.
2. Update the package reference; preserve the game-owned Assets folder and its .meta files.
3. Do not reimport a sample over customized assets. Compare the new Samples~ source with the imported copy and port required changes deliberately.
4. For a side-by-side comparison, use a disposable project or text diff. Importing another copy of the same sample into one project can duplicate GUIDs or sample assembly names.
5. Revalidate/import JSON, compile, test missing gateway/locale fallback and run a language switch on representative game UI/fonts.

Package upgrades do not merge or update imported sample scripts automatically. In particular, the Settings Integration adapter/tool and the Settings Feature views copied into Assets must be reviewed when upgrading their packages.

## Production choices

Replace starter translations and review them with native speakers. Keep stable keys when changing text. Edit all locales for a new key and validate Smart String selectors before import.

The starter includes a full Noto CJK SC source and Thai/Latin sources so future text can be added to dynamic atlases. Choose locale-specific CJK typography, fallback order, atlas sizes and build font inclusion for the game. Retain the accompanying licenses when replacing or redistributing fonts. The sandbox test font subset is separate and is not the production starter's source font.

Run JSON import before a player content/build pipeline. Build Unity Localization/Addressables content using the game's build settings. Initialize one localization service owner before constructing the Settings language gateway; dispose the gateway before disposing its service.
