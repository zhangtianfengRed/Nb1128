# Active Session State

## Current Task: Kings League full roster migration and editor browser (2026-10-20)

- User superseded initial HTML request with Unity editor browser for 151 complete Spine 3.6 groups, then explicitly expanded the pilot to ALL existing active roles and synchronized animation playback. Preserve gameplay code/skills/stats, replace visual roster. Do not compile (including standalone C#), launch Unity, refresh/import assets or enter Play Mode; user opens editor for verification.
- Ownership: root coordinates/imports data/records; spine_runtime implements namespaced official 3.6 core + renderer/asset + editor browser; unity_integration owns 26-role/team-level visual wrappers and gameplay/UI animation bridges; viewer_review owns independent baseline, protection and static review. Keep original 4.2 package API available for remaining code consumers; new visuals use the matching 3.6 runtime.
- Reports: production/reports/kings-league-editor-browser-20261020. Source: D:/kings-league/EditorReady/Spine; 151 complete groups/302 packages; banner+flag orphan skeletons excluded from complete catalog. Current phase implementation; compilation/live rendering/animation/gameplay/UI human gates pending.
- Implementation and independent static/incremental review now complete: 151 HD groups/459 data files/151 definitions; 26 mapped sources/156 wrappers; 4 existing presentation bridge scripts changed. Actual 302 binaries parse; all final26 action mappings valid, 1020 uses bandit_chief. 160 original authorized before-state captured; remaining35,784-baseline protected scope has no unexpected change/missing. Root import/ref check846newGUID/791protected/0failures. Default prefix-idle/type alias/pose reset/true bone shot origin/release-before-callback/frame sampling and metadata cleanup reviewed. All lanes frozen after final static review. User opens Tools/Kings League/角色动画浏览器; no Unity/refresh/compile performed; all runtime/human gates remain pending. README, VALIDATION_REPORT, independent review and retro/promotion review recorded.


## Current Task: Edit existing assembled characters (2026-10-16)

- Complete for scoped implementation/static-offline validation. Creator now loads 13 recipe/output works, exposes compatible samples/parts with folded advanced controls, supports single-image export/override and private input persistence, and separates update from copy with backup/identity checks. Existing color-block UI removed; legacy palette replay retained. Native UVs preserved; known constant-UV custom weapons receive instance-only UVs when overridden. hero_editor/implement_assets frozen; independent review_restore REVIEW accepts with no unresolved blocking finding. Root reran static verifier, 12 custom/12 shield triangle-pattern checks and 5 actual helmet mask isolation checks. Original7958 files: only authorized Creator/README changed,7956 unchanged,0missing. VALIDATION_REPORT/HANDOFF/TEXTURE_BACKEND/retro complete; two project asset-standard rules promoted. No existing works/wrappers regenerated, no battle inline-copy synchronization, no Unity launch/compile/Editor save execution/Git. Runtime and human gates remain unrun.

- Scope extended: per-character appearance texture export/replacement with same layout, independent saved texture/materials; user explicitly removes color-block UI. Preserve old palette data/application only for legacy visual compatibility, export actual composed appearance, apply new image override last. implement_assets owns new texture helper, hero_editor Creator/recipe/store integration, review_restore independent. Protect native encoded animation images and shared source/importers; no existing character regeneration during tool implementation.

- User wants assembler to read current generated characters for adjustment. hero_editor owns discoverable Prefab/list+Recipe loading and explicit update vs save-copy with reference-safe failure handling; review_restore independent protection and review; root coordinates. New report badnorth-existing-character-edit-20261016. Do not regenerate existing works/battle wrappers during implementation. Preserve authoredSource and output GUID/browser identity; do not claim battle inline copies auto-sync. No Unity/compile/Git.

## Current Task: Native assembled Mage correction (2026-10-16)

- Complete for scoped static/offline work: Mage now PC English_Spear/Beanie with approved gray-blue/warm-white,27 palette choices,15 native actions and volumetric short wand; Athena/GuanYu independent short weapons total.67/grip-tip.49 at same scale. Existing3 browser identities unchanged;18 battle wrappers synced,other138 protected. Independent REVIEW PASS:9338 original files,28 authorized changes/9310 unchanged/0missing. Snapshot variable bug restored old MageParts.meta exact hash and fixed; no outstanding finding. Root reran Mage verifier and viewed fixed-scale/8direction images. VALIDATION_REPORT/HANDOFF/retro complete; existing asset standard sufficient. No Unity/compile/Git; runtime and human gates remain unrun. All lanes frozen.

- User extends scope to shorten Athena/GuanYu weapons to roughly first-look Mage wand length. implement_assets owns two new short weapon variants+18wrapper integration; hero_editor owns Mage and shared creator/catalog; reviewer audits original baseline with new authorized18 targets/other138 protected. Keep character scale/grips/hands, no original source edits.

- User rejects split-Priest Mage and requests actual PC assembler body/actions with only held weapon replaced; latest clarification preserves current Mage gray-blue/warm-white; screenshot only references comfortable color intensity and relationships, not its exact hues. Approved English_Spear independent grip and simple shorter wand, cloth head option. hero_editor sources/recipes/creator, implement_assets scoped six wrappers/attack-aim compatibility, review_restore independent protection and review, root visual direction. Same Curated1006 output identity; protect other150wrappers/originalPriest/otherfourworks/configs. TASK under production/reports/badnorth-native-mage-20261016. No Unity/compile/Git.

## Current Task: Curated replacement wave 1 (2026-10-16)

- Complete for implemented/static-offline scope: five curated works (1006/1011/1012/1013/1015), editable v4 recipes and protected Source bases, Preview + battle/UI integration. Final30 wrappers verified;126 others unchanged; total120 mapped/36 original. Independent REVIEW PASS,9199 originals only30+5 authorized changes/0missing,14palette choices replayed, Mage7×4fade tracks and GuanYu restored grip verified. Root inspected final PC comparison and reran recipe verifier PASS. Reports/retro/asset-standard promotion complete. All lanes frozen. Unity import/compile/editor load-save/battle runtime/human visual gate NOT RUN; no Git publication. See production/reports/badnorth-curated-wave1-20261016/VALIDATION_REPORT.md.

- implement_assets recovered capacity and completed 24-pose original/new comparison; integration execution ownership returns to that lane after hero source freeze. Root inspected the full attack/run comparison; reviewer remains independent. Root does not concurrently execute migration.

- Integration lane completed scripts and scoped runtime/UI hooks but hit two consecutive capacity errors before execution. Root takes execution of its existing integration/verifier scripts after source freeze, not new implementation. hero_editor retains source/creator fixes; review_restore remains independent. Review additionally identified Mage custom mesh staff must follow death fade and reset, with original Priest protected.

- Latest steering clarified: different hues are allowed; match existing Bad North color intensity, saturation/value contrast, shading, material finish and simple shapes so the batch feels produced by one workflow. Source palette is a reference, not an exclusive allowed-color list; use side-by-side comparisons. GuanYu foundation corrected to English_Spear independent weapon hierarchy with a simple new crescent blade (native thrust actions); Twohanded's baked weapon/static slot rejected to avoid floating or doubled weapons. Charlie retains native Tank weapon. Existing lane owners resumed; no Unity/compile/Git.

- User authorizes handcrafted first replacements for remaining roles, then clarifies missing equipment can be newly designed around existing animations/grips. Locked5:1006Mage(Priest clone/new staff),1011Athena(Spear),1012GuanYu(Twohanded/new crescent blade),1013Caesar(SwordShield),1015Charlie(Tank). Root art direction; hero_editor new assets/v4 recipes/minimal tool support; implement_assets battle/UI integration; review_restore independent and protected baselines. TASK under production/reports/badnorth-curated-wave1-20261016. No random combinations, no gameplay/config changes, no old Priest/works overwrite, no Unity/compile/Git.

## Current Task: Character assembler regional palettes (2026-10-16)

- Complete for implemented/static-offline scope: v4 body/equipment connected-region replacement, major/detail groups, region locator, per-block white/restore and global controls; old recipes retain legacy behavior until explicit conversion. New independent Palette_Demo registered by exact one-line Preview append. Leader reran48-case verifier and verify_closeout PASS;6062 old assets+50JSON unchanged except that exact scene registration. Independent REVIEW.md accepted, no confirmed blocker. Source shaders/textures/materials/prefabs/recipes preserved. Reports under production/reports/badnorth-palette-20261016; retrospective and existing asset standard updated. All lanes frozen. Gamma only; Unity import/compiler/editor save/rendering and human visual gate remain NOT RUN. No Git publication.

- User wants independently recolorable original color blocks for new compositions; clarified existing characters must remain unchanged. hero_editor owns editor/v4 recipes; implement_assets isolated palette helper/new asset path; review_restore independent review and baseline. Root coordinates. Preserve shared source textures/shaders/materials/prefabs and all prior generated works. Scope TASK.md under production/reports/badnorth-palette-20261016. No Unity/compilation, portraits or Git publication.
- Implementation phase: hero_editor also owns badnorth-palette-verify.py and report-only fixtures; implement_assets owns BadNorthColorBlocks.cs and new ColorBlockSprite shader. Independent review raised source-key collision and bilinear color fringe risks for correction. Existing6062 assets and50JSON protected; no output regeneration of prior works.

## Current Task: Runtime appearance variants (2026-10-16)

- Implemented and independent static/offline review accepted: v3 hero/minion branches, squad levels and Standard-hero Giant scale with Billboard compensation,23 equipment entries including8 random Berserker shields,5 banner shapes/13 source trait motifs, portable mask shader and visible wave, fixed-scale rulers in creator and original Preview. Four animated examples registered; Giant has persistent banner. Leader30lookup/4example verification PASS and5696 protected pre-task files unchanged. REVIEW.md, VALIDATION_REPORT.md, BANNER_VALIDATION.md under production/reports/badnorth-variants-20261016. Unity import/compilation/editor interaction/runtime and human visual acceptance NOT RUN; no commit/push. Implementation lanes frozen, no pending implementation blocker. Existing works preserved; no portraits.

- User explicitly says 补 after confirmed omissions audit. hero_editor: hero/minion, scale/Giant/flagpole compensation,8random shields,editor fixed scale and recipes. implement_assets: banner/helper and existing runtime Preview fixed scale. review_restore independent source and final review. Root coordinates. Full scope/evidence production/reports/badnorth-variants-20261016/TASK.md; preserve original resources and generated works via protected-before.json. No portraits, Unity launch/compile or Git publication. Prior creator completion is not full PC appearance coverage.


## Current Task: Complete animated character builder (2026-10-16)

- Follow-up screenshot: composition failed because Unity Instantiate appended (Clone) to root while catalog checks empty root path. Leader small one-file fix restores go.name=asset.name (strict children retained) and adds mismatch diagnostics. Actual89 paths/names match; builder offline checks PASS. Independent reviewer review_restore. Evidence hierarchy-fix-validation.md / hierarchy-fix-review.md. No Unity execution or Git publication.

- Implementation delivered: Tools > Bad North > 角色组装器, no portrait generation. 13 native roles, 5 compatible helmets/3 armor tiers,15 equipment choices including12 actual PC LevelMesh/LevelSprite items. MyHero_Repaired registered in Preview; original MyHero+27 modified meta protected (41file hashes). Independent static review accepted; 15pixel references and19clip65path repaired prefab checks PASS; leader read-only checker PASS and4body/shield frames viewed. Unity compile/import/window/save/runtime remain NOT RUN by constraint. No Git commit/push. Final evidence: production/reports/badnorth-character-builder-20261016/VALIDATION_REPORT.md. Project asset standard promoted.

- User rejects portrait-focused creator; explicitly no portraits. Wants actual PC helmets/weapons/shields and levels assembled on full animated characters, saved and browsable. MyHero is reported unusable; diagnose and preserve original, fix generator. hero_editor implementation, review_restore independent review, root coordination. Production/Modify Existing System. Report production/reports/badnorth-character-builder-20261016/TASK.md; user Client changes snapshotted. No Unity launch/compilation or new commit/push. Prior PC integration is the starting point, not evidence this builder works.


## Current Task: PC Bad North extraction and replacement (2026-10-15)

- Final handoff: implementation delivered and independent static review PASS, including final BadNorthPcVisualMotion validator whitelist. Existing Preview has19 entries and generated heroes auto-register; 227 PC actions, creator and default Portrait/Animated example delivered. Completion evidence: production/reports/badnorth-pc-20261015/COMPLETION_AUDIT.md. Runtime/import/compilation and human visual gates remain NOT RUN per user constraint. No commit/push. All lanes finished; no active asset writer.

- Visual completeness findings: reviewer227clip numeric/path/source checks PASS but37customfloat dispositions pending. Original Archery.aimInterpolator is visual; hero_editor owns lightweight source-based runtime adapter/bow helper consumption, implement_assets restores serialized channels/components+wrappers and ship shader Offset/Highlight effects. These bounded shared-runtime/shader changes are authorized by PC visual completeness, with independent review required. Hero default Portrait/Animated now exist and browser has19entries; final validation pending.

- Latest user clarification: put all newly usable characters into existing Bad North Preview browser, inspect appearance and animations. Core migration owns roster/action/scene updates; hero_editor must register generated examples and newly saved heroes into the same persistent browser, not only its own editor preview.

- User additionally requests assembled composable heroes or an editor creation tool, including animations. New implementation lane hero_editor owns real source composition mapping, creation/preview/save workflow and animated output, coordinated with implement_assets core asset migration. Independent review_restore remains final reviewer after implementation. Static MonoHero resource import alone is insufficient. Dedicated staging D:/BadNorth_PC_Extract/raw-export (7780SHA-matched exported files); old duplicate report raw deleted. pc_extract now reconstructs all1043original sprites to D staging; core migration underway.

- Active user goal: extract all character resources/animations from D:/SteamLibrary/steamapps/common/BadNorth; make usable per-character project resources/prefabs/actions and replace APK matches with PC content. Source read-only; preserve authored Priest and unrelated work. pc_extract owns raw export/inventory; implement_assets owns adaptation after closing Priest motion; review_restore owns independent coverage/reference review; leader coordinates baseline/mapping/completion. Report production/reports/badnorth-pc-20261015/TASK.md. No Unity launch/compile or commit/push. Initial PC data/tool availability verified; goal remains active.

## Current Task: Priest original-character motion feel (2026-10-15)

- Offline implementation and independent review complete before PC migration:21nodes/8sprites, BodyFeel stepped tracks in7clips/65bindings,6wrappers synchronized; leader verifier PASS and four-phase sheet inspected. Independent921serialized probes, grip error<6.32e-10,Cast→Heal world delta0,death identity,111materials preserved. Source .65s reset confirmed. Source is sprite-frame cadence, not animated shader. Unity runtime/visual acceptance remains unverified. No commit/push.

- User asks for subtle persistent wobble like original characters, suspects material. Investigate actual project pipeline: active character shader has no time-based wobble; original Idle uses approximately6Hz body frames over.6667seconds, Archer also bounces. Implementer `/root/implement_assets`, independent reviewer `/root/review_restore`; leader coordinates source attribution/visual comparison. Preserve current20node/2staticSocket shoulder repair and111existing material edits; no old-baseline reset. Scope is restrained editable motion approximation for authored Priest, with grip/seams/timing/death/loop continuity checked. No Unity launch/compile or commit/push. Report: production/reports/badnorth-priest-20261015/native-idle-feel/.

## Current Task: Priest shoulder connection repair (2026-10-15)

- Repair implemented and independently reviewed PASS:20nodes/8sprites with two unanimated ShoulderSocket fitting nodes; all seven clips retain62bindings and animate zero-offset child shoulders. Six Priest wrappers synchronized. Leader inspected Idle/Run/Cast/Heal before/after and reran7×121serialized checks PASS; broad cream sleeve-root connection minL.02549/R.02541 versus old0 under the new scoped test. Independent reviewer confirmed wrist/staff and socket controls,111pre-existing material edits preserved, no new changes to other characters/original animations/config/shared runtime. Unity compile/runtime visual gate remains unexecuted; no commit/push performed.

- User screenshot still shows poor shoulder/sleeve connection; fix rig nodes and corresponding seven animations before user manual tuning. Keep selected red-haired eight-piece art. Implementer `/root/implement_assets`, independent reviewer `/root/review_restore`; leader owns visual comparison and scope. Evidence: production/reports/badnorth-priest-20261015/shoulder-connection/. Previous nonzero opaque overlap PASS is insufficient and superseded for shoulder acceptance. Save baseline, synchronize source/six wrappers/generator and ensure editable fitting positions are not overwritten by animation. No Unity launch/compile or Git publication in this repair. Unrelated pre-existing Spine material and Client/.vscode changes must be preserved.

## Current Task: Initial GitHub publication (2026-10-14)

- User authorizes publishing D:/Nb to https://github.com/zhangtianfengRed/Nb.git with caches ignored. Remote is empty; root Git initialized on main, existing SVN and nested protocol metadata preserved locally. Root owns Git/LFS/staging/push, gitignore_setup owns root ignore rules, review_git_publish owns independent cache/secret/inclusion review. PSD sources use Git LFS. No gameplay/build change or Unity launch. Evidence: production/reports/github-initial-publish-20261014/.

## Current Task: Authored Bad North-style Priest (2026-10-14)

- Restore final review PASS by `/root/review_restore`:16source/clip/controller/material/authoring hashes match pre-native baseline and restoration evidence; independent7×61 verifier PASS; sixwrappers/150otherprefabs/23JSON/Preview preserved; no-aimer return and non-writing default generator confirmed. Current deliverable is red-haired eight-part rigVersion2 with seven editable reference-based basic actions, ready for user adjustment. Final report restore-part-rig/VALIDATION_REPORT.md and REVIEW.md. No Unity compilation/runtime/visual acceptance claimed.

- Latest user decision: restore the pictured red-haired gold-headband cream/slate-blue cutout Priest; user will manually adjust animations. `/root/implement_assets` owns restoring last pre-native split-part source/7clips/materials/6wrappers and safe authoring entry; `/root/review_integration` independently checks restoration baseline and compatibility. Leader coordinates. Archive native frozen version; no further generated art or motion iteration, no Unity launch/compile. Evidence: restore-part-rig/. This supersedes native style acceptance direction below, while preserving gameplay/config/loading GUIDs and Preview entry.
- User clarification: agent should first provide reference-based basic animations, then user will fine-tune. Restore the existing last split-rig seven reference-based actions and verify essential joints/grip/timing/loops as an editable starting point; no new art and no claim of final animation naturalness acceptance. Implementation/review lanes informed.
- Restore implementation frozen and leader verifier PASS: correct rigVersion2,18nodes/8sprites,7×61serialized samples,522resources/147cliprefs/412paths/15materials. Default generator is non-writing; explicit overwrite flag required, editable clip paths documented. Native90files archived. Original review lane hit repeated capacity errors; final independent review transferred to `/root/review_restore` (no implementation ownership), not self-review. Unity gates remain unexecuted.

- Native final independent review PASS: REVIEW.md records65 frozen hashes matching,23 head frames/32 poses/82 step probes,13.56%–20.70% actual brim inset and zero eye occlusion; final Idle/Run/Cast/Hit/Death inspected. No unresolved concrete static asset/integration finding. Unity compilation/rendering/real battle and user visual acceptance remain NOT RUN. Implementation is ready for user preview; no Unity launch or compilation performed.

- Latest native assets frozen: original single-body encoded frames/Archer SDF, RGB-only cream/slate-blue ColorTex, native-axis staff, one white/gold cross mitre replacing unreadable old cap. Hat follows exact body-frame steps and actual opaque head contour; final brim embeds14% head height. Source+six wrappers+seven action QA share native-freeze-evidence.json. Main inspected final Idle/Run/Cast/Death sheets and reran verifier PASS:8540 samples,258original references/150otherprefabs/23JSON/156GUID/preview preserved. Resource closure526/147clips/313paths/15mats. Independent final review pending; Unity compile/import/runtime/visual acceptance unexecuted per user constraint. Historical RGBA rig records below are superseded by native-puzzle-rebuild/.

- Native puzzle rebuild (latest user direction): user again rejects shoulder/sleeve assembly and explicitly authorizes new simplified puzzle artwork matching actual existing Bad North assembly. Stop tuning18-node RGBA rig. `/root/implement_assets` analyzes native encoded body frames/PartTex/SDF/material/weapon and owns native rebuild integration; `/root/review_integration` independently verifies source pipeline and contract; leader owns imagegen of new simplified exact-layout art after source-layout evidence. Prefer native single whole-body encoded sprite+original frame animations, few independent weapon visuals; no separate shoulder caps/layered sleeves. Prior rework PASS is not visual acceptance. New report native-puzzle-rebuild/; preserve gameplay/config/GUID/other150/preview, no Unity launch/compile.
- Runtime ownership exception: implementation lanes hit repeated model capacity errors. Leader takes only the one-file Priest-specific ApplyAim up-vector branch in BadNorthBattleAnimator.cs; asset lane retains all assets/scripts/prefab ownership, independent review remains review_integration. Saves before source in native-puzzle-rebuild/runtime-aim-before.cs.txt; validates 8direction/nearvertical/mirrors from actual staff quat. Other families preserve original expression and gameplay.

- Visual rejection follow-up: user screenshot shows poorly connected joints and reports unnatural motions; requests reference to existing Bad North animation. Prior static PASS did not establish visual quality and is superseded for rig/motion acceptance. `/root/implement_assets` owns hierarchy/metadata/7clip rework and six-wrapper synchronization; `/root/review_integration` independently checks reference motions, all-sample grip/joint continuity and compatibility; leader coordinates visual QA. Preserve all original gameplay/GUIDs and Priest-first preview. New evidence under `rig-motion-rework/`; no Unity launch or compilation.
- Rework frozen and independently reviewed: connected18-node/8Sprite rig; each final clip62 native bindings; unit-scale Shoulder→HandGrip→Staff chain, calibrated pivots/shoulder overlap and visible palms, reduced/exterior staff, native-reference .6666667 two-beat gait/stance soles and readable cast recovery. Main inspected second-version multi-frame pose sheets and final Cast correction; first rework draft with hidden arms/oversized staff was rejected and corrected. Main final verifier PASS (7×61 serialized Hermite/quaternion samples, cast-heal continuity,6wrapper preserved/other150prefab+23Ref unchanged/PNG+material+GUID+preview stable). Independent1159 samples confirm opaque shoulder/neck contact, palm/staff contact, face clearance and loop continuity; right raised-shoulder P2 fixed and rereviewed, no outstanding concrete asset findings. Final integration522resources/147cliprefs/412paths/15mats/90mapped66retained156GUID PASS; historical13material baseline PASS. Reports finalized under rig-motion-rework/. User Unity visual acceptance remains pending; no Unity launch/compile performed.

- Preview follow-up implemented: Priest first in BadNorthPreview serialized viewer list, preserving original17 and other scene bytes (one new reference line); root1001/GUID verified,18unique refs and7action states. `/root/implement_assets` implementation; `/root/review_integration` independent scene/action-entry review. No runtime/code/gameplay change, Unity launch or compile. Report preview-scene-addendum.md under existing Priest task; scene Play Mode remains user visual gate.

- User approved generated Priest concept and requests real actions/materials/resources under BadNorthReusable conventions; integrate existing Priest 1005, preserve all skills/stats. No agent client compilation.
- Leader/image generation: `/root`; assets/animations/prefabs/editor preparation: `/root/implement_assets`; runtime/actual-heal visual/UI map: `/root/implement_battle`; independent review: `/root/review_integration`.
- Source folder: `Client/Assets/BadNorthReusable/Characters/Priest/`; report: `production/reports/badnorth-priest-20261014/`.
- Contract: ordinary RGBA cutout parts, real Transform animation clips, Cast0.8/release0.5, Heal0.3 only after real existing heal. Migration14→15mapped types /84→90mapped prefabs /72→66retained; original26roles/156GUIDs/23JSONconfigs remain.
- Implementation frozen: eight sliced parts, seven native clips, controller/rig, two RGBA transparent materials and six existing Priest load addresses; UI maps1005 and original Heal business notifies visual only. Three read-only resource verifiers PASS (90/66/156GUID,522reachable/147cliprefs/349bindingpaths,15materials,8slice/7clip continuity and6wrapper baseline); all23Ref hashes unchanged. Independent review PASS, no outstanding P0–P3; unreachable Priest_Hit dispatch corrected. User Unity compilation/Console and actual battle/UI visual gate still pending. Offline pose preview is a mathematical rig render, not a Unity screenshot.
- Delivery records: role README and task VALIDATION_REPORT.md, offline pose QA, six original Priest+meta backups, retrospective/promotion review. Complete old manifest snapshot was not separately retained; migration verified old84 contents and did not write them, explicitly recorded as evidence boundary.

## Current Task: Bad North roster visuals (2026-10-13)

### Display regression follow-up (2026-10-14)

- Console follow-up: screenshot 11:54:53 reports StopArrange using destroyed scene/UI; real log traces `TimeManager.Tick -> FightViewTop.OnChangeTime -> FightMgr.OnStopArrange -> FightPanel`. Active narrow lifecycle repair under `arrange-lifecycle/`, implementation `/root/implement_battle`, independent review `/root/review_integration`. Do not conflate these lifecycle errors with shader visibility or modify stats/skills. No agent client compile.
- Lifecycle implementation frozen: four scripts now cancel timer ownership, detach panel/view events, recreate cached dead presentation and detach two old board callbacks on destruction. Source validator PASS (9 panel event pairs + 2 board event pairs); independent final review tracked in `arrange-lifecycle/REVIEW.md`. Exact error chain linked to surviving countdown with both reload options disabled; unrelated Bullet/Skill center ownership is explicitly out of scope. Runtime/compile remain user gates.

- New user evidence after texture fix: UI characters now visible, battle still empty (prepare-board screenshot). Active follow-up: `battle-visibility/` under task report. Native materials retain authored opaque queues 2040/2050/2061 while active board material is transparent queue 3000, so native units draw before the board despite existing unit SortingGroup order. Owners: `/root/implement_battle` body transparent/ZWriteOff shader; `/root/implement_assets` referenced-material queues/verifier; `/root/review_integration` independent review. Actual battle visibility remains unverified, no client compilation.
- Ownership update: asset lane repeatedly hit model capacity before completing; `/root/implement_battle` takes over its remaining 13-material queue and generated renderer-rank/verifier changes. Independent review remains `/root/review_integration`; leader coordinates and documents only.
- Final ownership/evidence correction: despite capacity errors, asset lane had already persisted the 13 minimal queue changes, baseline manifest and native renderer ranks; battle lane verified that work without duplicating baselines or further editing. Both read-only verifiers and independent review PASS. Body/equipment now queue 3000, no depth writes, local ranks 0/10/21; 23 configuration files unchanged. Awaiting user battle visibility confirmation, no agent client compile.

- User evidence: replaced characters blank in both battle and UI; asks to consider legacy Spine-only assumptions.
- Owners: `/root/implement_battle` fixes shared SpriteRenderer tint binding; `/root/implement_ui` audits presentation routes; `/root/review_integration` independent diagnosis/review; `/root` integrates evidence.
- Concrete defect: material-index MPB supersedes SpriteRenderer renderer-level texture binding; all 13 body materials have null `_MainTex` and depend on dynamic sprite texture. Fallback white yields invalid lookup and can be clipped (pixel-proven for English offsets; other offsets can decode incorrectly).
- Fix: SpriteRenderer uses renderer-level Get/SetPropertyBlock, clears the previous slot-0 override; Mesh/Spine material-index handling remains. Static rereview passed; UI audit confirms replacements bypass Spine-only paths, visible recovery not yet verified. No client compile or Unity launch by agent. Real Editor.log exists at literal user Local path; sandbox LOCALAPPDATA absence was not evidence of its absence.
- Evidence: `production/reports/badnorth-roster-replacement-20261013/display-regression/`. Previous completion handoff is superseded by actual user regression feedback.

- Leader: `/root`; stage: Production / Modify Existing System.
- User scope: preserve 26 unit types, skills and stats; replace matching visuals with BadNorthReusable, keep missing equivalents; adapt movement/attack and unified combat colors.
- Implementation owners: `/root/implement_battle` (runtime/animation/tint), `/root/implement_assets` (mapping/prefabs), `/root/implement_ui` (UI presentation). Independent reviewer: `/root/review_integration` (no implementation ownership).
- Progress: 84 mapped prefabs written (24 with visual-only held arrows), 72 retained prefabs byte-identical, all 23 JSON configs and 156 prefab GUIDs unchanged; native battle animation/tint, shot origin and UI integration implemented. Final static resource closure PASS (480 reachable resources / 140 controller clips / 286 bindings); independent review PASS with no outstanding P0–P3. Retrospective/promotion review done; no standard change needed. Awaiting user editor compilation and actual battle/UI visual acceptance; not claimed runtime-complete.
- Evidence: `production/reports/badnorth-roster-replacement-20261013/`.
- Explicit user constraint: do not launch Unity or compile the client; editor compilation and runtime/visual acceptance are performed by the user. Static validation and independent review only in this task.
- Goal disposition: blocked pending user editor validation. The implementation/handoff turn and two consecutive goal continuations all ended at the same remaining gate; latest read-only check confirms zero Unity processes and no local Editor.log. No further authorized validation can prove runtime completion until the user opens the editor or provides results. Do not repeat unchanged static checks or launch compilation automatically.

## Current Task: 2026-09-20 MCP Findings Repair

- Scope: U01/U02/U05/U07运行时；U03/U04/U06内容资源；S01/S02按说明校正；S03明确不改。其他高影响性能/稳定性问题先独立定位再限定修复。
- Leader / Unity owner: /root；仅主代理操作Unity/MCP/UI。
- Implementation: /root/repair_runtime、/root/repair_content；文件所有权分离，保存编辑前基线，保留用户原有修改。
- Additional performance implementation: /root/repair_damage_allocations，仅OnBeforeDealDamage诊断字符串惰性化及隔离测试，不改变随机或伤害语义，S03/S04不动。
- Independent specialist/reviewer: /root/inspection_performance_audit，不实施游戏改动。
- Workflow: Production / Release Hardening，Modify Existing System + Performance Optimization。
- Evidence: production/reports/mcp-repair-20260920/TASK.md、WORKFLOW.md，旧六小时报告保留不覆盖。
- Validation: Unity编译、针对性及相关既有EditMode、运行时Console与生命周期检查、资源/配置引用闭环、独立复审；手机体验仍人工门禁，不GM/清档/发奖/发布。
- 2026-09-20 12:11 closeout：实现已冻结并独立审查PASS；68项实际测试66通过/0失败/2分配计量Ignore；自然启动、侧边栏、三选一隐藏恢复、多轮战斗、失败结算、英雄切页完成，最终Console0错误。正常结算元宝506→512（非GM），游戏留主界面。
- Remaining：U02扫描530根/1740依赖无候选且重启未复现，但根因未解决；S03不改、S04未实施；GC量化、真机音频及弱网超时门禁保留。报告production/reports/mcp-repair-20260920/VALIDATION_REPORT.md，复盘production/retros/mcp-repair-20260920.md；不重启旧6小时automation。

## Current Task: Character Unlock Congratulations Screen

### Follow-up: Opaque Celebration Backdrop

- Summary: 解锁展示期间将全屏背景遮罩改为完全不透明，隐藏底层主界面角色/兵种透出的黑白残影；展示结束后随弹窗关闭恢复主界面。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 仅 `MainUnlockSoliderUI` 根遮罩不透明度及对应静态检查、报告；不改弹窗关闭逻辑、点击、角色、Spine、解锁或结算流程。
- Risks: 背景地图不再可见，需确保确认点击层及庆祝内容仍在遮罩上方。
- Validation: 根全屏遮罩 alpha=1、精确根层级 `Bg < Box < ConfirmBtn` 静态检查、Runtime/Editor Roslyn 编译均 PASS（exit 0）；独立复审最终 PASS，无 P0-P3。底层主界面不再透出，关闭时由既有 View 隐藏逻辑恢复；最终视觉为人工门禁。报告：`production/reports/unlock-celebration-presentation-validation-report.md`。

### Follow-up: Banner Title Optical Centering

- Summary: 确认截图中的黑白内容为解锁遮罩下透出的主界面场景角色，不属于解锁弹窗节点；仅将“恭喜解锁”标题下移至蓝紫飘带的视觉中心。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 仅飘带内部标题 RectTransform 的垂直位置、对应静态断言及报告；不改背景遮罩透明度、点击、角色、Spine 或解锁流程。
- Risks: 标题居中时不得遮飘带上下装饰，不能影响横幅安全区。
- Validation: 标题 Stretch 锚点及相对飘带 `y=-10` 静态校验、Runtime/Editor Roslyn 编译均 PASS（exit 0）；独立复审最终 PASS，无 P0-P3。截图黑白内容确认是 0.94 alpha 遮罩下的主界面场景透出，非弹窗节点；最终视觉中心为人工门禁。报告：`production/reports/unlock-celebration-presentation-validation-report.md`。

### Follow-up: Celebration Vertical Safe Zones

- Summary: 横幅飘带只展示标题，不得与角色、武器、金色爆光或角色名重叠；将角色与爆光作为同组移至画面中轴，使三层形成清晰的纵向安全区。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 仅解锁弹窗 Prefab 的横幅、角色容器、爆光与名称的布局/层级及对应视觉静态检查；不改点击确认、Spine、解锁判定、教程和结算队列。
- Risks: 角色预制体高度差、横幅安全区、不同分辨率下的中心对齐与文字可读性。
- Validation: 以关羽为最高边界代表的 Spine setup bounds 验算、Prefab 坐标/层级静态校验、Runtime/Editor Roslyn 编译均 PASS（exit 0）；独立复审最终 PASS，无 P0-P3。横幅与关羽顶端净距 161.73px，爆光到文案净距 39.37px；最终目标分辨率下 idle 动态姿态视觉为人工门禁。报告：`production/reports/unlock-celebration-presentation-validation-report.md`。

### Follow-up: Tap-to-Continue and Spine Idle Presentation

- Summary: 移除底部确认卡片与按钮；解锁展示期间点击屏幕任意位置即确认并进入下一角色/结算；横幅上移避免被角色遮挡；角色以现有 Spine 待机动画展示。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 仅 `MainUnlockSoliderUI`、解锁弹窗 View 的输入/动效绑定、对应静态测试与验证报告；不改碎片、段位、教程或结算队列规则。
- Risks: 全屏点击不得穿透到主界面，入场期间不得跳过，Spine 默认动画名兼容性，横幅与角色/爆光层级及目标分辨率适配。
- Validation: 静态 Prefab/输入/Spine 调用断言、Runtime/Editor Roslyn 编译均 PASS（exit 0）；独立复审最终 PASS，无 P0-P3。Unity EditMode Test Runner 与目标设备视觉、边缘点击、入场期连点及多角色结算烟测为最终人工门禁。报告：`production/reports/unlock-celebration-presentation-validation-report.md`。

- Summary: 当段位直发或其他合法来源使角色碎片达到解锁数量并自动解锁时，沿用现有 `MainUnlockSoliderUI` 弹窗链路，改造成灰暗背景、顶部恭喜横幅、中央角色与金色爆光的庆祝画面。
- Stage / workflow: Production / Modify Existing System；现有解锁弹窗的视觉与动效增强。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 用户提供的金色爆光/蓝紫横幅素材导入、解锁 Prefab 布局、角色展示与入场动效、必要脚本绑定和验证报告；保持解锁判定、碎片扣除、多角色顺序、结算弹窗队列和教程不变。
- Risks: WebP/Sprite 透明导入、角色异步加载时序、遮罩与排序层、连续多角色切换、结算弹窗不重叠、不同分辨率适配。
- Validation: 两张素材 RGBA/逐像素转换、Sprite 导入、Prefab GUID/层级闭环、空列表/异步加载/快速点击/多角色队列静态回归均 PASS；Runtime/Editor Roslyn 编译 exit 0；独立复审最终 PASS，无 P0-P3。Unity EditMode Test Runner 与目标分辨率下的最终视觉、动画和交互烟测保留为人工门禁。报告：`production/reports/unlock-celebration-presentation-validation-report.md`。

## Current Task: Default Roster And Unlock Ordering

- Summary: 保持原新手教程和兵种体验不变；账号默认拥有 8 个兵种，秦步兵(1018)、草原射手(1022)、连弩飞军(1023)改为对局可掉落、集齐 5 碎片即可解锁；其余未解锁卡按段位解锁先后排序。
- Stage / workflow: Production / Modify Existing System；现有兵种存档、随机碎片池、英雄页列表和段位配置的增量改造。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 配置驱动的默认8、旧存档兼容、三兵种的特殊碎片池资格与5碎片解锁、英雄页卡牌排序及针对性测试/报告；不改 GuideMgr、GuideSoliderCenter、Feed/GM/Development 流程、战斗数值、段位门槛或其他角色碎片数量。
- Risks: 旧号不得误锁、三兵种未解锁时进入对局掉落池、其他未解锁角色不得提前掉落、段位排序稳定性、现有固定卡组/滚动布局兼容。
- Validation: 教程耦合扫描0命中；配置默认集合精确8；池隔离、旧档和排序静态检查与 Runtime、Editor Roslyn 编译 PASS；独立复审 PASS、无 P0-P3。Unity 当前 Play Mode，最终7项原生 Test Runner及原教程体验、4/5片、商城/礼包排除和页面顺序人工门禁待退出 Play Mode 后执行。

## Current Task

### Follow-up: Daily Owned-Hero Fragment Ad Offer

- Summary: 每日特惠新增一张复用既有商品卡的广告领取项；当天从已拥有英雄中随机并直接展示对应英雄碎片，重进稳定、次日刷新可重复同一英雄，每日限领 1 次、每次 5 个碎片。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_daily_hero_ad`。
- Scope: 商店配置、既有商店持久化/广告领取链路、可见/点击/成功/失败商业化埋点及任务/验证报告；不新增专用卡 Prefab、不改战斗、英雄解锁、局内掉落或其它商品。
- Risks: 仅限真实已拥有英雄、旧存档补齐新商品、广告失败不能消耗次数、当天展示不可因重进变化；最终卡面和广告回调为 Unity 人工门禁。
- Minimum validation: 配置/存档/限次/奖励数/埋点静态断言，项目编译与 Unity 控制台（可用时），以及商店跨重进/跨天人工验证。

### Follow-up: Daily Random Owned-Hero Fragment Ad Offer

- Summary: 每日特惠新增第二张通用广告卡；每次将 5 个碎片独立随机发放给真实已拥有英雄，单次可混合不同英雄也可重复，每日限领 3 次。
- Stage / workflow: Production / Modify Existing System。
- Implementation owner: `/root/implement_random_hero_ad`。
- Independent reviewer: `/root/review_random_hero_ad`。
- Scope: Shop ID 11、随机已拥有英雄碎片包、既有商店持久化/广告领奖/奖励弹窗和 show/click/success/failure 商业化埋点；保持 ID 10 当天固定英雄碎片卡、战斗和解锁逻辑不变。
- Risks: 空池不得显示或消耗广告次数；实际奖励总数必须为 5；随机结果可聚合为多行或同英雄重复；卡面、广告回调、跨天重置和埋点为 Unity/设备人工门禁。
- Validation: JSON 与源码契约、空池/限次/池隔离与完成卡曝光静态检查、Runtime Roslyn 编译 PASS；独立复审最终 PASS、无 P0-P3。Unity/设备卡面、广告回调、跨天重置与线上埋点仍为人工门禁。报告：`production/reports/daily-random-owned-hero-fragment-ad-offer-validation-report.md`。

- Summary: 英雄页八卡候选卡组新增长按替换交互：长按一秒显示卡牌边框呼吸流光并进入替换状态；短按保持打开详情面板；替换状态再次点同一卡退出。
- Stage: Production / Validate（既有 UI 行为增量改造）。
- Implementation owner: `/root/implement_selected_deck_long_press`。
- Independent review owner: `/root/review_selected_deck_long_press`。
- Scope: `MainSoliderView`、`MainSoliderItem`、候选卡输入代理及必要的本地视觉反馈；不改八卡布局、卡组框、候选池和战斗随机逻辑。
- Risks: 长按与短按不能双触发；升级按钮不得进入替换状态；选中状态刷新/隐藏后必须清理；流光反馈需经 Unity 人工视觉门禁。
- Validation: 静态行为断言 7/7 通过，独立复审 PASS；Unity 编译与视觉体验仍待当前用户 Unity 会话人工门禁。报告：`production/reports/selected-deck-long-press-validation-report.md`。

## Current Follow-up: Card-Shaped Flowing Border

- Summary: 将候选卡替换状态的矩形呼吸边框替换为根据 `img_yx_lb.png` 实际透明轮廓渲染的蓝色流光，不遮盖卡面或输入。
- Implementation owner: `/root/implement_card_shaped_flow_glow`。
- Independent review owner: `/root/review_card_shaped_flow_glow`。
- Scope: 仅替换 `SelectedDeckReplacementGlow` 的视觉渲染及必要的 UI shader/material；不改长按输入、卡组布局、候选池和战斗逻辑。
- Risks: UI Mask/Shader 兼容、材质在目标构建内保留、流光轮廓及层级视觉；均需 Unity 人工门禁。
- Validation: 独立复审 PASS；首轮直边 Clamp 采样 P1 已修复并复审解除。报告：`production/reports/selected-deck-card-contour-glow-validation-report.md`。Unity 视觉观感待人工门禁。

## Current Follow-up: Card Contour Glow Visual Tuning

- Summary: 修正候选卡轮廓流光的实际卡框对齐，并增强动态扫光、蓝色饱和度与线宽。
- Implementation owner: `/root/implement_card_glow_alignment_tuning`。
- Independent review owner: `/root/review_card_glow_alignment_tuning`。
- Scope: 仅 `SelectedDeckReplacementGlow`、其 Shader/Material；不改长按输入、卡组布局、候选池或其他卡牌节点。
- Acceptance: 轮廓同步 `Bg/Bg (1)` 的真实 RectTransform；流光动态在一秒内清楚可见；颜色更深蓝、线条更粗；无输入/遮罩回归。
- Validation: 独立复审 PASS。当前实现也会自动绑定英雄可见的 `Bg/Bg (2)`，对象池复用时同步更新；Unity 人工视觉门禁待确认。

## Current Follow-up: Replacement Spine Immediate Refresh

- Summary: 修复替换成功后当前英雄页卡面 Spine 为空、必须切页才重新显示的问题。
- Implementation owner: `/root/implement_replacement_spine_refresh`。
- Independent review owner: `/root/review_replacement_spine_refresh`。
- Scope: 替换后卡面 Spine 的异步重载与 Canvas 刷新；不改候选池数据、布局、输入或流光表现。
- Acceptance: 成功替换后当前页面的上方八张与下方可见卡立即显示正确 Spine，无需切到主界面；异步旧回调不能覆盖当前数据。
- Validation: 独立复审 PASS；隐藏对象池旧回调 P1 已修复并复审解除。报告：`production/reports/replacement-spine-immediate-refresh-validation-report.md`。待当前 Unity 会话执行一次人工替换验证。

## Current Follow-up: Selected Deck Help Button

- Summary: 将用户提供的问号图标放在紫金卡组框右上角，点击提示“长按替换上阵卡牌”。
- Implementation owner: `/root/implement_selected_deck_help_button`。
- Independent review owner: `/root/review_selected_deck_help_button`。
- Scope: 问号位图导入、卡组框内的说明按钮与点击提示；不改卡组/卡牌布局、替换、Spine 或流光。
- Acceptance: 图标贴合紫金框右上角，随该框滚动、不遮卡牌，点击仅显示指定提示。
- Validation: 独立复审 PASS；资源、滚动层级、布局隔离与提示绑定静态通过。报告：`production/reports/selected-deck-help-button-validation-report.md`。Unity 视觉/点击人工门禁待确认。

- Summary: 英雄界面六格候选池：可用已解锁英雄替换上方前两排，三选一及地块随机英雄效果只从这六张中产生；顶部六张固定，仅下方未选卡可滚动。
- Requested outcome: 实现并持久化六张候选卡，兼容旧存档，统一所有相关战斗随机入口，并完成固定卡组/下方独立滚动布局。

## Phase

- Current phase: Validate.
- Current lane owner: 实现通道 `/root/implement_scrolling_deck_frame` 已完成；独立审查通道 `/root/review_fixed_deck_scroll` 已完成静态审查；主代理 `/root` 负责人工 Unity 门禁与交接。
- Stage status: 已从 r448 更新到 r454；根因、生产最小修复、静态 ownership test、3 次独立 FastMode PlayMode fixture 与 3 次独立 fresh Player Content + Packed PlayMode fixture 均已通过。BuildTool 被确认不适合直接作为零污染验证入口：`uploadToPlatform=false` 不会自动禁用 CDN，且 Remote/Builtin profile override 会持久化；最终改用官方 Packed Player Content + Use Existing Build，隔离 content-state 并完整恢复 editor/PlayerPrefs 状态。

## Active Scope

- Target area:
  - 兵种详情 UI 的 Prefab、Sprite、Texture、材质和动态加载/缓存链路
  - 战斗进入、任意结束路径及退出时的资源清理入口
  - Addressables/AssetBundle handle、依赖 bundle、缓存和引用计数
  - r449-r454 的相关 Addressables 分组与兵种加载改动
  - `production/reports/battle-exit-soldier-info-white-*.md`
- Out of scope:
  - 兵种数值、文案与详情界面视觉重做
  - 无证据支持的全局资源系统重构
  - 与本缺陷无关的包体、帧率或商业化修改

## Key Evidence

- 用户复现：首次进入详情正常；进入战斗，以任意方式结束并退出；再次打开详情出现白色图片。
- 截图中角色与文字仍显示，但背景、面板、按钮和部分图标呈纯白，优先指向 Sprite/Texture 依赖被释放而 UI 引用/实例仍被复用。
- SVN 更新前工作副本无本地修改，r448 落后远端；现已更新并核验到 r454。
- r313 将 `MainSoliderInfoUI` 纳入主界面专属释放列表；r432 将其改为主界面/战斗共享的静态 `SoliderInfoOverlay`，但未同步修正旧释放边界。
- `MainSoliderInfoUI` 及截图中变白的面板/按钮 Sprite 是 `MainSolider` PackTogether bundle 的直接依赖；旧逻辑释放 bundle 后仍保留 Overlay 实例与加载任务。
- 修复从 `MainUIResourceReleaser` 移除共享 Overlay key，并用 Editor ownership test 固化边界。
- Unity MCP 不可用；本地匹配版本 Unity 2022.3.52f1c1 的等价验证结果为项目脚本编译 0 error、目标 EditMode test 1/1 PASS，日志无相关项目错误。
- 独立 Unity 进程中的 PlayMode FastMode 集成 fixture 连续 3/3 PASS；每次精确校验 26 个详情 UI Sprite/Texture 在真实 `UnloadForFight()` 后仍存活，并确认 Addressables 编辑器状态已恢复。
- 独立 Unity 进程中的 Packed PlayMode 集成 fixture 连续 3/3 PASS；每轮重建当前 r454 settings/catalog/content-state，确认 MainSolider PackTogether，加载唯一 1,238,585-byte bundle，并通过相同 26 个 Sprite/Texture 生命周期断言。
- 独立复核发现公开 `ContentStateBuildPath` 属性无法完整恢复 raw 字段语义；fixture 已改为捕获/恢复/校验三个原始字段，当前最终源的 Packed 与 FastMode smoke 各 1/1 PASS。
- 当前最终 Packed fixture 又补充同一 PackTogether bundle 的三个 main-only sibling handle：`UnloadForFight()` 后三个 sibling cache 均释放，详情 handle/cache 与 26 个 Sprite/Texture 保持有效，`final4` 为 1/1 PASS。
- 测试后 `ProjectSettings.asset`、Addressable settings、原 content-state 与 MainSolider schema 哈希均回到基线；Unity 自动生成的 6 个无关 SDK `.meta` 已清理。
- 最终独立审查确认 `PASS`，无 P0-P3 自动化实现发现；测试状态恢复 P2 与 sibling refcount P3 均已修复/补强并复验。Packed editor 测试仍不能替代目标小游戏真机渲染回归。
- 本机 ADB 可见 Samsung SM-S9210，但未安装抖音或微信宿主；未擅自安装、上传或启动目标包，因此该连接不计作真机门禁。
- `Docs/Standards/project/asset-resource-standard.md` 已补充跨场景 owner、静态缓存/handle 同生命周期及 PackTogether 拆分规则。

## Risks And Blockers

- 过早释放与资源泄漏是相反风险，修复必须明确 owner 和成对 release。
- 编辑器和目标小游戏真机时序不同，自动验证不能替代最终真机视觉门禁。
- 目标渠道依据上一任务上下文暂按抖音小游戏；具体设备、构建号与渠道仍待运行证据确认，但不阻塞静态定位。
- Unity MCP 已探测但不可用；已改用项目匹配版本的本地 Unity 批处理验证并保留日志。
- `MainSolider` 为 PackTogether；保留共享详情 Prefab 会连带保留该 bundle，但战斗本就会立即预热同一 Prefab，因此本修复不增加战斗稳态持有，只消除错误释放/重载。
- 战斗内先打开详情时，动态 `roleObj` 可能由战斗预加载器持有；退出释放后静态 Overlay 仍可能复用旧实例，列为非阻塞残余风险与扩展真机用例。

## Validation Plan

- Gate 0: 精确定位变白 UI 对象及其 Sprite/Texture/Prefab 资源来源。
- Gate 1: 追踪所有战斗结束/退出路径到资源 unload/release/cache clear 调用，核对资源 owner。
- Gate 2: 实施最小修复并增加可行的针对性防回归验证。
- Gate 3: 优先使用 Unity MCP 验证编译错误为 0 并读取控制台；不可用时记录本地等价证据。
- Gate 4: 独立 `code-reviewer` 审查行为回归、引用计数和泄漏风险。
- Gate 5: 目标真机执行“首次详情 -> 战斗 -> 退出 -> 再次详情”人工视觉门禁。

## Next Action

- 在具备目标小游戏宿主与对应测试包的真机上执行用户原始复现路径；当前连接的 SM-S9210 未安装抖音/微信宿主，且未获授权安装或上传，因此只能保留人工门禁。

## Concurrent Task: TapTap Goose Git Migration

## Concurrent Task: Unlocked-Character Fragment Pool Unification

- Summary: 统一所有随机角色碎片来源，只允许产出已经解锁角色的碎片；段位首次奖励继续直发对应角色 5 个碎片完成解锁，既有已解锁角色不回锁。
- Detected stage: Production；依据为现有运行时战斗结算、商店、道具解包与段位存档链路均已上线，当前是跨模块行为修复。
- Phase: Closeout complete；实现、静态验证、Unity 编译、目标 EditMode 测试与独立复审均完成。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`；最终独立复审 PASS，无 P0-P3 findings。首审 P2 已由 Unity Test Runner 4/4 PASS 解除，P3 误导注释已修。
- Scope: `PlayerMgr` 统一池 API、`PropMgr` 角色碎片包、`ShopMgr` 随机碎片商品、`FightStatisticsMgr` 战斗结算及对应测试/任务报告。
- Compatibility: 段位 `unlockFragmentId + passRewardNum=5` 保持不变；老账号已解锁角色不回锁；空池不得越权降级到全角色池。
- Risks: 新号或异常空池奖励的兜底语义、旧存档补发顺序、全池入口遗漏、随机池把普通兵种误当角色碎片。
- Validation: 静态全入口扫描 PASS；Unity Runtime/Editor Tundra 编译 PASS；`UnlockedCharacterFragmentPoolTests` 4/4 PASS；独立最终复审 PASS。随机体验与线上老账号补发保留人工门禁。

### Follow-up: Three Milestone Unlock Portraits

- Summary: 将唐刀队、虎豹骑、秦王破阵三张 163×163 RGBA 独立形象接入青铜2、青铜1、白银2段位的 `UnlockBox`。
- Stage / workflow: Production / Modify Existing System；复用现有 `tb_level_ref.unlockIcon -> SpriteLoader -> Icon_UI Addressables` 链路。
- Implementation owner: `/root/implement_unlocked_fragment_pool`。
- Independent reviewer: `/root/review_unlocked_fragment_pool`。
- Scope: 三张 Profile Sprite 与 `.meta`、`Icon_UI.asset` 地址条目、三个段位 `unlockIcon`、任务/验证报告；不改 Prefab、加载代码、解锁数值或随机碎片逻辑。
- Risks: Sprite 导入透明设置、Addressables GUID/地址映射、215×215 UI 放大后的清晰度与视觉占位；最终视觉效果保留 Unity 人工门禁。
- Validation: 163×163 RGBA/alpha、meta Sprite 设置、Addressables 213/213 唯一地址与配置到资源闭环均 PASS；本任务无脚本/Prefab 改动，Unity 当前持续运行且落盘后无相关 C# 或 Tundra 阻塞；独立复审 PASS、无 P0-P3 findings。未执行 Addressables Player Content build，也未走 level 5/6/8 最终 `UnlockBox` 视觉路径，保留为人工门禁。

## Concurrent Task: Hero Fixed Deck Spine Repair

- Summary: 修正英雄页固定六卡实现：上方卡保持固定，只有下方未选卡滚动。
- Implementation owner: `/root/implement_fixed_deck_safe_spine`。
- Current implementation: `MainSoliderView` 保持固定区六张专属 `MainSoliderItem` 实例与下方专属实例池；刷新只换数据和可见性，禁止跨 `SelectedDeckContent` / `Content` 重挂已显示卡，以兼容异步 Spine、锁定和红点。已删除会裁掉下方卡的 `UnselectedViewport`；Prefab 恢复根 `Viewport -> Content`，ScrollRect 指向根 Viewport。`Content` 顶部 padding 为 953（固定框 915 + 原始 38 间距），并位于不透明固定底板之后；固定 `SelectedDeckContent` 的拖动由 `SelectedDeckDragBlocker` 吸收，只有下方区域驱动滚动。
- Validation status: 静态 YAML 引用、布局尺寸、唯一 fileID 与源码花括号检查完成；Unity MCP 不可用，运行时/视觉门禁待用户在已打开的 Unity 中执行；需要独立复审。


- Summary: 从鹅主题最后版本 `svn://47.97.112.142/numberBattle@448` 建立 `I:/Project/numberBattle-iaa-apk`，迁移为 Git/LFS 并推送到腾讯 Git 仓库。
- Status: 技术迁移与验证已完成；人工确认鹅主题视觉为非阻塞交接门禁。
- Final owner: 主代理完成 Git/LFS、远端推送、fresh clone、精确版本 Unity 验证及关闭流程；`/root/review_git_baseline` 完成独立审查。
- Baseline: `master` 与 `svn-r448-goose-baseline` 均指向 `f7703875d5c7a85b8cd18450d3c3368f5e39258b`。
- Scope and validation source: `production/reports/taptap-goose-git-migration-task.md`、`production/reports/taptap-goose-git-migration-workflow.md` 与 `production/reports/taptap-goose-git-migration-validation-report.md`。

## Concurrent Task: Douyin Platform Builder Registration Regression

- Summary: 修复 r464 删除 Douyin 构建器注册且缺陷延续至 CI 使用的 r466，导致 BuildTool 初始化报告 `No platform builder registered for Douyin.` 的回归。
- Stage / phase: Production / Validate。
- Implementation owner: `/root/implement_douyin_registry_fix` 已完成 SVN r466 最小行为修复、任务报告、静态断言、Unity 等价编译验证与污染清理。
- Independent reviewer: `/root/review_douyin_registry_fix` 首审提出的两项 P2（历史版本归因不精确、未登记并发任务状态）及复审发现的报告清单遗漏均已整改；最终独立复审 `PASS`，无 P0-P3 findings。
- Code scope: `Client/Assets/Editor/BuildTool/Adapters/PlatformBuilderRegistry.cs` 仅恢复 `Douyin` -> `DouyinPlatformBuilder` 注册；WeChat、WebGL 与未知平台错误路径保持不变。
- Report scope: `production/reports/douyin-platform-builder-registration-task.md` 与 `production/reports/douyin-platform-builder-registration-validation-report.md`。
- Validation: Douyin、WeChat、WebGL 静态映射断言各 1 次并通过；Unity MCP 不可用，本机 Unity 2022.3.52f1c1 batchmode Tundra 编译成功、返回码 0，未发现 C# 编译错误；未调用 BuildTool、CDN、平台上传或完整发布，Unity 生成的 6 个无关 SDK `.meta` 已清理。
- Closeout: Gate 0 PASS、Gate 1 NOT RUN（静态断言替代）、Gate 2 PASS、Gate 3 N/A；独立复审 PASS；retrospective 与标准沉淀复核已完成，结论为无需新增标准。
- Next action: 在受控 CI 中执行完整 Douyin 构建门禁；真实上传和上线决策仍由人工发布流程负责。

## Concurrent Task: Douyin Package Size Optimization

- Summary: 修复 Jenkins #29/#30 中 tmg 原始项目超过 30 MB 的包体门禁失败；#30 在源图排除后仍为 `30.0837 MB > 30 MB`。
- Stage / phase: Third-stage P8SDK derived parse/print / Jenkins validated。
- Leader: `/root`；implementation lane: `/root/implement_portrait_source_exclusion`；独立 review lane 由 leader 管理。
- Baseline: #22 r446 归档 25.58 MiB；#29 r467 归档 29.35 MiB，`data-package` 21.21 MiB、wasm 7.72 MiB。
- Historical evidence: #27 使用 r462 时归档 27.94 MiB 并成功；r464 的地图/贴图资源批次增加包体，同时误删 Douyin builder 注册，r467 恢复注册后才继续暴露 tmg 包体超限。
- Implementation scope: 将 16 张未引用的 `*_source.png` 与各自 `.meta` 以 SVN move 从 `Client/Assets/Resources/GUI` 移到 Unity Assets 外的 `Client/ArtSource/Portraits`；正式 portrait 不动。
- Evidence: 源图合计 25,674,526 bytes（24.49 MiB）；16 GUID 非 `.meta` 引用为 0，代码 `Resources.Load` / `*_source` 路径命中为 0；WebGL 主包预计减少约 0.8125 MiB。
- #30 evidence: tmg 从 #29 的 30.604 MB 降至 30.0837 MB，源图排除实测减少约 0.5203 MB，但仍超限 0.0837 MB。
- #31 evidence: SVN r469 全链路 `SUCCESS`；Unity exit code 0、BuildTool `Result=Succeeded`、Douyin `tmg upload OK`、Jenkins `Finished: SUCCESS`，归档 28.80 MiB，30 MB 门禁通过。
- Third-stage implementation: vendor JS 704,256 bytes 与 SHA256 保持不变；Terser 5.46.0 以 `compress=false`、`mangle=false` 生成 Assets 外 `Client/BuildInputs/P8SdkDerived` 中 312,697-byte 同 basename 派生物，无 `.meta`，减少 391,559 bytes。utility 仅在版本/basename/源与派生 hash 全部匹配时选择派生物，并让 PlayerBuild 准备失败时 fail-fast；cleanup finalizer 在任何 Prepare 写入/刷新前注册。
- Reproducibility: `production/scripts/p8sdk-derived` 包含生成/验证脚本及锁定 Terser 5.46.0 的 `package.json`/`package-lock.json`；确定入口为 `npm ci --prefix production/scripts/p8sdk-derived --ignore-scripts` 后执行 `npm run verify --prefix production/scripts/p8sdk-derived`，`node_modules` 不纳管。
- Validation: `npm run verify` 与 vendor/derived/生成及验证脚本 `node --check` 通过；隔离 VM/stub（非安全边界）验证 2.0.33 版本、P8SDK 52 / P8LogSDK 8 个 API key 集合等价，官方 `Assets/P8SDK` 递归扫描仅命中 1 个 vendor 源；Unity 2022.3.52f1c1 选择/复制、3 个拒绝用例及半写文件 finalizer 清理测试 PASS，进程 return code 0、无 C# 错误；6 个自动生成 SDK `.meta` 已清理，原有 5 个未纳管文件未改。
- Boundaries: vendor 源、Addressables 与 Player/Stark 配置未修改；代码与构建输入已提交 r469。
- Risk / follow-up: Jenkins 包体与上传门禁已通过；仍需渠道真机回归登录、支付、广告、统计、分享和宿主行为。tmg 成功路径未回显精确原始项目 MB 值。

## Concurrent Task: Battle Preload Failure Recovery

- Summary: 修复抖音小游戏中战斗 Addressables 预加载失败会静默重启、以及请求长期未完成时永久停留“加载战斗中…”的问题。
- Stage / workflow: Production / Modify Existing System → Validate。
- Implementation owner: `/root/implement_battle_preload_recovery`。
- Independent reviewer: `/root/review_battle_preload_recovery`。
- Scope: 仅战斗资源预加载、失败提示/返回与重试、超时清理和可定位日志；不调整战斗数值、匹配规则、资源清单或 CDN 配置。
- Risks: 失败 handle/cache 必须完整释放；成功加载不能受超时逻辑影响；iOS 抖音容器与短暂网络抖动需在真机人工回归。
- Minimum validation: 静态失败/超时/成功路径断言、项目 C# 编译、Unity 控制台检查（若 MCP 可用）、独立代码复审及 iOS 抖音真机门禁。
- Implementation result: `FightUnitAddressablesPreloader` 已移除战斗路径的自动重启，加入单操作 20 秒和整轮 30 秒超时、失败/取消清理及结构化错误；`FightPVPLoadingView` 失败后返回主界面；`PlatformMgr` 使用无破坏性的重试提示。
- Review: `/root/review_battle_preload_recovery` 终审 PASS，无 P0–P3。
- Validation: 静态断言 5/5、预加载器括号 100/100 PASS；Unity 2022.3.52f1c1 批编译受当前用户打开的同项目锁阻断，未得到编译结果。待 iPhone/iOS 抖音真机验证 CDN/Load 超时、取消、无 `RestartMiniProgramSync`、网络恢复后二次开战。

## Concurrent Task: 2026-09-19 Six-Hour MCP Inspection

- Window: 2026-09-19 18:04—2026-09-20 00:04 Asia/Shanghai；只读 QA，不修改游戏实现、配置、资源或通过GM改数据。
- Leader / live UI owner: `/root`。
- Independent performance evidence specialist: `/root/inspection_performance_audit`，已完成PERFORMANCE_AUDIT.md；仅分析本轮采样证据，不操作Unity，不实施优化。
- Status: 约六小时巡检窗口已完成，2026-09-20 00:04停止新增测试；unity-mcp自动续检已暂停，所有本轮测试/采样已结束。
- Final state / evidence: `production/reports/mcp-inspection-20260919/SESSION.md`、`VALIDATION_REPORT.md`；164项EditMode通过，PlayMode零用例，五段291个离散进程样本均响应。运行错误、手机渠道阻塞和未覆盖项见报告，不代表版本全流程验收通过。
- Closeout: Gate 0 NOT RUN；Gate 1 PASS限164项安全EditMode；Gate 2 FAIL（运行错误）；Gate 3 NOT RUN。独立性能复核完成，复盘已存production/retros/mcp-inspection-20260919.md；无游戏代码变更，无实现代码审查事项；无需修改标准，理由见主报告。
- Boundaries: Windows Editor MCP可用，手机/渠道宿主未确认可用；已验证与阻塞严格分开。普通对局早先一次确认产生6金币游戏自然存档，已记录，不声称存档绝对未变化。

## Current Task: CDN billing and client download confirmation (2026-09-28)
- Scope: Read-only confirmation of supplied CSV billing, startup resource downloads, persistent caching, retries and HTTPS requests. No client/build configuration changes.
- Leader: /root (billing and Loading/ResMgr call-chain).
- Specialist: /root/cdn_cache_audit (SDK/cache/build paths, independent read-only analysis).
- Validation: Static source/config evidence and bill reconciliation; live CDN access logs and device cache captures are not yet available.

- Closeout: Bill reconciled and read-only startup/cache/build audit completed. Report: production/reports/cdn-billing-20260928/CONFIRMATION.md. Confirmed broad cdn_all predownload and unbounded backoff retry; repeat-transfer contribution needs device/CDN logs. No client changes.

`n## Follow-up: Deep client resource download audit`n- Leader /root: Loading, Main, ResMgr and integration evidence.`n- Specialist /root/cdn_cache_audit: WeChat SDK persistent cache and build injection.`n- Specialist /root/fight_download_audit: Fight resource load/release caller graph.`n- Scope: Read-only diagnosis, no fixes or cache clearing. Distinguish memory reload from network transfer.`n
`n- Deep audit completed: current WX cache identifier misses ServerData/WebGL bundles; original JS function test returns false. Fight release→reload chain verified. Independent review /root/download_findings_review agrees with scope limits. No client change. Report: production/reports/cdn-billing-20260928/DEEP_CLIENT_AUDIT.md. Live 0.0.19 generated config and device network capture still required.`n

## Follow-up: Add WeChat ServerData cache path
- Authorized change: append ServerData/WebGL to MiniGameConfig.asset bundlePathIdentifier; retain existing exclusions.
- Implementation: /root/add_wx_cache_path. Leader: /root. Independent review: assigned after edit.
- Validation: exact single-line change and real SDK predicate execution; no build, upload or release.

- Independent reviewer: /root/download_findings_review. Necessary adjacent change: exclude .hash as well as json to preserve catalog update checks; user informed.


- Cache path change complete: two configuration fields updated; original SDK predicate 7/7 PASS, independent review PASS. User-authorized SVN commit r549 contains only MiniGameConfig.asset. No export/deployment; device persistence validation pending.



