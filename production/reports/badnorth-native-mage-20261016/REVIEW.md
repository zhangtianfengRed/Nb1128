# Independent final review — native Mage and short weapons

Reviewer: review_restore, separate from both implementation owners.

**PASS for the scoped static/offline work; no confirmed unresolved blocker.** Unity import, compilation, actual Editor recipe load/save, GPU rendering and gameplay were not executed. These remain explicit runtime/human gates.

## Findings and resolutions

1. **P1 snapshot corruption, fixed:** snapshot code reused its report-path variable in asset loops, so the 7923-file baseline JSON overwrote old `Curated_1006_Mage/Source/MageParts.png.meta`. This caused the apparent missing baseline. Independent changed-file inspection caught it despite the implementation's broad Mage-directory exemption. Owner restored exact original bytes from the verified archive and changed the variables to `baseline_path` / `entry_path`. Final independent hash check confirms restoration. Miswritten JSON is retained explicitly as recovery evidence, not a newly sampled baseline.
2. **P2 recipe mismatch, fixed:** first native Mage baked Beanie minion0 but kept squadLevel3. Final squadLevel1/identity0 matches C# composition rules. The read-only reconstruction verifier passes exact Parts pixels, all 27 palette keys and serialized float lookup agreement.
3. **P2 concave triangulation, fixed:** short crescent initially used a fan with area overlap. Actual saved final meshes use ear-clipped front/back faces and side extrusion. Independent mesh decoding confirms triangle/polygon area equality, positive depth, authored total length .67 and grip-to-tip .49.
4. **Verifier contract corrected:** actual source death is Spearman_Death, not a fabricated Spearman_Fall. The native action inventory is retained; no Priest action is forced into the new character.

One reviewer-script defect was also corrected: original zip CRLF prevented Transform documents from being parsed, yielding a zero comparison count. Normalization and a required positive count were added, then rerun successfully: Athena 10 source + 10 output and GuanYu 15 source + 15 output existing Transform values are unchanged. The independent triangle decoding was not affected by that parser defect.

## Actual result reviewed

- Mage active Source/Base and output use the PC English_Spear hierarchy, native body/material/controller and 15 actions. Root fileID1001 and existing output GUID are retained. The soft cap, gray-blue body and warm-white cap/grip/staff tip follow the user's latest accepted pairing; brown/red is not imposed.
- The staff uses the real animated SpearAim/SpearAnim/Spear_0 chain. Original weapon renderer is disabled and grip retained. Shaft/stone have three-dimensional thickness; final eight-direction image shows vertical staff visibility. Original planar-hand behavior can make grip surfaces narrow at exactly vertical aim; this is documented, not represented as volumetric hands.
- Athena/GuanYu short equipment is present in both source and output. Bodies and existing transforms are not scaled down. Visible grip remains at the source position. Final fixed-scale before/after image includes the Mage length reference and distinguishes spear/crescent tips.
- Recipe equipment0 and catalog lockedEquipment preserve the short custom source through rebuild. Source paths/unit mapping, the Creator's English_Spear Mage alias and strict native-body validation agree. The short-weapon outcome does not depend on an unknown JSON field.
- Existing runtime and UI code did not change this round. The retained curated marker/tint/scale policy remains intact. Mage uses the existing Spearman attack: .5-second native clip, .3-second release, rescaled by the existing attack interval path; the existing single gameplay callback still invokes offensive IceBall. No new healing, jump, aim or damage adapter was added.

## Independent final evidence

- `reviewer-final-protection.json`: original 9338-file baseline, **28 exact authorized existing-file changes, 9310 byte-identical, zero missing**. Changes are 18 wrappers, three source/output pairs, Mage/Athena recipes and the two Creator/catalog hooks. Original Priest, original PC resources, Caesar/Charlie, earlier works, all configuration/skills, runtime/UI/Preview scene and all unrelated 138 wrappers remain protected. Unused old Mage files, including the repaired meta, remain unchanged.
- `reviewer_wrappers.py`: all 18 final wrappers compare against independently captured original YAML; root/body values, gameplay attachment documents, collisions and meta/GUIDs are preserved, with only the body's visual child list exempted. Marker remains on the character root.
- `reviewer-baseline-archive-proof.json`: every entry in both implementation archives and independent 6+12 wrapper archives matches the original frozen baseline. No current-state rebase was used. The previous-wave manifest matches its original hash recovered from the miswritten baseline JSON and remains historical evidence.
- `reviewer-short-geometry-results.json`: actual mesh triangles/area/depth, .67/.49 lengths, source/output Transform preservation and recipe locking pass. The check reads serialized meshes rather than merely trusting generator constants.
- `badnorth-native-mage-verify.py` was independently rerun: exact recipe-to-Parts reconstruction, 27 matching keys, float lookup error below 1e-6, native actions and volumetric staff pass. This is execution of the reviewed offline model, not C# or Unity execution.
- Implementation frozen manifest reports 18 replacements / 138 protected other wrappers, 137 reachable dependencies and 21 materials. Its broader directory-based protected count is not substituted for the independent exact-file scope result above.

## Limits and handoff

Final first-look, eight-direction and same-scale short-weapon comparison images were visually inspected. They are CPU approximations, not Unity screenshots. Actual import/Console, recipe load/save/reopen, live attack/death/pool reset, UI/battle presentation and subjective user acceptance remain unverified. New Mage attack is the existing wand-forward thrust; no new casting animation is claimed. Old split Mage assets are retained for recovery but are not the active source/output. No portraits, Unity launch/compilation or Git operations were performed by this lane.
