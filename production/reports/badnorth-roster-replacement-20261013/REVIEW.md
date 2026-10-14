# Independent review — Bad North roster replacement

Reviewer: `/root/review_integration`; independent review. This lane did not implement game code or generated assets. Scope: current native battle adapter, BaseAnimator/BaseMonster routing, tint shaders/material property blocks, generated roster resources and UI preview integration.

## Findings (resolved during independent review)

1. **P2 — mirrored spear/bow aim ignores the body reflection.** `BadNorthBattleAnimator.ApplyAim` used `aimer.parent.InverseTransformDirection(direction)` while `BaseMonster.OnChangeAngles` reflects `body.localScale.x` for a left target. TransformDirection ignores scale, so the left direction was reflected twice at rendering. Use a vector/matrix conversion that includes signed scale and normalize the result. Resolved by implementation owner and independently rereviewed against current source.
2. **P2 — generic speed assignment overrides Onehanded idle freeze.** `BaseAnimator.SetAnimationSpeed` called the native adapter and then assigned `animator.speed` unconditionally. The adapter deliberately freezes Onehanded Walk at its standing first frame because these resources have no Idle clip. Initial SetHeroData, attack-speed changes and revive therefore resumed walking while idle. Route native speed exclusively through the adapter. Resolved by implementation owner and independently rereviewed against current source.

## Inspected behavior and evidence

- Native family/action/state-layer selection uses the BadNorthCharacter metadata, and mapped attack actions return through the existing OnStartAttack callback. Native timing dispatch marks/clears the callback before invocation. The exported visual events are not an additional damage path. Archer draw/release remains separate; Twohanded FirstHit does not add a gameplay hit.
- Walk/idle repeats avoid restarting clips. Disable, changed action, death and initialization cancel queued callbacks. Scaled Time.deltaTime follows fight pause and timeScale. Revive reinitializes native pose and attack speed.
- Tint is an instance property-block override and leaves shared material defaults untouched. Material-index blocks cover Spine atlas pages. Spine tint works on premultiplied RGB and scales RGB/alpha together for opacity. Retained characters use the original Spine shader with a default-off palette property.
- Generated prefab routing retains original loading addresses and GUIDs; no role/skill/stat remapping. Read the generator and manifest validation, including local fileID references, preserved wrapper hashes and retained prefab bytes.
- UI mapped cards/details/unlock/recruit render only the BadNorthCharacter visual subtree. RawImage supports Canvas masking. Stages are shared per address; observers release on disable/destroy, texture and camera target are released on last observer, and free stage slots prevent cross-card camera overlap. Async tokens reject stale card/details/recruit responses. Preview adapters are disabled and preview animators use unscaled time. Native spear/bow setup is applied before adapter disable.
- Independently ran `production/scripts/badnorth-integrate-prefabs.py` using Python312: PASS, 479 reachable resources, 140 controller clip references, 286 binding paths; 84 mapped / 72 retained / 156 GUIDs. This is a text/resource verifier, not a C# compiler or Unity runtime test.
- Read `VALIDATION_REPORT.md`; its compile/runtime NOT RUN statements and explicit editor/visual gates correctly limit the claims. No duplicated process rules or external/reference ownership confusion found.

## Missing tests and residual risks

The user prohibited client compilation and Unity launch. No compile, shader import, PlayMode, visual screenshot, or device performance test was performed. Editor compilation and runtime checks remain explicit human gates: both target directions for spear/bow, Onehanded idle after speed change/revive, one damage/projectile per ordinary attack, pause/resume, death/pool reuse, retained-role buff restoration, UI clipping and repeated open/close. Body size, weapon layering, camera framing, translucent edges, and preview render cost require visual/device acceptance.

## Disposition

PASS for independent static review after fixes. No outstanding P0–P3 finding in the reviewed changes. Final source now converts aim with InverseTransformVector(direction).normalized and returns after the native SetSpeed call. The resource verifier was rerun after fixes and passed with the same counts. This approval does not represent compilation or runtime/visual acceptance; the user editor gates above remain open.


## Supplemental archer handoff review (final frozen source)

PASS for independent static review. Reviewed final `BadNorthBattleAnimator`, `BaseMonster.GetAttPos`, `BulletMgr.GetBulletData`, generator and refreshed prefab manifest. No new P0–P3 finding.

- Native draw shows one preembedded `BattleHeldArrow`; release/Cancel/disable hide it. The generated arrow subtree permits only GameObject, Transform and SpriteRenderer, and is inactive in prefab defaults. No per-attack Instantiate, projectile script, physics or additional damage path was added.
- The adapter synchronously applies native aim, snapshots ArrowAnim position before switching to Shoot, then invokes the original combat callback once. `BulletMgr.GetBulletData` synchronously reads `fromTarget.GetAttPos()`; the BadNorth Archer adapter supplies the captured nock only within the try/finally `invokingShot` scope. Later skill/effect position queries read the current nock, avoiding a stale world position after movement. Missing nock and non-Archer roles retain the original attPoint fallback.
- Read the generator ID remap/reparent logic and held-arrow invariants. The arrow temporary IDs are distinct from character IDs before global remapping; all references remain local and closed. Exactly 24 Archer prefabs have one inactive visual-only held arrow, and 60 other mapped prefabs have none.
- Independently reran the frozen resource verifier: **PASS: 480 reachable resources, 140 controller clip references, 286 binding paths; 84 mapped (24 held arrows / 60 without), 72 retained, 156 GUIDs**, with preserved wrapper/config hashes and local YAML references.

The earlier 479-resource count describes the pre-supplemental run; 480 is the final count. No compile or Unity launch occurred. Runtime acceptance must additionally check that held-arrow alignment and actual existing projectile emission coincide at the bow in both directions, at changed attack speeds, and after pause/cancel/death/pool reuse. The existing bullet appearance, skill behavior and damage system remain unchanged.
