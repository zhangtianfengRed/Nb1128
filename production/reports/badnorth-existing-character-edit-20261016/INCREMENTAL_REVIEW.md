# Incremental independent review

Reviewer: `/root/review_restore`, different from implementation owners. Review remains open while texture override integration is in progress.

## Findings

- Fixed in current Creator: persistence used unchecked `CreateAsset`, which can fail through Unity error reporting without an exception. `PersistOwned` now verifies the object is persistent at its intended new path; composed texture import also rejects null. Final dependency closure still needs inspection once texture override is integrated.
- Fixed: SaveAs of a legacy recipe had unconditionally enabled Update Current. Current code derives permission from the persisted recipe version.

## Evidence so far

`reviewer_check.py` compares the original frozen 6348-file baseline (not recaptured). Current result: only Creator source changed among those files; no missing files. It also inventories 13 same-folder recipe/output sets. This is filesystem evidence, not Unity execution.

The new store limits update targets to GeneratedHeroes matching `_Animated.prefab` and same-folder Recipe, verifies BadNorthCharacter/controller and stable root identity, rejects external modifications, and snapshots prefab/recipe/meta bytes before commit. Revision dependencies have no `_Animated.prefab`, avoiding Preview discovery of staged candidates. Catch restores original bytes; a restore failure is surfaced rather than reported as success.

## Remaining review scope

Texture editing scope now replaces the color-block UI. Preserve old recipe palette data for reconstruction, then apply explicit texture override last. Export must show current appearance; encoded body `_MainTex` must never be exposed as ordinary RGBA art. Verify dimensions/alpha/layout constraints, source isolation, persistent override references, reload behavior and no double palette application. Original library/source/material/importer and all existing generated assets remain protected.

No Unity launch, compilation, Editor Save/Load execution, or runtime interaction has been performed. Final acceptance must retain that boundary.

## Additional scope, 17:18

- Head replacement must use evidenced native lookup regions and preserve outside-mask bytes; no detached static head nodes or invented compatibility.
- Custom Mage/short-weapon meshes with constant UV and 1x1 white texture cannot support drawn detail by merely replacing the texture. Approved adaptation is instance-only mesh clone with deterministic planar UV and an editable 256 texture; original vertex/index/transform data and source mesh assets must remain exact. Independent acceptance requires triangle-interior checker samples with different RGB, not just nonzero UV range. Valid existing UVs must remain unchanged. Persist and reload the cloned mesh with its texture.
- Color-block controls are removed from UI; old palette data remains a compatibility backend. Export after reconstruction, then explicit edited image applies last.
