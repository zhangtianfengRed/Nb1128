# Native puzzle rebuild validation

Status: source assets/animations/six wrappers and offline QA frozen together; independent final review PASS with no unresolved concrete findings (REVIEW.md). User Unity visual acceptance remains a gate. This supersedes the rejected 18-node shoulder/sleeve rig, not a claim that its prior checks proved the new direction.

Implemented: native English_Spear hierarchy and whole-body encoded frames; original Archer PartTex SDF offset(256,128); new square RGB-only ColorTex with full encoded.rg domain; one native-axis staff, one frame-tracked white/gold mitre and a separate success-only heal sigil. Original pixels/clips/SDF are untouched. Seven actions use original native reference curves; Cast .8/release .5 and Heal .3 remain synchronous with unchanged skill300001. Original root1001, loading GUIDs, preview18refs, six wrappers/hooks/colliders are preserved.

Executed with `C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe` (Pillow and NumPy installed):

- `production/scripts/badnorth-create-priest.py`: generated source resources, clips/controller/meta; active entry no longer calls the old split-limb authoring.
- `production/scripts/badnorth-integrate-prefabs.py --write --only-role 1005`: synchronized only the six Priest combat wrappers.
- `production/scripts/badnorth-verify-priest.py`: PASS. Seven clip timings, final PPtrCurveMapping equals final runtime PPtr key order, fullRG/originalSDF shader contract, sigil reset, root/metadata stable; six original wrapper invariant hashes match; 150 other prefabs, 23 configuration JSON, 156 loading GUIDs, preview bytes unchanged; all258 independently captured original references unchanged.
- `production/scripts/badnorth-integrate-prefabs.py`: PASS 90 mapped, 66 retained, 526 reachable resources,147 controller clip references,313 animated paths,15 relevant materials transparent3000/ZWriteOff.
- `production/scripts/badnorth-align-material-queues.py`: PASS historical13-material repair inventory; new Priest material policy remains separate, no invented baseline.
- `production/scripts/badnorth-priest-native-qa.py`: PASS final serialized YAML 7×61×10 directions×2 mirrors =8540 samples. Reads actual Hermite slopes (including native Infinity step channels), normalizes quaternion hierarchy, applies Priest planar LateAim, verifies staff projected plane remains visible and Cast.5→Heal0 world transforms coincide. Renders seven GIF/16-frame sheets and combined Cast→Heal; encoded texture is interpolated before RGB/SDF lookup.

Baseline: `baseline/` and `baseline-hashes.json` contain the complete pre-rebuild owned source+six wrappers+manifest evidence. `independent-native-reference-baseline.json` separately captures258 original reference files. Old source art bytes remain unchanged; only the old sigil effect slice is runtime-reused, not old shoulder/sleeve parts.

Fixes found during implementation: inherited source scene root position10.053 normalized to origin; truncated Hit PPtr cache rebuilt to match its forward/reverse sequence; Priest-only planar runtime Aim (root implementation) avoids vertical flat-staff disappearance; Editor authored-preserve whitelist accepts explicit NativeEncoded body and SpriteRGBA equipment without canonical APK rewriting.

Not covered: no Unity launch, client compile, Unity import/console or actual game acceptance per explicit user instruction. CPU derivative/SDF antialiasing is approximate and does not prove exact Unity pixels. Latest user identity request is implemented as one mitre with a clear gold cross and simplified cream/blue RGB lookup; no independent shoulder/sleeve rig restored. Final game visual acceptance remains with the user. Gameplay/skill execution is unchanged and still requires real battle visual confirmation.

Gate status: Gate0 client compilation NOT RUN; Gate1 Unity tests NOT RUN; Gate2 static asset/reference/serialized-animation checks PASS; Gate3 Unity preview, actual battle/UI and user visual acceptance NOT RUN. Main additionally inspected final Idle/Run/Cast/Death offline renders and independently reran badnorth-verify-priest.py PASS. Offline renders are not Unity screenshots.


Final headwear increment: one SpriteRenderer child of the actual whole-body renderer, order5, shared RGBA equipment material. Actual head opaque point cloud and UV Jacobian determine center/up; brim seats 14% of visible head height below its top. Bottom-center pivot uses the real opaque center strip of the generated PNG. Position/Rotation/Scale use Infinity step tracks at the final native PPtr times, including explicit defaults for Cast/Heal and reversed/Idle-reset Hit. Death inherits original body3D rotation. All23 actually referenced body frames pass opaque hat/head intersection; minimum412 pixels at1500 pixels/local unit (CPU SDF approximation). No source bitmap crop/resize/repaint.

Final source/preview hashes and timestamps: `native-freeze-evidence.json`. SourcePrefab, six wrappers, NativeIdle-final, seven action sheets/GIFs and Cast-to-Heal GIF are from the same final generation. Hat/PNG bytes, original258 references, six wrappers/hooks and150 unrelated prefabs are checked by the read-only commands above. Independent review remains separate; no Unity launch or compile.
