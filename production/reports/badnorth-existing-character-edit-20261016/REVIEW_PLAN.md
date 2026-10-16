# Independent review — existing generated character editing

Owner review_restore; hero_editor owns implementation. Baseline captured once: 6348 existing BadNorth files plus original Creator/Build text. This tool change must not itself update any saved character/library/scene. No Unity, compilation or Git operations.

## Acceptance

- Existing-work list and prefab selection resolve an actual tool-generated animated output with its matching Recipe. Reject source Base, original library and arbitrary unrelated prefabs. Show actionable missing/invalid recipe errors without changing the current loaded work.
- Load all reconstruction fields including version migration, native unit, authoredSource, body/head/level/equipment/banners and stable palette choices. Track the loaded work identity independently from the editable display name. Dirty selection changes must not silently destroy unsaved edits.
- Distinguish explicit Update Current from Save As. Updating keeps the existing output/meta GUID and external references; Save As creates a distinct output. Never implicitly overwrite a different folder because the name changed.
- Protect original authoredSource and shared dependencies. Prefer new owned revision assets and a staged candidate before replacing the output; do not mutate existing referenced materials/textures in place while still constructing the candidate.
- Save failure restores original prefab, Recipe and meta byte state. AssetDatabase failures/null results must be detected, not treated as success. Cleanup must not delete persistent original resources or unrelated files. Once committed, UI registration failure should not falsely imply that the old work was restored.
- Temporary/staging/retired `_Animated.prefab` files must not become extra Preview/browser entries through recursive discovery. Preview registration should happen only after a coherent saved output exists and should preserve unsaved loaded scene changes.
- Window close/Clear must remove only temporary objects. Saved output must remain complete without the window. Repeated updates must retain stable output identity and not lose palette/source references.
- Final baseline check proves existing assets unchanged during development, apart from exact authorized implementation files. Static/offline checks are distinct from unexecuted Unity UI/load/save/rollback/import behavior.
