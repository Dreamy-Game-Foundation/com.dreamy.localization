# JSON per locale

JSON is the primary string authoring format. Each file is a flat UTF-8 object mapping stable keys to strings, named by canonical locale code (for example en.json and vi.json). Source and fallback locales must exist and have complete key coverage.

Create a JSON Import Profile with `Dreamy/Localization/JSON Import Profile`. Assign locale TextAssets, source/fallback codes, a dedicated output folder and table name. List Smart String keys explicitly. Select the profile and use `Dreamy/Localization/Validate Selected JSON Profile` or `Import Selected JSON Profile`.

Preview rejects invalid JSON, duplicate properties, empty/non-string values, missing/extra keys and incompatible Smart String selectors. The same Unity SmartFormat parser is used for nested and numeric placeholders. Apply rejects stale plans, preserves existing shared entry IDs, keeps orphan entries and updates existing tables. It will reject a locale or table already owned by a different output directory.

Import mutates Unity Localization and Addressables assets in the Editor. JSON is not loaded as a second runtime database. Existing files in the generated output, Addressables folder and EditorBuildSettings are backed up before apply under Library/DreamyLocalization/ImportBackups. On failure the importer restores captured files; retain the backup for manual recovery if an Editor crash interrupts import. Forced mid-apply rollback/crash recovery has not yet been tested.

In the sandbox, select `Assets/_Project/Localization/Production/Profiles/JsonImport.asset`. Source files are in `Assets/_Project/Localization/Production/Source/`. The generated `DreamyGame` table is used by both Settings and the localization test scene.
