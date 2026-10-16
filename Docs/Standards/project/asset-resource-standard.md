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

These rules are project-specific to the encoded character pipeline. They were promoted after the MyHero orientation, shadow-material and missing level-equipment findings; see `production/reports/badnorth-character-builder-20261016/REVIEW.md`.

## Local Reference Inputs

- `Client/Assets/Editor/TextureTools/TextureImportOptimizationTool.cs`
- `Client/Assets/Editor/Tools/SpriteWebGLImportOptimizer.cs`
- `Client/Assets/Editor/PsdImporterOptimization/PsdImporterOptimizerTool.cs`
