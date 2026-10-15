# Independent review — native idle feel

Reviewer: `/root/review_restore`; implementation owner: `/root/implement_assets`. Final status: independent review PASS, no unresolved actionable P0–P3 finding. Unity runtime and final subjective motion acceptance remain unexecuted.

## Source findings

- Current local `Shared/Shader/Unlit_ColoredCharacter.shader` has no `_Time` or procedural wobble. Its vertex function only projects the incoming vertex. `_WOBBLE` values belong to tree/grass materials and cannot substantiate a character-material effect.
- `English_Archer/Animations/Archer_Idle.anim` and `Shared/AnimationClip/Swordsman_Idle.anim` both loop in 0.6666667 seconds. Each has four discrete `m_Sprite` keys at 0, 0.16666667, 0.33333334 and 0.5 seconds, plus smooth `BounceAnim` position keys y=0.20→0.21→0.20 at 0, 0.33333334 and 0.6666667 seconds.
- Archer frames 0002–0005 are genuinely different encoded silhouettes, not four identical texture references: alpha-128 bounds vary by 1–2 pixels, areas 1048/1057/1068/1058 pixels and centroids vary. These are encoded-frame measurements, not shader-rendered silhouette acceptance. `reference-measurements.json` records source hashes, times and contours; `measure_reference.py` reproduces them.
- English Archer's preview controller has Base Layer and Shoot layers. The prefab explicitly selects `Archer_Idle`; `Archer_Shoot_Idle` supplies static equipment transforms. This distinction avoids mistaking a static weapon clip for the body motion source.

The reusable reference is therefore four-frame shape/pose variation plus a smooth 0.01-unit bounce over a two-thirds-second cycle. Exact native sprite deformation cannot be recreated by assigning the RGBA Priest an unrelated vegetation material. An editable, coordinated body transform approximation is appropriate; per-part random displacement risks reopening shoulder seams.

## Final review scope

Check the frozen seven clips for coherent parent motion, unchanged static shoulder sockets, grip and loop continuity, no residual perpetual motion after Death, animation-time pause semantics, no shared runtime/shader/other-role changes, and retention of manual editing paths. `reviewer-current-before.json` snapshots the current working tree after the shoulder fix, including existing material changes; this is not the old pre-shoulder baseline.

## Final results

- `review_final.py` independently sampled final YAML with a separate Constant/Infinity-aware evaluator: 921 total regular/key-neighbor samples, seven clips each with 65 unique bindings; all values finite, loops close, palm/grip/staff maximum error below 6.32e-10 and Cast at 0.5s→Heal at 0s world-matrix difference exactly zero. It does not call the authoring pose function or shared QA sample method.
- The original repaired rest transforms are unchanged beneath the added common `Rig/BodyFeel` node. Both shoulder sockets remain unkeyed. Six Priest wrappers resolve every clip binding to a unique hierarchy path. All 111 existing modified materials retain their prior SHA256.
- BodyFeel is an editable animation Transform track shared by the body, head, sleeves and staff; no individual random part offsets or shader clock were added. Death holds the feel node at identity throughout; Hit returns it to identity from 0.25s. With no shared runtime/shader changes, the effect follows Animator evaluation/speed rather than an independent wall clock. Pause behavior is a static architectural conclusion, not a Unity runtime test.
- The first concern about the 0.65s reset was resolved against actual `English_Spear/Animations/Spearman_Idle.anim`: that native PPtr track also returns to its first sprite at 0.65 before its 0.6666666 stop. Identity persists across the loop boundary, so this is a slightly longer first-pose hold rather than an isolated 1/60-second extra pose. Describe this as four distinct poses with the Spearman return timing, not four strictly equal holds.
- Independently inspected `Priest-Idle-four-poses-same-scale.png`: all four sampled poses retain connected shoulders, visible hand/staff and restrained whole-body variation. The GIF viewing tool exposed only initial frames, so no claim of independently watching GIF playback is made. Final subjective motion feel is explicitly left to user preview.

No Unity launch, compilation or runtime visual pass is claimed. Matching cadence/structure is distinct from final user judgment of the motion feel.
