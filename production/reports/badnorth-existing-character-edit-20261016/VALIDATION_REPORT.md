# Existing character editing and single-part images

## Scope and implementation

The assembler now discovers generated works and their same-folder recipes, restores their authored source and legacy colors, and separates Update Current from Save As. Multiple existing character samples expose only compatible headwear/equipment. Extra level/scale controls are folded. The color-block editing panel is removed; old palette data remains a reconstruction input.

Single-part preview/export/replacement applies after reconstruction. Headwear uses the actual compositing contribution mask, not guessed colors or a detached head node. Replacement changes RGB while preserving source alpha/SDF and body animation encoding. Saved recipes reference private persisted input textures. Known custom constant-UV weapons get instance-only planar UVs when a replacement is applied; existing valid native UVs remain unchanged.

Update checks external modification, preserves the output GUID/root identifier, snapshots original Prefab/recipe/meta, and restores on commit failure. New dependencies remain in a work-specific revision. This implements tool behavior only: no existing generated character, source art, animation, Preview scene or battle wrapper was regenerated. Saving a work does not synchronize already-inlined battle visuals.

## Executed evidence

- Root reran `production/scripts/badnorth-existing-edit-verify.py --report`: PASS. It recognizes 13 recipe/output sets and checks source/data contracts. Of 7958 frozen original files, only Creator and the authorized GeneratedHeroes README changed. No original resource missing. This count includes file protection assertions, not 8015 runtime tests.
- Root reran `reviewer_uv_checker.py`: PASS for 12 actual custom meshes. Triangle-interior checker samples contain multiple colors under the proposed UV projection. Geometry and animation are not rewritten by the offline check.
- `equipment-uv-audit.json` inventories native equipment triangle UV areas, including usable native shield faces and degenerate/shared regions.
- Root reran independent `reviewer_shield_uv.py`: PASS for 12 actual shield meshes using unchanged UVs and 256×256 atlas dimensions; interior samples resolve multiple checker colors. This establishes texture detail support on usable faces, not a full independent front/back unwrap.
- `texture-head-body-mask-results.json`: all five real helmet contributions pass head-only, body-only and combined RGB isolation, exact alpha retention, and private crop replay in the offline model. Root inspected the fixture image. This is CPU evidence, not Unity rendering or serialized recipe execution.
- Scoped `git diff --check` for Creator/README passes after restoring LF line endings.
- Independent review and final image fixture results are recorded in REVIEW.md and the asset lane's evidence in this folder.

## Gates and limitations

| Gate | Result | Scope |
|---|---|---|
| 0 — compilation | NOT RUN | User instruction: do not launch Unity or compile |
| 1 — EditMode | NOT RUN | No Unity tests or Console checks |
| 2 — cross-validation | PASS | Limited to static source/data, original-file protection, and offline UV/math evidence |
| 3 — runtime statistics | NOT RUN | No runtime session |

No Unity Editor save/load transaction or failure rollback was executed. Static persistence checks are not proof of Unity serialization/import success. Human acceptance remains required for window usability, sample changes, texture appearance across animation, save/reload and failure reporting. Native atlas layouts may share faces; this is not arbitrary mesh unwrapping. Head image edits preserve the selected hat shape. Output-prefab node edits are not reverse-engineered into recipes. Legacy recipes are copy-only.

## Workflow and standardization

Implementation lanes: hero_editor and implement_assets. Independent reviewer: review_restore. User handoff is HANDOFF.md. Asset-resource standard now requires private image inputs/effective export and actual UV detail-bearing evidence. Retrospective: production/retros/badnorth-existing-character-edit-20261016.md. No Git commit/push or deployment was performed.
