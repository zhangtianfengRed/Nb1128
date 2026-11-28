# Asset Resource Standard

This document captures project-level asset and import rules for `numberBattle`.

## Texture And Sprite Rules

- Texture size and compression must match actual runtime usage and target platform.
- Disable `Read/Write` unless runtime CPU-side texture access is required.
- Disable `MipMap` for most UI textures unless the asset truly benefits from it.
- Keep NPOT behavior intentional; do not rely on import defaults for mini-game targets.
- Use SpriteAtlas intentionally for shared UI or repeated sprites.

## Mesh, Material, Shader, Audio Rules

- Avoid material instantiation churn in hot runtime paths.
- Review mesh compression and import settings for large or repeated assets.
- Keep shader variant growth intentional; strip or reduce variants where possible.
- Use audio compression / streaming settings that match clip length and access pattern.

## Runtime Resource Ownership

- Scene- or module-specific releasers may release an asset only after every live consumer owned outside that scene or module has been destroyed, or all of its references to that asset and its dependencies have been cleared or rebound.
- UI prefabs, sprites, textures, and materials shared across Main, Fight, or another persistent overlay must have an owner whose lifetime covers every consuming context; do not classify them only by path or original feature name.
- A cached Unity object, instantiated consumer, and completed Addressables load task must not outlive the handle that keeps their dependencies valid. Before releasing the handle, invalidate or destroy every cached consumer; otherwise keep the handle with the longer-lived owner.
- For PackTogether groups, do not force-release a shared asset while consumers are alive just to recover the bundle. If the retained bundle exceeds the measured memory budget, split the Addressables group in a separate, validated optimization change.
- When a feature changes from scene-local to cross-scene use, audit release lists and add an ownership regression check in the same change.

## Composed Character Assets

- For Bad North encoded bodies, preserve lookup texture orientation, transparent RGB, canvas size and the shader's pixel-coordinate mapping. A valid GUID graph alone does not establish a valid rendered character.
- Inventory runtime visual selectors such as `LevelMesh` and `LevelSprite`, not only the equipment currently serialized in a source Prefab. Record each selectable resource and its compatible animated attachment path.
- Include random mesh lists, hero/minion layer branches and serialized trait overrides in that inventory. Verify the actual owner and attachment hierarchy before exposing a trait on other character families.
- When comparing character sizes, provide a camera scale that stays constant across selections and a world-space ruler. Automatic bounds fitting cannot validate relative height. Compensate attached props only where the original runtime does so.
- Apply generated body lookup textures only to the known body shader. A shared property name such as `_PartTex` does not identify a body; shadows and other renderers may expose the same property.
- Expose a composition control only when it changes an active part of the saved character. Keep portrait-only controls out of the complete-character builder.
- Preserve original resources and user import settings. Save new compositions with persistent material/texture references; verify that animation curves do not overwrite selected equipment.
- Compare generated lookup pixels and complete body samples against an independent source-space reference. Distinguish offline reconstruction from actual editor execution, shader compilation and human animation acceptance.
- Regional recoloring must preserve encoded coordinates, lighting channels and SDF/alpha data. Use isolated generated color resources, with an unchanged/default path that preserves existing appearance; never whiten shared source artwork to implement a new editor palette.
- Palette keys must identify the source appearance and region deterministically across recipe reloads. Keep disconnected regions independently addressable, include animation-frame sampling coverage, and test explicit white replacement, bilinear color fringes and neighboring-region isolation.
- Before replacing held equipment, distinguish weapons baked into body sprite frames from independently animated weapon nodes. A named empty weapon slot does not establish a usable grip; inspect actual attack curves and compare complete weapon silhouettes through representative poses.
- Custom equipment must inherit the source character's fade and reset behavior as well as its transforms. Keep character-specific animation changes in independent clips/controllers when the original character must remain unchanged.
- Editable authored source prefabs used by composition recipes must be explicitly protected from generic preparation/conversion passes. Preserve the source-to-recipe relationship separately from the generated browser output.
- Per-work image replacement must persist its own image inputs and recipe references, not retain a mutable external image as the reload source. Export the effective current appearance, and preserve the original alpha/SDF and animation encoding when applying edited RGB.
- A texture replacement control must have a usable UV layout. Constant UVs cannot carry painted detail; any supported instance-only UV adaptation must preserve geometry and be checked with distinct texture samples inside actual triangles. Keep unsupported layouts explicit rather than presenting a color change as texture authoring.
- Enforce source-family restrictions through the active dependency graph, including body lookup cells, controllers, clips, equipment and future recipe-edit choices. A renamed/copied prefab or recolored English-derived body is not a non-English replacement. Preserve historical originals separately from the restricted active roster.
- Distinguish registering an authored prefab from assembling native parts. When a user requests a native part combination, record the actual body/equipment sources and the equipment selection that recreates the export. Recoloring an existing whole character and making it editable does not satisfy that request. State coupled head/body limitations explicitly.
- Check whether a native weapon is encoded into body sprite frames before selecting another weapon. Empty named transforms do not establish animated weapon grips. Use an actually compatible native family, or explicitly author a new owned animation path; do not relabel a generic slash as a spear thrust or a siege mechanism.
- Keep generated equipment on the native animated mesh/sprite where possible, preserving grip, transform, fade and reset. Verify the action actually selected by the battle bridge and inspect its body frames; an available clip name alone does not prove the requested motion. Preserve the existing action duration, ranged choreography and impact/cancellation contract when selecting a compatible native family.

