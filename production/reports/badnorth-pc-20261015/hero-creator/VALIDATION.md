# Hero creator implementation and checks

Scope: independent EditorWindow, typed source assembly catalog, actual default portrait and animated prefab, isolated generated materials, PC Archery visual curve adapter. Original Priest, gameplay stats and source PC files are unchanged by this lane.

Observed source: MonoHero composes `HeroSprite` at 64×126, center pivot, 100 PPU, then uses it as SpriteAnimator's part texture; portrait is assembled from PsdGroup hierarchies. HeroComponentMap adds behavior by exact name tokens. Four Base roots exist; Pick chooses among PsdGroup children; Maybe is optional. The creator exposes these choices explicitly and records a Recipe rather than pretending to reproduce campaign random generation.

Implemented files: Editor/BadNorthHeroCreator.cs, HeroComposerCatalog.json, HeroCompose.shader; GeneratedHeroes/PC_Hero_Example contains both actual Prefabs/recipe/Parts/material. Save creates unique folder and calls existing BadNorthBuild.RefreshPreviewCatalog. Play-mode editing is disabled. Temporary assets are cleaned on rebuild/close, saved Materials are not destroyed. New body material is applied only to SpriteRenderers whose original material exposes `_PartTex`; original animation clips/controller remain referenced.

Executed:

- badnorth-hero-catalog.py: 1043 portrait-library nodes + 89 part-library nodes, 10 source colors plus explicit Banner/DimPattern defaults; source hashes recorded.
- badnorth-hero-example.py: CPU composition from PC portable sprite pixels/pivots/PPU and source transforms; 13 visible portrait sprites and 8 visible part sprites. Saved 249-node portrait (117 total SpriteRenderers including inactive options) and exact 10-node sword/shield animated hierarchy.
- badnorth-verify-hero-example.py: PASS, final generated local references/GUID closure, matching final source animated hierarchy/controller/actions except name/body material, texture+offset, metadata library names/counts.
- Leader's actual encoded body/Parts lookup: four Swordsman_Idle frames visible with continuous silhouettes. This covers body appearance, not weapon motion, GPU derivative AA or runtime animation.
- Human inspection of software portrait reference: coherent circular helmet, face and blue chainmail; default optional/alternative branches are hidden.

Archery adapter: PC Archery.UpdateBowAim lines 121–130 sets local identity at zero and otherwise Quaternion.Lerp(parent.rotation, LookRotation(aimDir), aimInterpolator). BadNorthPcVisualMotion retains the animated public field and evaluates the equivalent parent-space interpolation. Existing preview/battle consumers retain their direction and mirror handling; no competing autonomous LateUpdate is added. Core migration lane owns the three Archer root components and restored original curve/script bindings.

Explicit action preview: BadNorthCharacter.Play now enables the requested animation layer after restoring defaults. This makes native ship UI/Highlight layers with default weight zero visible when explicitly selected. The serialized default weights remain unchanged and are restored on the next request. Battle's direct Animator choreography is unchanged.

Known limitations / required gates:

- No Unity startup/compilation/Console/Play mode per active user constraint. Editor API compile correctness, GPU bake orientation/color-space, preview/save/reload and subjective visual quality need Unity verification.
- Portrait is static layered artwork paired with a genuinely animated battle prefab. Face/hair do not map into the tiny original battle body; helmet only maps when source variants match.
- Alpha-over baking is portable. Raw Hidden/BlurAlphaBlit was exported as dummy shader text, so its original edge-filter implementation is not claimed recovered.
- Existing game config is not automatically assigned to newly created heroes.

Independent review owner: review_restore. Its P2 finding (active temporary Parts object remaining outside the preview scene after baking) was fixed: Parts is destroyed immediately after Bake; Rebuild failures clear partially created objects; library validation failures destroy the local temporary object before rethrow. Final findings tracked in parent report. No Git commit/push.
