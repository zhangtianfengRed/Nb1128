# Checklist: Performance Review

Use this checklist before closing performance work in `numberBattle`.

## Baseline

- Is the target platform and module explicit?
- Is there a before-state measurement or at least a reproducible complaint?
- Are package, memory, frame-time, and GC claims grounded in evidence?

## Memory And GC

- Are object pools, caches, and preloads scoped intentionally?
- Are per-frame allocations and coroutine churn checked?
- Are Addressables, AssetBundle, Texture, Material, and RenderTexture releases explicit?
- Are event subscriptions, static references, and singleton caches reviewed for leak risk?

## Assets And Rendering

- Are texture import settings, SpriteAtlas usage, mipmap policy, compression, and Read/Write flags appropriate?
- Are material instantiation and shader variant growth controlled?
- Are audio import settings and streaming/compression choices reviewed?

## Mini-Game Constraints

- Are WeChat / Douyin package split and first-package constraints considered?
- Are remote resources and Addressables profile choices documented?
- Are upload or build-chain checks tied back to the local builder facts?