These rules are project-specific to the encoded character pipeline. They were promoted after the MyHero orientation, shadow-material and missing level-equipment findings; see `production/reports/badnorth-character-builder-20261016/REVIEW.md`.

## Spine Reskin Integration

- Select the actual complete skin before evaluating idle bounds and normalizing size. Default skins can contain only training parts; audit the selected skin in both battle and visual-only UI sources, including pose reset and pooled reuse.
- Treat interchangeable cosmetic overlays as an explicit appearance selection. If source animations enable all variants together, suppress only verified exact optional slot names after animation application; preserve class/hero heads and equipment. Review the real active idle and attack poses, and disclose closest weapon/mounted/siege approximations instead of inferring a match from asset names.
- Verify Spine dependency closure at both file/GUID and atlas-region levels. Enumerate every RegionAttachment and MeshAttachment required by the binary loader, including inactive skins and training/action attachments; unused-in-battle does not mean unused-during-loading.
- Shared atlas regions must be supplied by explicitly referenced real source atlases and their PNG pages. Keep local atlas priority and do not replace missing source regions with dummy or transparent attachments to make parsing pass.
- A binary metadata check using a fake attachment resolver proves only metadata parsing. Do not report it as atlas completeness or rendered acceptance; independently validate all required region names and page textures against the actual asset references.
- Build UI preview stages transactionally: keep graphics hidden until their texture and camera are ready, publish shared caches only after successful construction/render, and clean partial allocations on failure. An exception must not leave a null-texture RawImage or a half-built cached stage ticking each frame.

