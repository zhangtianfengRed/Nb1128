# Shoulder connection validation — 2026-10-15

Frozen source/7clips/6wrappers and offline QA; independent review PASS (REVIEW.md). User-selected red-haired eight-part appearance, original PNG/slices/materials/skills/timing preserved. No Unity launch, compilation, commit or push.

Root cause: sleeve pivots were at narrow top tips, while animated shoulders sat at the lower edges of the robe's built-in round shoulders. The prior whole-arm ROI overlap could be satisfied by a side tip or hand overlapping the robe and did not prove a broad sleeve-root connection. This task's baseline reproduces minimum broad-root width0 for both shoulders despite the historical nonzero overlap checks.

Fix: Body→static ShoulderSocketLeft/Right→animated ShoulderLeft/Right→original Arm/HandGrip/Staff. Static positions L(-.078,.255,0),R(.086,.278,0) bury the sleeve tips and connect the wide cream sleeve faces inside the round shoulders. Socket offsets have no animation binding; animated shoulders use local position0. User can adjust Socket Local Position without every clip resetting it. Existing arm-front ordering keeps palms readable; wrist/staff chain remains intact. Source is20nodes/8Sprite,2staticSockets,62bindings per clip. No shared runtime C# changes.

Validation:

- badnorth-verify-priest.py PASS: all7 final serialized clips ×121 Hermite/quaternion samples; all paths/defaults valid; static sockets never keyed; animated shoulder positions0; grip/shaft, face clearance, support soles, loops, Cast.5→Heal0 world continuity. Cast.8/release.5/Heal.3 unchanged.
- Stronger seam test uses specified white sleeve-root and circular shoulder atlas patches only, excluding hands, blue cuffs and robe. Contiguous cream overlap must persist across12 source texture rows and be at least.022 local units wide. Actual all-action minima L.025487805/R.025410959; before-state minima0. Evidence: shoulder-root-width-metrics.json and serialized-motion-metrics.json. This is a geometric regression check, not sole visual acceptance.
- Enlarged Idle/Run/Cast/Heal before-after full/local images and all7 GIF/16-pose sheets produced from final serialized curves in this folder. Leader and independent reviewer inspected representative poses and accepted the broad connection; full offline animation evidence remains available for user.
- Six Priest visual wrappers synchronized; 90mapped/66retained/156GUID local/external closure, original wrapper colliders/hooks preserved. Other150prefabs,23JSON andPreview bytes unchanged. Original258 reference resources and111 independently captured pre-existing user-modified materials match hashes. Shared runtime committed content unchanged; runtime hashes recorded separately. Existing Spine material changes are preserved, not attributed to this task.
- Source generator still requires explicit --rebuild-parts-overwrite-clips; default authoring protection retained. README contains current20node structure and static Socket hand-edit paths. Editor authored-preserve behavior unchanged.

Evidence: baseline/ and baseline-hashes.json saved before modification; immutable-final-hashes.json records final source/scripts/6wrappers/QA and preservation evidence. Independent review snapshot: reviewer-final-asset-hashes.json.

Not run: Unity import/compiler/Console or live battle/UI validation, per user instruction. Exact Unity pixels, final visual quality and subsequent manual animation refinement remain user editor checks. No further art/style iteration performed.
