# Skill: Run Performance Audit

## Purpose

Define the evidence requirements for performance work in `numberBattle`.

## Allowed Evidence Sources

- Unity Profiler or equivalent profiler captures
- Unity Memory Profiler or repository memory captures
- build output, package-size reports, Addressables build reports, or upload-precheck output
- code-search or static hotspot evidence
- Unity console and compile status

## Minimum Audit Shape

1. State target platform, scene, and scope.
2. Record baseline metrics or baseline complaint.
3. Record changed code, assets, or build configuration.
4. Record after-state evidence.
5. State what was not measured and why.

## Required Fields

- target platform
- scope
- before evidence
- after evidence
- known blind spots
- human gates
