# Skill: performance-optimization

## Purpose

Run the local first-class Unity performance workflow for `numberBattle`.

## Trigger Keywords

- 性能优化
- 性能分析
- 卡顿
- 掉帧
- GC
- 内存泄漏
- 微信小游戏优化
- 抖音小游戏优化
- 资源优化
- Profiler
- Addressables 优化

## Read First

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/project-business-rules.md`
3. `Docs/Standards/studio/workflows/performance-optimization.md`
4. `Docs/Standards/project/performance-targets.md`
5. `Docs/Standards/project/asset-resource-standard.md`
6. `Docs/Standards/project/minigame-optimization.md`
7. `production/session-state/active.md`

## Stage Machine

`Baseline -> Budget -> Hotpath Search -> Targeted Profiling -> Optimization Plan -> Validate -> Review -> Promote`

## Required Lane Plan

- leader lane: route, integrate, and maintain task state
- specialist lane: at least one of `unity-performance-specialist`, `unity-memory-specialist`, `unity-asset-optimization-specialist`, or `mini-game-performance-specialist`
- review lane: independent `code-reviewer` when code, build settings, or resource rules changed

## Spawn Policy

- Do not keep a non-trivial performance task entirely in the leader lane.
- Spawn at least one specialist lane before coding when the task includes memory, GC, leak, asset, package, or mini-game work.
- If the task changes behavior, resources, import settings, or build configuration, keep review independent from the implementation lane.

## Required Outputs

- current baseline summary
- target platform and scene / module scope
- hotspot candidates and next specialist lane
- optimization plan with risk order
- verification evidence
- review result
- promotion result

## Specialist Routing

- memory / GC / leak -> `unity-memory-specialist`
- import settings / atlas / shader / audio -> `unity-asset-optimization-specialist`
- 微信 / 抖音 / WebGL / 分包 / 首包 -> `mini-game-performance-specialist`
- mixed or unclear -> `unity-performance-specialist`

## Must Check

- object pooling, cache lifetime, preload scope, scene-transition peaks
- per-frame allocations in `Update`, `LateUpdate`, `FixedUpdate`, and equivalent hot loops
- release discipline for Addressables / AssetBundle / Texture / Material / RenderTexture
- art-resource import settings and shader variant pressure
- 微信 / 抖音小游戏 package, remote resources, and upload-chain constraints

## Validation

Use `Docs/Standards/skills/run-performance-audit.md`.

## Review And Closeout

Route the result through:

1. `gate-check` when behavior changed
2. `code-review`
3. `task-close`
4. `promote-standard`
