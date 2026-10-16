# Independent builder review — source assessment

Reviewer: /root/review_restore. Implementation owner: /root/hero_editor. Read-only source investigation; no Unity launch/compilation or asset edits.

## Findings requiring implementation coverage

1. **MyHero is a failure specimen, not a known-good baseline.** Visual inspection of its saved Parts.png shows helmet at bottom and clothing/color bands at top. The independently CPU-composed PC_Hero_Example has helmet at top and bands at bottom. Its material samples encoded RG into Parts with positive 128×128 tiling and zero offset. Thus inverted lookup layout changes which body regions are sampled; valid GUID closure does not establish a usable character. Old GPU Bake uses GetGPUProjectionMatrix(..., true) then ReadPixels without explicit platform orientation normalization; this is the suspected mechanism, not a confirmed Unity runtime diagnosis. New bake must compare orientation and output pixels against source-space composition.
2. Old controls expose Skin/Hair/Maille/Padding/Leather/etc, but PartTex library color targets are only Gold, Steel and Guilded. Existing MyHero Recipe has white Skin and gold Maille while the baked lookup retains original blue/gray body bands. Hiding portrait UI alone would leave inert controls. Every offered new color/level/helmet option needs an observed combat-output target and evidence of a visible difference.
3. Source role bodies are animated encoded SpriteRenderer frames (8–19 sprite-key clips per role). Replacing Body.sprite once is overwritten by those curves. Swords/axes/two-handed weapons in these bodies cannot be promised arbitrary exchange by changing an empty Weapon transform. Some assets encode weapon form in the same body lookup/frame system.
4. Bow and Shield are MeshRenderer/MeshFilter attachments, not SpriteRenderer: a SpriteRenderer-only replacement or material-clone loop misses them. Preserve native animated parent paths, pivot/local transform and their mesh/material dependencies.

## Supported source boundary

All 13 PC visual soldier sources must be represented in the compatibility inventory, including English_Standard and Viking variants. Evidence is reviewer-equipment-renderers.json, generated independently by reviewer_equipment.py.

- Three Archer roles have BounceAnim/BowAimer/BowAnim/Bow mesh attachments and aim adapter; retain bow animation/arrow chain.
- English_SwordShield plus Viking_AxeThrower/Berserker/SwordShield have BounceAnim/ShieldAimer/ShieldAnim/Shield mesh attachments.
- English_Spear has a sprite at BounceAnim/SpearAim/SpearAnim/Spear_0 and dedicated spear animation layers.
- English_Standard has flagpole sprite and flag mesh/procedural-source boundary; it is not a universal sword/shield socket.
- Other Onehanded/Twohanded roles have body-encoded appearance and no independent rendered weapon leaf. Selecting an actual source appearance together with its compatible animation family is supported; free cross-family weapons require additional explicit compatibility work.
- PartTex_Spriteshop exposes five real helmet shapes: Pointy, Kettle, Square, Beanie, Round. PC source atlas-derived role appearances are a separate required inventory; these five alone do not establish all native PC helmet coverage.
- Source level groups are Militia 0..0, Veteran 1..2, Elite 2..2. Original MonoHero applies a hero-specific shift/removes militia-only groups; a general soldier builder must not silently label that hero-shift as original soldier tier 0/1/2. Choose and document direct tier semantics appropriate to the new UI.

## Protection and acceptance

reviewer-user-baseline.json protects 41 files: 27 user-modified texture meta files plus current MyHero files. Protection means preserve the user's evidence and edits; it does not certify MyHero functionality. No deletion/replacement of existing source or generated assets is authorized here.

Final review must inspect actual generated combat output for every exposed category; selected equipment across Idle/Run/Attack/Death must remain attached and not reset through sprite curves. Controls unsupported by a chosen native animation family must be restricted with explicit scope. Save material/texture persistence, preview isolation, recipe replay and all existing-source/user-file hashes remain required. This source assessment is not final approval of the implementation.


## Additional source findings