- Preserve the intended anatomical proportions when replacing artwork. Do not resize every generated alpha bounding box to the previous atlas region's width and height; author the new attachment dimensions, pivot and placement together with the art. Existing animation tracks can remain reusable while skin/attachment geometry changes.
- Verify asymmetric anatomy using identifiable local landmarks after all attachment/bone/root reflections. For mounts, check muzzle relative to eye, neck cut toward the torso, and agreement with rider direction/opposition to tail. A head region located in front of the body can still contain a backward-facing head; art variants can begin with opposite native orientations, so do not flip every variant together.
- Review anatomical joins with rider/equipment occluders hidden as well as in the full character, including the deepest attack/death angles. Mere alpha overlap, a correct-facing landmark or zero exposed folded pixels does not prove a smooth, complete neck/shoulder contour. Bury raw cut edges inside adjoining anatomy; keep all facial/held-hand triangles rigid, and use appropriate existing-bone weights across the rear neck/mane when necessary. Check that trimming or rigid extensions did not create holes or floating ends in other poses.
- Inspect complete assembled characters against the approved design before treating a reskin as visually complete. Check silhouettes, head/torso proportions, held-item placement and joints on contrasting backgrounds through real actions; a reference/GUID/animation invariant pass is a separate result and does not establish visual conformity.
- Inventory anatomy already painted inside torso and arm parts. Do not add animated legs over legs baked into chest/rump artwork, or combine an upper-arm mitten with another forearm mitten. Keep complete-motion previews unclipped, and validate fixed-scale UI previews separately from automatic bounds fitting.
- Audit each consumer independently: battle `SkeletonAnimation` sources and card `SkeletonGraphic` sources do not necessarily load through the same Prefab. In the current card path, `tb_unit_ref.spinePath` must be checked alongside battle wrapper references.
- Keep all affected level/quality records and their source workbook aligned. Register a new UI-loadable SkeletonData address explicitly in Addressables; a battle Prefab dependency alone does not make that address loadable in a player build.
- Preserve the card's UI shader, mask/stencil and alpha-mode contract when changing Spine art. A world-renderer material is not a replacement for the SkeletonGraphic UI material.
- Verify cached configuration as well as disk references under disabled Editor Domain Reload. Keep any editor-only cache refresh scoped and excluded from player builds; do not claim live UI or catalog loading passed from static reference checks alone.

These integration checks were promoted after the Robin card still showed the old source despite updated battle wrappers; see `production/reports/spine-robin-card-fix-20261018/REVIEW.md`.

## UI Character Framing

- Treat UI portrait composition separately from world/combat scale. Mixed renderer paths must share a documented portrait area, aspect-preserving fit and baseline, rather than reusing source-specific historical Scale/Offset values.
- Measure visible content rather than transparent sprite quads, hidden attachment placeholders or environmental effect bounds. Compare actual encoded-body/mesh and Spine output across the roster; matching container dimensions alone does not establish matching visual occupancy.
- Keep UI framing stable during idle animation. Any one-time alpha probe must be shared by the preview stage, clean up temporary CPU textures and restore the previous RenderTexture, and retain an aspect-preserving fallback. UI-specific framing/cache profiles must not silently alter detail, recruitment or unlock consumers.
- Record the source and units of static UI bounds profiles, including SkeletonData import scale and SkeletonGraphic mesh scale, and refresh them after art/rig changes. Preserve weapons and natural proportions; a wide held weapon may legitimately result in a shorter complete silhouette. Offline composition evidence does not replace live Canvas/mask or human visual acceptance.

## UI Artwork Reuse

- Trace actual panel routes, nested prefabs, selectable states, dynamic resource keys and TMP sprite references before replacing shared UI art. Preserve fill/mask semantics and verify whether rich text shares the same texture or uses a separately packed glyph atlas; unchanged addresses alone do not prove every consumer displays the new artwork.
- Adapt source borders and alpha mode to the target Image type and dimensions. Review text contrast and content coverage when replacing a light panel with a dark one; record precise sprite/tint/text-color changes while preserving strings, alpha, events and layout. Do not stretch a circular badge into a bar or remove baked labels when a source icon lacks equivalent text.
- When implementing an approved screen mockup, map its visible features to actual prefab, nested and dynamically created consumers. Compare the original reference and current screen at equal width, including typography, occupied character area, corners, hierarchy and spacing; a later adaptation contract must not replace the approved reference as the acceptance target. Keep illustrative values separate from real game data.
- Record source reconstruction and runtime visibility as separate results. A diagnostic that paints its own products or overrides layout coordinates does not verify Instantiate/Bind, UGUI layout, masks or TMP output. Check generated surface pixels against declared opacity as well as shape: a corner mask must not silently replace the intended inner alpha.

## Local Reference Inputs

- `Client/Assets/Editor/TextureTools/TextureImportOptimizationTool.cs`
- `Client/Assets/Editor/Tools/SpriteWebGLImportOptimizer.cs`
- `Client/Assets/Editor/PsdImporterOptimization/PsdImporterOptimizerTool.cs`
