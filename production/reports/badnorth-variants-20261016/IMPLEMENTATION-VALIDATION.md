# Variant implementation validation — 2026-10-16

## Implemented contracts

- Recipe v3: identity (soldier/hero), squadLevel 0..3, scaleMode, banner shape/color/decor/motif fields. v1/v2 migration preserves native size with scaleMode=0; old saved files are never rewritten. Existing clone-root-name fix remains intact.
- Real body branch: hero removes maxLevel==0 and lowers minLevel only; soldier removes Hero subtrees. Source HeroLevelDependent uses max(0,squadLevel-1). Crown controls only optional HasCrown descendants.
- Native English template level is 1: ordinary size .94/1/1.06/1.12. Serialized Giant uses 1.2/1.225/1.245/1.255, limited to Standard hero, with Billboard FlagPole compensation normal/giant.
- 23 equipment choices: previous 15 plus exact eight RandomMesh Berserker shields, isolated to its family. Native role offsets/controllers/clips remain shared unchanged.
- Fixed camera/ruler: no bounds-driven framing; manual view slider persists across role changes, .1 world-unit ticks.
- Banner helper integration: true Standard mount, owned Texture/Material/Mesh persisted; Tick samples portable wave only while playing; PrepareForSave restores persistent base mesh before prefab serialization. Banner lane owns source bake/mesh/runtime and separate detailed verification.

## New usable examples

- Variants_Soldier_Standard: squad3 ordinary body, scale1.12.
- Variants_Hero_Standard: squad3 hero body, scale1.12.
- Variants_Hero_Standard_Giant: squad3 hero body, scale1.255; pole net scale stays1.12. Persistent Rook/Giant-emblem banner is attached through the original FlagTop and references saved texture, material and base mesh.
- Variants_Berserker_Shield10: source Berserker with its real Shield10 mesh.

All four registered once in existing BadNorthPreview, preserving preceding entries. Generator defaults to dry run; --generate is explicit, and existing folders require --overwrite. That overwrite is destructive to those generated examples and is never used by validation.

## Read-only validation

From D:/Nb:

`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe production/scripts/badnorth-verify-variants.py`

PASS_OFFLINE: 5196 baseline files checked, only exact GeneratedHeroes/README.md allowed as task documentation change; 23 equipment choices, 8 exact source random shields, 30 lookup combinations vs independently rendered raw-source references (max channel error1), four prefab reference closures and single Preview registrations.

`fixed-scale-bodies.png`: saved body Idle pose at440pixels/worldunit; ordinary/hero194px, Giant217px. Actual hero neck gold layer differs from minion. Body-only image excludes attachments and uses approximate SDF threshold. It is not a Unity screenshot or verification of banner physics.

## Boundaries

No Unity launch, C# compile, EditorWindow click-through or runtime acceptance. No gameplay stats/skill edits, no portrait outputs, no source Priest/13unit/user texture importer changes, no commit/push. Flag motion is a lightweight visual adapter, not reconstructed original island wind physics. Banner R/G masks are decoded into selected-color/white contrast, including the source emblem silhouette; this is a portable approximation and does not expose the unrecovered original inversion effect. Reviewer independently owns final source/serialization acceptance.
