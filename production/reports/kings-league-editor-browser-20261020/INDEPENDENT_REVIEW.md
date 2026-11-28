# Independent static review — Kings League migration

Reviewer: /root/viewer_review (independent review; no implementation ownership).

## Findings

No unresolved blocking finding identified in the reviewed final sources. Two concrete issues were raised and fixed by the runtime lane: the ambiguous `AnimationState` type import (UnityEngine vs namespaced Spine), and default idle selection that failed on prefixed actual animation names. Root/runtime additionally corrected animation framing and edit-mode visibility during this review.

## Independent evidence

- `baseline-before.json`: 35,784 original paths across Assets, Packages, ProjectSettings, and xls(1)/xls. The full scan overlapped the authorized integration window; `integration-scope-before.json` and its ZIP are authoritative before-state for the 160 changed original files.
- `independent-protected-hash-check.json`: all baseline paths outside those 160 and the new KingsLeague subtree match SHA-256; no missing or unexpected changed original files. This covers old Spine plugin, reference configuration, project/package settings and workbooks.
- `independent-binary-metadata.json`: 302/302 original HD/4k skeletons parsed successfully as actual Spine 3.6 binary; actual animations, duration, skins and events recorded. Independent JavaScript parser uses pixi-spine-runtime-3.6 3.1.3 with its erroneous readStringRef calls adapted to the actual 3.6 inline-string format; display APIs are stubbed and are not a rendering test.
- `independent-mapping-check.json`: all final 26 mappings resolve actual idle/run/defeated and attack clips. Final 1020 mapping is bandit_chief. Lists derive from binary, not Unity clip names.
- `independent-guid-closure.json`: 1,568 files under new subtree, zero new duplicate GUIDs and zero unresolved GUID references in its serialized assets, materials and prefabs.
- Independently examined old-vs-new diffs for BaseAnimator, BaseMonster, BadNorthUIPreview and MonomerBloodSkill. Changes add presentation bridges; existing damage/skill/stat ownership remains in existing systems. Wrapper generation preserves root/body/attachment documents and metadata, replacing visual descendants.

## Source checks

Namespaced 3.6 runtime avoids overriding the installed Spine namespace. Renderer uses runtime DrawOrder, weighted MeshAttachment.ComputeWorldVertices, clipping start/end, atlas UV inversion, PMA light/dark colors and per-slot blend modes; owned temporary Mesh/Material objects are destroyed. Calls match the copied 3.6 source signatures statically. Browser loads its names/skins from SkeletonData and cleans PreviewRenderUtility/GameObject on close/change. Attack sequence length drives unchanged interval scaling; its single pending callback is cleared before invocation, guarded against callback reentrancy by revision, and cancelled on action change/disable/hide/destroy. Generic attack control cues are excluded from hit-marker matching. Most data contains dust/idle cues rather than authored hit markers, so explicit release boundary or single-clip midpoint fallback remains necessary.

## Unperformed gates / remaining risks

Per explicit user instruction: no Unity startup, refresh, compilation, C# compilation, PlayMode or EditMode tests were performed. No visual rendering test was performed. Unity import/compile compatibility, facing, battle-camera sorting, PMA appearance, skill timing, attack speed changes, death/revive/pool reuse and UI framing require the user's editor pass. Attack fallback timing is a declared presentation approximation where source data lacks hit markers; the damage computation remains unchanged. Stage transitions are frame-quantized and should be checked at low frame rate/high attack speed.

## Final bounded incremental review

Reviewed the final ResetPose/ExecuteAlways/default-idle normalization, 24-sample animation-and-skin fitting, bone-based projectile origin, and reordered release/callback changes without rerunning unrelated tests. No new blocking finding identified. The AnimationState alias remains explicit; ClearTracks/SetToSetupPose/WorldX/WorldY calls exist on the copied 3.6 API. ResetPose clears tracks before setup pose, and battle Initialize invokes it before returning to idle on pool reuse. Edit mode only initializes geometry; its automatic LateUpdate tick remains gated to play mode. Preview fitting restores speed, resets pose, restarts the selected animation and frames the union of its 24 samples; mirror adjusts the camera center.

Shot-origin conversion applies the same `(bone world - origin) * normalization` used by mesh vertices, then TransformPoint, so parent scale/reflection/rotation/translation are included once. Release-stage Play applies world transforms/mesh before synchronous damage callback. The callback is consumed before invocation; revision/attacking checks still prevent a reentrant action change or cancellation from being overwritten afterward. Extreme frame-step stage skipping remains part of the already-declared low-frame-rate visual gate.

README states the 151-library/26-role/156-wrapper scope and compilation/rendering boundary accurately. Incremental inspection found no `.meta.meta` under the new subtree. No compilation, Unity startup, resource refresh or rendering execution performed for this addendum.

## Commit-scope incremental review

Reviewed the generated `git-staging/ui-staged-final.cs` against its HEAD snapshot with end-of-line differences ignored. Its semantic delta contains only Kings League presentation support and `IsMapped` coverage for all 1001–1026; no prior card-size/fitCard/cardProfile/FitCardStage changes remain. It retains the HEAD five-argument Create API and address-based preview key, while selecting KingsLeagueCharacter when available and preparing the new renderer/bridge. This verifies the generated staged candidate; the leader applies and checks the index separately.

The three vendor text metadata files (`LICENSE.txt`, `SOURCE_HASHES.json`, `UPSTREAM.md`) now use TextScriptImporter. AssemblyDefinitionImporter remains only on the actual assembly-definition file. No compilation or Unity interaction performed.
