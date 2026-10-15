# Match the original characters' subtle animated feel

User notices a persistent subtle wobble in existing BadNorthReusable characters, including their default pose, and asks for similar motion on the authored new character. Investigate material versus animation before implementing. Current authored character is Priest; retain the selected eight-part artwork and the just-fixed20node rig with two static shoulder sockets.

Initial source evidence: active Shared/Shader/Unlit_ColoredCharacter.shader has no time-driven displacement or UV noise. Spearman_Idle animates the body Sprite at0,.16666667,.33333334,.5 seconds and resets near the .6667-second loop end; Archer_Idle uses the same four frames plus a .01-unit vertical BounceAnim excursion. BadNorthCharacter starts the default animation on enable. Thus an animated default pose can appear to wobble despite a static shader.

Implementation must match the observed cadence with a restrained, editable approximation suitable for the cutout rig. Do not describe transform approximation as identical sprite deformation. Preserve shoulder connection, shared wrist/staff motion, static fitting offsets, animation timing and actual healing callback. Avoid independent part noise that reopens seams. Consider loop seams, Cast→Heal phase continuity and death settling.

Owners: implement_assets investigates/measures and implements Priest assets/generator/QA, README and VALIDATION_REPORT; review_restore independently checks source attribution and changes; leader owns scope, visual review and handoff. Snapshot current modified worktree before changes so this task does not undo the shoulder repair or unrelated111material edits.

Scope excludes original character changes, shared-runtime/shader changes without new evidence, Unity launch/compilation, Git commit/push and new artwork. Validate final serialized curves, representative rendered animation, preserved hierarchy/geometry contracts and reference hashes. User Unity visual acceptance remains an explicit gate.
