# Performance Targets

Use this document to define measurable performance targets for `numberBattle`.

## Measurement Rules

- Do not write guessed thresholds as approved targets.
- Record the platform, device tier, scene or module, and capture method for every target.
- Fill in numeric targets only after a real baseline or explicit business decision.

## Target Fields

| Field | Value | Notes |
| --- | --- | --- |
| Platform / Build Target |  |  |
| Device Tier |  |  |
| Scene / Module |  |  |
| FPS Target |  |  |
| Frame Time Target (ms) |  |  |
| Total Memory Ceiling |  |  |
| Mono Memory Ceiling |  |  |
| GC Alloc / Frame Target |  |  |
| Scene Load Target |  |  |
| Peak Transition Memory |  |  |
| Package Size |  |  |
| First Package Size |  |  |
| Remote Package Strategy |  |  |

## Evidence References

- `Client/Assets/Editor/BuildTool/` build outputs and adapters
- `Client/Assets/Editor/TextureTools/TextureImportOptimizationTool.cs`
- `Client/Assets/Editor/Tools/SpriteWebGLImportOptimizer.cs`
- `Client/Assets/Src/Game/Com/Pool/` and Addressables call sites under `Client/Assets/Src/Game/`
