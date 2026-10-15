# Priest shoulder connection repair

2026-10-15 user screenshot shows both sleeves still visibly disconnected from the robe shoulders in BadNorthPreview. User requests that the rig and corresponding animation nodes be repaired before manual animation refinement. Earlier nonzero opaque-overlap checks did not establish a convincing shoulder connection.

Scope: retain the chosen red-haired gold-headband eight-piece appearance. Correct sleeve/shoulder attachment and editable bind placement; synchronize all seven existing animation clips and six Priest combat wrappers, generator/authoring metadata and verification. Preserve wrist/staff attachment, existing timing and gameplay. No new character design, no Unity launch/compilation, no commit/push in this repair.

Initial working tree: Priest source/scripts have no user diff. Numerous unrelated Spine materials and Client/.vscode contain pre-existing local changes; preserve them exactly.

Implementation: /root/implement_assets. Independent review: /root/review_restore. Leader owns scope, visual inspection and handoff. Save before-state evidence before modifying assets.

Success checks: visible broad shoulder/sleeve connection in idle and movement/casting extremes, not just a single point touching another part of the torso. Show enlarged before/after samples. Check all seven serialized clips, binding paths, static fitting offsets versus animated properties, wrist/staff continuity and wrapper reference integrity. Clearly distinguish offline visual checks from user Unity acceptance.

Chosen repair: Body → ShoulderSocketLeft/Right (static fitting positions) → ShoulderLeft/Right (animated joints with zero local offset) → sleeve and hand/staff chain. Sleeve roots are embedded into the existing circular shoulder art. No bitmap, material or shared runtime changes. The seven existing clips use the migrated paths and do not bind either socket. User questions clarified that the six synchronized combat Prefabs represent blue/red variants in three tiers of the same Priest, all sharing these animation clips.
