# Skill: hotpath-search

## Purpose

Static hotspot triage for `numberBattle` before or alongside targeted profiling.

## Read First

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/project-business-rules.md`
3. `Docs/Standards/studio/workflows/performance-optimization.md`
4. `Docs/Standards/project/performance-targets.md`

## Required Search Areas

- `Update`, `LateUpdate`, `FixedUpdate`, `OnGUI`
- `FindObjectOfType`, `FindObjectsOfType`, `GameObject.Find`
- `GetComponent` in loops or repeated UI refresh paths
- `Resources.Load`, `Addressables.Load*`, `AssetBundle.Load*` in hot paths
- `Instantiate` / `Destroy` churn
- LINQ: `Where`, `Select`, `ToList`, `OrderBy`, `First`, `Any`
- closures, lambdas, delegate captures, boxing
- string concatenation, interpolation, log spam
- temporary `List`, `Dictionary`, `HashSet`, arrays
- `new WaitForSeconds`, coroutine churn, iterator allocations
- missing release / unload / dispose patterns for handles and runtime resources

## Required Output

- candidate files
- suspicious pattern
- hotspot reason
- profiler metric to confirm
- recommended next specialist lane

## Must Not

- claim runtime cost without evidence
- convert every candidate into a required fix
- skip the follow-up profiler or memory evidence step
