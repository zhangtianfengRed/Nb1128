# Independent review — accepted within static/offline scope

Reviewer: `/root/review_restore`, independent of `/root/hero_editor` and `/root/implement_assets`.

## Findings

No unresolved blocking finding in the frozen code. This is static/offline acceptance, **not** Unity compilation, window interaction, import, save/rollback or GPU rendering acceptance.

Fixed during review:

- Persistence failure could previously leave an update referring to unsaved dependencies: `PersistOwned`, imported texture checks and pre/post-commit persistent visual checks now reject that condition. The store keeps byte backups of Prefab/Recipe/meta, detects external modifications, checks output GUID/root fileID and restores original bytes on commit exceptions. Restore failures remain explicit. A post-commit browser error is reported separately from a failed save.
- Legacy SaveAs no longer unconditionally enables Update Current. Versions below 4 remain copy-only. Loading standalone JSON cannot silently attach an unrelated output as an update target.
- Texture export/preview now reads the effective applied image rather than the original baseline. JPEG uses independent byte decoding; layout identity serializes numeric rect/pivot fields without culture-sensitive text. ColorBlockSprite factors follow its actual shader rather than multiplying ignored tint channels again.

## Reviewed behavior

- Existing-work discovery requires an actual generated animated Prefab, matching same-folder Recipe, character/controller and persistent identity. Thirteen current recipe/output sets are present. Loading is recipe reconstruction; arbitrary output-node edits are not reverse-engineered. Authored Source is retained as input and never overwritten.
- Update and SaveAs are distinct. Dependencies are persisted into a fresh per-work revision/new folder before committing the target. Backups use `.bytes`, not discoverable `_Animated.prefab` names. Existing dependencies are retained. Preview registration occurs after commit; battle inline copies are not silently synchronized.
- Old palette remains a compatibility backend; color-block controls are removed. Texture override applies last. Saved recipes reference newly persisted private input crops, so editing the external imported image cannot mutate an already-saved work. Cleanup destroys transient objects only.
- Encoded body `_MainTex` and animation frames are untouched. Body replacement uses `_PartTex`; original alpha/SDF and encoded lighting remain. Plain Sprite replacement preserves the original alpha texture through ColorBlockSprite; material/vertex RGB factors are handled according to the actual shaders. Unsupported multi-texture Sprite and nonuniform vertex-color cases are rejected rather than presented as fully editable.
- Head masks come from selected native Helmet subtree alpha contributions. Native samples without that evidence have no invented independent head slot. Head/body masks are complementary. Valid native mesh UVs remain unchanged; known constant-UV custom meshes are cloned only on replacement, with deterministic planar UV and no vertex/index/transform mutation.

## Evidence

- Final independent `reviewer_check.py`: **7958 baseline files**, **7956 unchanged**, only authorized `BadNorthHeroCreator.cs` and `GeneratedHeroes/README.md` changed, **0 missing**. The original snapshots were not refreshed. All existing generated resources/recipes/metas, source art, Preview and captured battle/Ref files remain protected. New helpers/metas are additions, not changes to baseline assets.
- `reviewer_uv_checker.py`: 12 real serialized custom weapon meshes, triangle-interior checker samples support multiple colors under the implemented projection.
- `reviewer_shield_uv.py`: 12 native shield meshes, unchanged actual UVs and actual 256² Palette dimensions, triangle-interior checker samples support painted detail. This is stronger than UV min/max alone.
- Read and visually inspected `texture-head-body-mask-fixture.png` and its results: five actual helmets; head-only/body-only/both cases preserve alpha and unselected regions; private crop reload matches. This fixture is implementation-owned Python evidence cross-checked against the C# formula, not execution of C#.
- Read the two added asset-resource standard rules; private inputs/effective export/alpha protection and triangle-level UV evidence accurately reflect the implementation and limitations.

## Remaining boundaries

No Unity was launched, no compilation or real save/failure transaction was executed, and no Git operation was performed by this reviewer. Human Editor verification remains necessary for import/serialization, controls, full animation appearance and save/reload. Gamma only; exported PNG is 8-bit and clamps HDR RGB. Native UVs may share surfaces, head edits preserve the selected shape, and the planar custom layout is not an arbitrary unwrap. These limitations are documented rather than counted as runtime PASS.
