# Workflow: Performance Optimization

## Purpose

Provide a first-class performance workflow for `numberBattle`.

## Stage Machine

`Baseline -> Budget -> Hotpath Search -> Targeted Profiling -> Optimization Plan -> Validate -> Review -> Promote`

## Inputs

- target platform and build target
- target scene, UI flow, or gameplay module
- current complaint or optimization goal
- profiler, memory, package, or code-search evidence available now

## Required Artifacts

- `production/reports/PERFORMANCE_BASELINE_TEMPLATE.md`
- `production/reports/PERFORMANCE_REPORT_TEMPLATE.md`
- supporting profiler capture, memory capture, package report, or search evidence

## Route By Problem Shape

- memory / leak / peak transition issue -> `unity-memory-specialist`
- import settings / texture / sprite atlas / shader / audio issue -> `unity-asset-optimization-specialist`
- 微信 / 抖音 / package / remote resource / upload issue -> `mini-game-performance-specialist`
- mixed or uncertain issue -> `unity-performance-specialist`

## Stop Conditions

- no target platform or no target module
- no baseline and no concrete complaint to anchor the investigation
- build or profiler evidence is required but unavailable
- the proposed fix would change behavior without a validation plan

## Lane Requirement

- Non-trivial performance work should run with a leader lane plus at least one specialist lane.
- If the task changes code, resources, import settings, or build configuration, keep review independent from the implementation lane.
- If no independent review lane can be spawned, record the fallback and keep it as residual risk.
