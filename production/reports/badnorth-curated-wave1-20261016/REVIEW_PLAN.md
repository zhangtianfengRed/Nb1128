# Independent review plan

Owner: review_restore; implementation owned by hero_editor / implement_assets. Current status: baseline preparation; not final acceptance.

No Unity, compilation, Git operations or portraits. Current source/configuration is the fact source. Root selects the curated roster; this lane does not invent or implement it.

## Protection

`reviewer_protection.py --capture` captures current SHA256 once for all BadNorthReusable files, battle Unit wrappers, Resources/Ref configuration, Addressables data and Scripts. Baseline cannot be overwritten. All later differences remain visible; no directory-wide exceptions. New curated folders may be added. Specific selected wrappers may change only after the approved roster names their paths. Existing wrapper meta/GUID, gameplay components, serialized skill/stat fields and original configs remain protected. Previously replaced characters and Priest are outside the replacement scope.

## Final acceptance

1. Match every approved unit ID and blue/red/tier wrapper against current configuration, role/weapon/attack semantics and existing consumers. A Preview registration alone is not battle/UI integration.
2. Verify deterministic explicit v4 recipes; no random generation. Compare silhouette, head/equipment, proportion and palette to the role rationale. Distinction cannot rely only on color or renamed assets. Retain visual judgment as a human gate.
3. Check new prefab persistent dependency closure, body lookup orientation/alpha, per-region color keys, inherited defaults and old source reuse. No transient window-owned objects or overwrite of previous works.
4. Verify every attached animation binding path exists; equipment matches its source-compatible attachment/aim/action chain. No animation overwrites chosen equipment unexpectedly. Verify default pose and reachable battle action mappings.
5. Compare allowed wrapper diffs to original bytes/serialized fields. Keep gameplay configuration and skill/stat fields unchanged, preserve meta/GUID and unrelated children/components. Resolve UI through its actual Addressables/resource chain.
6. Rerun protection hashes, report exact approved exceptions and any new files. Distinguish static/offline evidence from unexecuted Unity import, Editor Save, rendering and gameplay.

## Locked roster / baseline completion

Root locked 1006 Mage, 1011 Athena, 1012 GuanYu, 1013 Caesar and 1015 Charlie (expected 30 existing wrappers). User authorized custom weapons; they must be identified as project-authored, not PC-extracted. Mage clones the existing Priest casting chain but uses a new wand/palette without healing visual semantics. GuanYu uses a new pole blade compatible with Twohanded motion. Charlie keeps the existing gameplay root DOJump; no additional source jump displacement. New equipment must survive recipe reload/rebuild, not only appear in an offline prefab.

Captured 7893 files in reviewer-baseline.json, plus 1306 actual Client/Assets/Src files in reviewer-src-baseline.json. Original text of all 66 unmapped wrappers is in reviewer-original-wrappers.zip (207540 bytes), each verified against inventory hash before capture. This is review evidence, not runtime content; preserve unchanged snapshots and exclude backup payloads from any later publication as appropriate.
