# Independent final review — curated wave 1

Reviewer: review_restore, independent of both implementation owners.

**Conclusion: PASS for the specified static/offline scope. No confirmed unresolved blocker.** Unity import, compilation, Editor recipe load/save, GPU rendering and battle/UI execution were not performed, per the user's constraint. These remain explicit runtime and human gates.

## Findings resolved

1. GuanYu initially used a Twohanded slot whose attack had no independent weapon Transform curves. It now uses the real SpearAim/SpearAnim/Spear_0 chain and is accurately described as thrusting, not newly authored slashing.
2. Generic Prepare would process the new editable Source/Base prefabs. BadNorthBuild now recognizes catalog-listed authored sources before generic material/controller preparation and validates their character/controller without converting them.
3. Mage's replacement mesh staff initially lacked sprite death fading. Seven private clips/controller now carry four material-alpha tracks each. Independent comparison confirmed original runtime curve values/timing, editor mirrors and all 28 path/property CRC/type bindings; Death ends at alpha zero and normal clips restore it. Original Priest assets are unchanged.
4. Replacing the entire original spear sprite also removed its baked glove. GuanYu now has two minimal glove surfaces at the original grip, sharing the exact animated parent with pole/blade/collar. The original spear renderer remains disabled, so no duplicate weapon is drawn. The final image visibly shows the glove surrounding the shaft. All 15 original spear clips lack separate renderer alpha/enable tracks, so no invented fade adapter is required.
5. First comparison crops hid the new blade and had empty references. Final same-scale sheet includes complete weapons and three visible original PC characters; blade reduced, shield recolored dark red. Saturation, broad shape/color treatment and contrast are compatible with the source direction. Five silhouettes differ through casting staff, elite spear, curved blade, large shield and heavy body. This is an offline reviewer visual assessment, not user acceptance.

## Independent evidence

- `reviewer_protection.py`: 9199 original files, no missing files. Exactly 30 approved wrappers plus five authorized hook files changed; the remaining 9164 are byte-identical. This protects original Priest, previous generated works, reference configurations, skill/gameplay code, wrapper meta/GUIDs and other wrappers. Hooks are Preview scene, BadNorthBuild, BadNorthHeroCreator, BattleUnitTint and BadNorthUIPreview. New files are separate additions; documentation changes sit outside this resource/code baseline.
- `reviewer_wrappers.py`: compares the 30 final wrappers with independently captured pre-task YAML, preserving root/body/attack-hit-health attachment documents and collision components (only body's visual child list is exempt). All 30 metas match original hashes; marker is on the same root GameObject as BadNorthCharacter. Other 126 wrappers remain byte-identical under the protection check.
- Preview scene: removing exactly the five new prefab-reference lines restores the independent pre-task SHA256. No other scene change is hidden by an exemption.
- `reviewer_recipe_pixels.py`: resolves all 14 saved choices (10 body, four Caesar shield) against the unchanged baseline appearance and actual mesh/body coverage, replays the reviewed offline model, and compares real serialized float textures. Maximum channel error 2.97e-8; alpha matches float32 exactly. This is model/asset consistency, not C# execution. Mage's independent atlas/source is available through its catalog entry, and its six public actions exclude Heal.
- `reviewer_mage_alpha.py`: seven private clips × four material tracks, original float curves retained, editor/runtime and CRC binding checks pass. `reviewer-spear-visibility.json` records the 15 spear action checks.
- `reviewer-grip-results.json`: all five GuanYu mesh pieces share Spear_0; original renderer disabled; glove geometry lies at the source grip. Final contact sheet was visually inspected after the glove addition. Existing 24-pose motion reference sheet covers Athena/Caesar/Charlie against original actions; it does not claim to be a new-weapon exhaustive GPU motion test.
- Integration owner reports and frozen manifest: 30 new wrappers, 7748 protected files within its baseline, 329 reachable dependencies, 17 materials; total mapping becomes 20 roles / 120 wrappers, with six roles / 36 original wrappers remaining. Its distinct baseline count is not confused with the independent 9199-file count.

## Code and contract review

Authored-source validation matches catalog path and unit, restricts source location, and locks incompatible custom-weapon replacement. Save preserves persistent owned materials/textures and the source-to-recipe relationship. Old recipes keep their existing behavior. New curated marker applies only to new sources/instances; ordinary team tint uses .12, while nonwhite effects and unmarked characters retain the previous amount 1. Marker is on the actual character root so battle scale ×2.5 and marked UI division by 2.5 preserve authored scale. Source scales are Mage 1, the three English compositions 1.12, and Charlie's original Tank 1.25.

The UI mapping adds only the five approved IDs. Mage still uses the configured offensive IceBall callback and no selectable healing action/sigil. Charlie retains the original gameplay root DOJump and Run visual; there is no added jump displacement or damage event. No skill/stat/config adjustments were made to accommodate art.

The final TASK/HANDOFF/VALIDATION_REPORT boundaries and counts were checked. The three new asset-standard rules accurately capture the weapon-motion, fade/reset and authored-source protection lessons. No portraits or Git operations were performed by this lane.

## Remaining gates

Actual Unity import/compilation, recipe load/save/reopen, material-alpha playback, battle/UI team/effect rendering, pooled death/reset and subjective art acceptance remain unverified. Offline images approximate Unity shading/antialiasing. New geometry is project-authored; it is not represented as extracted PC equipment. GuanYu's motion remains the existing spear thrust. These limits are documented rather than reported as runtime PASS.
