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

## Local Reference Inputs

- `Client/Assets/Editor/TextureTools/TextureImportOptimizationTool.cs`
- `Client/Assets/Editor/Tools/SpriteWebGLImportOptimizer.cs`
- `Client/Assets/Editor/PsdImporterOptimization/PsdImporterOptimizerTool.cs`
