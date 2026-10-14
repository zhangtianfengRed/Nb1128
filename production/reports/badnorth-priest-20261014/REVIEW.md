# Priest resources and integration — independent review

Reviewer: `/root/review_integration` (independent review, no implementation ownership). Date: 2026-10-14. Scope: the new authored Priest RGBA rig and seven actions; native cast/heal/hit routing; role 1005's six combat wrappers and UI; generator migration and Editor preservation. User constraint respected: no Unity launch, client compilation or Addressables build.

## Findings resolved during review

**P2 — the new hit clip was unreachable through generic hit dispatch.** The initial route chose family_Clash or family_Idle and would never select Priest_Hit. Final source selects family_Hit when available, then preserves the existing Clash/Idle fallback for other families. Independently rereviewed; resolved.

No outstanding actionable P0–P3 in the final reviewed source/assets. Initial atlas margins included faint alpha noise, which distorted part scaling and joint anchors; the final authoring process trims metadata around alpha≥16 with two pixels padding without editing the PNG. I inspected the final offline assembled rig and its major poses; the earlier head/collar gap concern from the old metadata is resolved in that assembly. Final aesthetic and Unity-rendered joints remain human gates.

## Rendering and rig evidence

- Independently opened the actual 1536×1024 atlas and read its RGBA pixels. Empty background samples have alpha 0 despite nonzero RGB halo colors. The opaque Torso extends to X=774, so the top-row custom boundary at 832 is necessary; a uniform 768 boundary would cut it. Final eight sprite rects stay within their custom cells and have stable IDs/pivots. Original atlas SHA remains `85d857bddcb5701bc237ab1081636f8a38b0e49447b3d868ace8518514a2975e`.
- PriestSprite is an ordinary RGBA shader, not ColoredCharacter palette decoding. It multiplies texture by the full vertex RGBA and Tint, so renderer alpha curves and death fade work by shader contract. Queue 3000 / ZWrite Off preserves normal depth testing. The existing SpriteRenderer branch in BattleUnitTint uses renderer-level property blocks, retaining dynamic sprite textures. Both Priest materials expose the same battle tint contract, with separate authored child orders 0/1/2/3/10/20.
- The source has eight SpriteRenderers and no collider/physics/gameplay projectile. The ordinary character adapter and BadNorthCharacter metadata use the existing integration path. Authoring/README explicitly identify this as a newly made asset inspired by the approved look, not an extracted original Bad North class.

## Actual animation and gameplay review

- Parsed the serialized final `.anim` files independently, rather than relying solely on the generator's pose function. Each clip has 27 Transform channels over nine nodes. Varying Transform channels: Idle 3, Run 8, Walk 8, Cast 7, Heal 9, Hit 4, Death 5. They are genuine animated poses rather than renamed idle clips. Each also supplies eight SpriteRenderer alpha channels; its controller has seven matching states, valid local references and matching action-state metadata.
- Directly compared all 27 serialized Transform channel values at Cast 0.5 seconds with Heal 0 seconds: equal. Cast is 0.8 seconds and Heal recovery is 0.3 seconds. The Heal sigil begins/ends at zero scale/alpha, other actions reset it, and Death ends with all parts transparent. Every action resets position/rotation/scale/alpha, limiting pooled-state leaks.
- Native attack still has one impact callback. Priest uses Priest_Cast with release ratio .625; the existing gameplay route remains RemoteSolider → SkillSolider.OnCheckSkill → skill 300001 / MonomerBloodSkill, with its original cooldown and Healball projectile. Only after the original skill calls ChangeHp on a valid selected friendly target does it notify Priest_Heal. The notification changes the animation state without cancelling/restarting the attack serial, adding healing/damage/projectiles, or altering HP/CD rules. The same Cast timer completes the recovery and returns to idle; existing speed/pause/cancellation/death/revive behavior remains in the shared adapter.

## Resource and migration verification

Independently executed the three final read-only validators:

- `badnorth-verify-priest.py`: PASS for eight RGBA slices/IDs/pivots and original PNG hash; seven clips with 35 bindings each; cast/heal continuity, glow reset and death fade; six original Priest wrapper/meta backups matching pre-task hashes.
- `badnorth-integrate-prefabs.py`: PASS for 15 referenced materials, **522 reachable resources / 147 controller clip references / 349 binding paths / 90 replaced / 66 retained / 156 GUIDs**, including 24 held-arrow visuals.
- `badnorth-align-material-queues.py`: exit 0, the previous 13 legacy material queue repairs still match their historical scalar-only/hash/meta baseline; the two authored Priest materials are validated by their own authoring policy.

Additionally, independently compared all 23 Ref JSON files and 66 retained prefab bytes to the original 2026-10-13 hashes, and all 156 prefab meta bytes to that baseline: unchanged. Independently compared all six new Priest wrappers/points/collider documents with saved original Priest prefabs: identical preserved wrapper hashes and meta bytes.

Evidence limit for the previous 84 replacements: a separate pre-Priest manifest snapshot was not retained. The one-time migration verifies each old replacement equals its deterministic source output and cannot write those 84 files; only six original Priest resources are written, after validating their old retained hashes and backing them up. Current deterministic verification passes. This supports the migration write scope, not a separately rerun old-manifest byte-hash comparison; no fabricated snapshot is used.

## Editor/UI preservation and preview limits

The exact custom Priest prefab branch runs before PrepareMaterials, canonical APK clip adaptation and controller rebuild. It registers/validates the existing authored controller/actions/materials and includes it in validation/demo without saving rewritten custom assets. The canonical AnimationSources inventory is not misused as the source of this new rig.

Role 1005 enters the mapped UI route; other mappings remain intact. BadNorthPreview's action list can select all seven Priest clips through BadNorthCharacter.Play. Priest has no old BadNorthAttackPreview component, so the old portable normal-attack sequence button is not a Priest cast/heal simulation. Documentation correctly directs actual successful healing acceptance to gameplay. Source references/large concept images do not enter the combat prefab/material dependency path.

## Missing checks and disposition

Independent static review PASS. This does not establish Unity import, shader/C# compilation, runtime healing timing, battle visibility or final visual acceptance. Offline rig QA is a mathematical sprite assembly, not a screenshot from Unity. User editor gates remain: all six red/blue tier resources; cards/details/unlock/recruit; idle/run/walk/cast/hit/death; injured-friendly healing versus no eligible heal target; pause/speed changes; cancellation/reuse; joints, staff grip, scale, clipping and tint. Earlier battle-visibility and broader lifecycle residual gates remain separate.
