# Validation report — Kings League migration

## Result and scope

Implementation and independent static review complete. 151 HD animation groups are imported as 459 source-data files (80,927,375 bytes) and 151 character definitions. All 26 active soldier types and 156 blue/red/level wrappers now use this collection. Gameplay values, skill logic, loading identity and business attachment roots remain owned by the existing project.

**No Unity startup, asset refresh, C# compilation, build, Play Mode or EditMode test was performed, as explicitly requested by the user.** This report does not claim compilation success, an empty Console or live rendering/gameplay acceptance.

## Gates

| Gate | Status | Evidence / limitation |
| --- | --- | --- |
| 0 — compilation | NOT RUN | User forbids compiling; no Unity or standalone C# compiler invoked. |
| 1 — Unity automated tests | NOT RUN | User opens editor to verify. |
| 2 — offline data/reference cross checks | PASS | Actual binary parser, source hashes, definition references, wrapper documents and independent review. This is not a Unity integration-test result. |
| 3 — gameplay/render statistics | NOT RUN | No live scene or performance measurements. |

## Executed checks

- `import-static-validation.json`: 151 groups, all 459 source file SHA256 values match the import manifest; 846 unique new GUIDs, zero failures; all imported data pointers resolved. 791 protected plugin/config/package/project/workbook paths hash-checked unchanged.
- `independent-binary-metadata.json`: all 302 original HD/4k skeleton packages parsed as Spine 3.6 binary; animations, skins, durations and events read from data rather than inferred from Unity wrapper clip names.
- `independent-mapping-check.json`: all final 26 mappings have genuine idle, locomotion, attack and defeat actions. The initial Kuregon mapping lacked run and was replaced by bandit_chief.
- `integration-manifest.json` and read-only generator: all 156 wrapper document and metadata checks pass; 26 distinct visual sources; existing roots, physical components and attPoint/hitPoint/hpPoint references retained.
- `independent-protected-hash-check.json`: baseline contains 35,784 original paths; the 160 explicitly changed originals use the separate before-scope snapshot as authoritative. Outside allowed changes/new subtree, no unexpected changes or missing files.
- `INDEPENDENT_REVIEW.md`: different agent reviewed namespace separation, official 3.6 APIs, weighted meshes, clipping, PMA/second-color rendering, actual animation aliases, attack timing, speed, cancellation/reentrancy, pose reset, UI bridging and final shot-origin/framing changes. No unresolved static blocking findings.
- New subtree contains no `.meta.meta` leftovers; the temporary metadata generation defect was removed and generator guards corrected.

## Change and fix summary

- Added isolated official Spine 3.6 core, Unity renderer/material and explicit editor browser. Original Spine 4.2 package remains available to existing API consumers; the new data is not sent through its importer.
- Replaced complete active roster visual subtrees and routed battle/UI animation through matching runtime data.
- Added staged attacks and exactly-once callbacks that invoke existing damage/projectile code. Generic `attack` events at time zero are treated as control cues, preventing early hits on warrior_infernal.
- Independent review caught and fixed `AnimationState` type ambiguity and prefixed-idle selection. Follow-up fixes add setup/track reset for reuse, real bone-based shot origins, idle-based normalization, bounded motion framing and editor static visibility.

## Uncovered checks, risks and human gate

Open the project and use **Tools → Kings League → 角色动画浏览器**. Verify Unity import/compilation/Console, a selection of all character categories, skin/action changes, transparency/sorting/facing and camera framing. Then check actual battle and all UI entry points, healing, death/revive/pool reuse, and attack callbacks at slow and fast attack intervals.

Some source animations contain no contact marker. Their visual release boundary or single-clip midpoint is used as an explicit approximation; live visual timing requires human acceptance. Original mounted/artillery gameplay may now be represented by available new foot-character designs. Neither static review nor data parsing establishes the final appearance or live behavior.

## Retrospective and standards-promotion review

Retrospective: `production/retros/20261020-kings-league-editor-browser.md`.

No standard change is required for this delivery: the migration-specific decisions and manual gates are captured in the asset README and task reports. The isolated legacy-runtime approach is a candidate for project-level guidance after Unity validation; promoting it as a proven project standard before that gate would overstate the evidence.

## Follow-up correction — 2026-10-21

Actual user rendering exposed white preview cards: 17 groups lacked the separate training/shadow atlas dependency. The original 302/302 binary check was metadata-only and did not establish real atlas-region closure. This limitation supersedes any broader inference of resource readiness from that check. The follow-up repairs shared dependencies and incomplete UI-stage cleanup, and validates all 151 definitions against real region/page references. See production/reports/kings-league-white-blocks-20261021/VALIDATION_REPORT.md; live rendering remains the user's gate.
