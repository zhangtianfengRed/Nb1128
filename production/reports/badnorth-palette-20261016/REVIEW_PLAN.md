# Independent palette review plan — source/read-only phase

Reviewer: review_restore, independent from implementation. Scope narrowed by user: create new palette characters in the assembler; existing works keep their original appearance. No portrait, Unity launch, compilation, or Git publication.

## Required isolation

Protected current snapshot:6062 existing non-code/non-JSON assets (including every current material/shader/prefab/image/import meta and the newly delivered variants/banner assets);50 existing JSON files recorded separately, including7 generated recipes. Files are recorded under reviewer-old-*-baseline.json. Existing scene/catalog registration may only change if explicitly required and separately listed; never silently exempt materials, shaders, prefabs or original textures.

New behavior must opt in through newly generated lookup/material or a separate new shader. Do not change existing shared shader defaults or retrofit Priest. Current BattleUnitTint is separate gameplay instance coloring; do not alter that behavior to implement editor color choices. Preserve old recipe semantics rather than reinterpreting their existing tint values as new replacement colors.

## Source facts and risks

ColoredCharacter _MainTex RG encodes lookup coordinates, B supplies the scalar1+encoded.b, and A supplies an SDF. _PartTex contains color plus its own SDF alpha. Neither encoded RG nor either alpha is ordinary display color. Color replacement must operate after identifying lookup colors/regions, never by editing encoded sprite RGBA as paint.

Current creator has several multiplication paths: source sprite color during BakeLookup, bodyTint/equipmentTint on material _Tint, and runtime _BattleTint. Replacing blue with white must not still multiply white by original blue afterward. A new replacement layer needs a well-defined position in this chain; preserving legacy behavior for old recipes is a separate contract.

Do not label arbitrary palette bins as skin/cloth/metal without source ownership evidence. Same RGB in disconnected anatomical parts is not automatically separable; if per-region controls are promised, masks must actually distinguish them. Antialiasing and interpolated colors must not become hundreds of meaningless user controls or get mapped by unstable nearest-color ties. Palette ordering/keys must remain deterministic across save/load and rebake.

## Acceptance matrix

1. Default identity: disabled/no-change palette gives original lookup RGBA byte-for-byte when the implementation permits a no-op copy; rendered samples for representative encoded frames match the prior shader math. New shader defaults must not touch old materials. Record gamma/linear handling explicitly rather than treating PNG byte equality as proof of Unity color-space equality.
2. Pure replacement: one chosen source block set to white has no inherited chromatic cast in its interior; saturated red/green test colors reach their intended target hue. If retaining shading, retain only documented scalar modulation, not original RGB hue. Preserve source encoded-B modulation.
3. Isolation: change one block, compare actual mask ownership; other blocks are bit-identical except documented compositing boundary pixels. Test two adjacent, similar-color blocks and any disconnected same-color regions claimed separately editable.
4. Edge/shadow: original lookup alpha/SDF, encoded alpha and transparent RGB required for edge reconstruction remain intact. Source sampling, canvas/pivot/PPU/offset and atlas bounds remain unchanged. Shadow/Godray renderers remain outside body lookup targets.
5. Save/load: new per-block selections persist through unique-output creation and recipe reload, with persistent texture/material/shader references and no transient objects; closing the window cannot remove rendered data. A second clone cannot recolor the first.
6. Broad source modes: test native lookup and composed hero/minion lookup, at least one equipment sprite and mesh if they are supported by the implementation. Expose controls only for actually supported active color blocks, not empty labels.
7. Preservation: final rehash all protected current assets and existing recipe JSON. Any scene/catalog addition is reported separately, not described as all files unchanged.

No final result yet. Python/source-math reference comparisons are offline evidence, not actual C# editor execution or shader compilation.