- Native dynamic level variants exist beyond the 13 prefab's initially selected attachments: LevelMesh selects `meshes[max(0,level-1)]` for English Archer and SwordShield (three meshes each); LevelSprite selects the corresponding three Spear and Standard/Flagpole sprites. Exact original references are in reviewer-native-levels.json, read from original PC prefabs; reviewer_native_levels.py reproduces the census across all raw prefabs. Agent.SetLevel calls ILevelComponent implementations. LevelColorer is empty in this PC code; Body's level callback changes movement audio; no raw prefab contains LevelEvent. Those do not add observed equipment variants.
- Do not claim the right half of a 128×128 lookup is a verified weapon-only region. Across every referenced body sprite for all 13 recipients, visible alpha>128 pixels have red encoded coordinate 3..123, thus sampled x=red/255×128 is below 62. No such body pixel samples columns64..127. Preserving the right half is harmless conservation, but does not prove body-encoded weapon preservation. Source palette tile hash/offsets are recorded in reviewer-lookup-baseline.json; the builder needs actual encoded-region compatibility evidence.
- Current 41 protected user files remain unchanged at the source audit.


## Final independent review — static/offline acceptance

No remaining blocking finding in the implemented source-backed builder scope. Reviewer /root/review_restore is separate from /root/hero_editor. This acceptance does not establish Unity compilation, EditorWindow execution, actual importer/GPU behavior or gameplay acceptance; those were prohibited and not run.

Resolved findings:

- GPU readback orientation risk removed by explicit bottom-left CPU PNG sampling. Independent source-space affine/bilinear/source-over reference covers all 15 helmet/tier combinations, all distinct/nonempty, with correct orientation. Comparison to implementation offline fixtures has exact alpha and maximum RGB delta 1/255 (quantization rounding), not asserted byte-identical C# execution. The repaired Beanie tier-0 left canvas is pixel-exact to the independent reference.
- Generated lookup is restricted to the exact ColoredCharacter body shader. Repaired shadow retains its original material; the previous MyHero shadow contamination is absent.
- All 12 dynamic native level resources match original references and target assets (bow/shield meshes and spear/flag sprites), plus two Viking bows and one Viking shield in the 15-option catalog. Native preservation remains available separately. Family/path restrictions prevent advertising arbitrary weapon swaps; selected leaf Sprite/Mesh bindings are checked against animation overwrites.
- Effective tint/color controls are gated by actual receiving renderers. Crown requires custom head plus veteran/elite; invalid recipes are rejected. Portrait-only options and new portrait output are removed; legacy recipe migration is explicit.
- Bow and spear preview aiming is applied after animation sampling, with spear upward/forward selection. Camera bounds are fixed per rebuild. Save resets default action and aim before serialization. Corrected offline example now uses Idle frame zero and normalized root, matching the intended editor save pose.
- Transient preview/source composition objects are cleaned. Materials/textures are persisted before prefab save; failures clear transient state and force rebuild before retry, with partial output explicitly reported. Existing asset paths are not overwritten; generated prefab references persistent assets and runtime components rather than the editor window.

Evidence:

- reviewer-acceptance-results.json: repaired prefab 10 paths, 19 clips, 65 path checks; external/local references, flags and strict body texture assignment pass; all 41 user files unchanged.
- reviewer-comparison-results.json: 15 independent pixel comparisons; all 12 source-level target mappings; repaired lookup and preserved source right half. The latter is conservation, not proof of a dedicated weapon-only region.
- reviewer-source-protection.json: 5096 existing character/model/rebuilt-sprite files equal prior final PC freeze.
- repaired-full-idle.png was visually inspected after the root/default-pose correction: four nonempty complete body-and-shield views. This is an approximate offline render, not a Unity screenshot; source blur-alpha postprocessing/derivative AA and shadow are not certified.
- reviewer-source-materials.json: all 36 PartTex SpriteRenderers reference built-in material10754 (Sprites/Default). HeroMaterialChanger applies to Blood/Decal, absent from this library. SpriteRenderProxy forwards the actual sprite material plus SpriteRenderer color; no additional RGB-mask transform was identified. The source ordinary-tier blue palette is retained rather than an invented skin recolor. Full original hero generation/rendering equivalence is not claimed.

The new Composed Character Assets standard accurately records these project-specific boundaries: source visual-selector census, lookup orientation, exact body shader, effective controls, persistence and independent pixel evidence. No conflicting process rule was introduced.
