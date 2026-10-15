# Independent animation review — interim

Reviewer: /root/review_restore; independent of implementation. Static files only; Unity and compilation were not run.

## Findings and disposition

- P1: `badnorth-pc-migrate.py` removes all non-sprite class 114 curves. Nine recipient Archer_Shoot_Draw/Idle/Shoot curves animate `Archery.aimInterpolator`; original `Archery.UpdateBowAim` uses this value for BowAimer rotation interpolation. It is visual animation, not merely game AI. Preserve curve timing in a small project adapter and use it in preview/battle aiming. RESOLVED: all nine recipient curves now preserve exact source values/timing, target the project adapter GUID, and have matching generic attribute CRC/path-0 bindings; all three recipient prefabs carry the adapter. Runtime and hero-preview consumers inspected.
- Disposition required: 28 other custom float curves are omitted. `parryAnim` and CRC32 `0x25E98C51` are Shield combat blocking/damage/audio state (see original Shield.ModifyAttack), outside character visual playback. `0x44B45920` (attack/clash, script null) and `0xDDA0FD2C` (Longship landing, original Longship script) remain unresolved: exhaustive original C# identifier CRC search did not identify them. Independent binary GenericBinding evidence now confirms 0x44B45920 has script PPtr 0/0 in all four source clips: original target script is missing. DDA0FD2C points to Longship, but remains unresolved against that original class; retain as source-only unknown legacy property, not a proven AI field. Its raw data remains preserved. Ship curve is constant 1, which limits but does not establish its meaning. These are disclosed recovery limitations, not grounds to invent new motion.

## Verified

`reviewer_animations.py` reads original raw PC clips/controllers and actual recipient prefabs independently of migration functions. `reviewer-animation-results.json` contains all 17 recipients and 227 actions (13 soldiers/203, 4 ships/24; 71 distinct clips).

- Per-recipient action sets equal original controller-referenced clip sets.
- Retained runtime curves preserve exact values, key times, slopes and ordering; start/stop/loop/sample rate match.
- SpriteAnimator sprite keys resolve to matching portable PNG SHA256; SpriteRenderer property conversion checked.
- All runtime curve paths and generic binding path CRC32 values resolve to actual target hierarchy, with no unresolved path hash left.
- Removed absent paths have explicit recipient exclusions and are also absent from the original recipient hierarchy. Ship UI prefix resolves uniquely.

Subsequent independent reviewer_controllers.py confirms all 227 action-layer/state mappings resolve to exact recipient clip GUIDs with speed 1; requested default-weight-zero layers are explicitly enabled by Play and reset on next action. reviewer-final-protection.json confirms all 185 protected files unchanged, including 111 existing materials; language aliases are removed (1039 raw-reference keys). Static scoped acceptance with the source-only unresolved-property limitations above. Material GPU behavior and Unity execution remain untested.


## Final frozen-patch review

Independent reviewer /root/review_restore: ACCEPTED within static review scope. Final BadNorthBuild.Validate exception is exact `typeof(BadNorthPcVisualMotion)` only; the class is sealed. Other MonoBehaviour bindings remain rejected. Missing hierarchy paths and missing target components are still checked before this exception, so the adapter allowance does not bypass target existence validation. This resolves the false rejection of the restored aimInterpolator curves. No full audit rerun was needed for this single validation predicate change; no Unity execution or compilation was performed.

Hero Creator follow-up was also inspected: camera framing is cached after initial sampling instead of tracking animated bounds; Tick skips play-mode entry/play mode. Neither change writes source assets. Prior 227-clip/controller and 185-protected-file results remain the recorded evidence; source-only missing-script and unknown Longship-property limitations remain disclosed.
