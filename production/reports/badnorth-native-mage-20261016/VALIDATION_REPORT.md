# Native mage and shorter weapons validation

## Scope

Production / modify existing system. Correct Curated1006 from the split Priest foundation to the PC assembler's native English_Spear body, Beanie parts, materials and action library. Preserve the user's approved gray-blue/warm-white colors. The screenshot informs comfortable intensity and color relationships rather than prescribing brown/red hues.

The user subsequently requests shorter Athena1011 and GuanYu1012 weapons, approximately the new Mage wand length. Three source/output works and 18 battle wrappers are in scope; the other138 wrappers, original PC resources, Priest1005, Caesar, Charlie and gameplay/configuration remain protected. Browser output identities are unchanged.

## Executed evidence

- Root reran badnorth-native-mage-verify.py, exit0: actual persisted squadLevel1/minion0/Beanie composition exactly reconstructs Parts, all27 palette keys resolve, lookup pixels match within1e-6, volumetric staff/stone and root1001 validated. No Priest action names or split Rig remain in active source/output.
- Root inspected first-look.png and eight-directions.png. The new body is PC-native; gray-blue/warm-white relationship is retained. Staff geometry remains visible in vertical directions. Flat grip surfaces retain the existing portable spear behavior and can look narrow at exactly vertical aim.
- Root inspected short-weapons-before-after-fixed-scale.png: all three weapons share a fixed camera/ruler; spear and crescent blade are distinct. New short weapons have total length0.67 and grip-to-tip0.49 in authored world units, matching the Mage reference without shrinking characters.
- Independent reviewer checked actual short mesh triangles, polygon areas and thickness. A draft fan triangulation across the concave blade was corrected to ear clipping. Existing Transform values are preserved: Athena10 source+10 output, GuanYu15 source+15 output. The initial review counter was vacuous due to zip CRLF parsing; normalized rerun requires a positive count and passes.
- Original9338-file independent baseline is preserved. All entries in pre-change Mage/source and short-weapon archives plus independent18wrapper archives match that baseline. Independent review traced the missing integration hash file to a snapshot loop variable accidentally reusing the baseline path: it wrote JSON into the unused old MageParts.png.meta. The owner restored the meta from the verified archive (SHA df0522ade31dac243be9baa3cc9bbc659aa5befbaf3e5ad1eba0e7709879bc9e matches both independent baseline and archive), fixed baseline_path/entry_path variables, and added strict existing-meta checks within all three changed source folders. Root read the fix and restoration evidence. Integration uses the original independent baseline, never current-file rebasing.
- Existing Spearman attack/callback path is retained, including .3 impact scaled through the existing attack interval logic. No runtime aim, skill, damage, or healing adapter changes are required.

## Integration and review

Final18-wrapper migration completed. After the metadata repair, default read-only verification returned exit0:18 changed wrappers/138 others protected,9220 protected files in the integration check,137 reachable dependencies and21 materials. Mage has15 native actions, attack length.5 and existing release.3. Shared runtime, Preview scene and historical previous-wave manifest remain unchanged. Independent final REVIEW.md passes the scoped static/offline work with no confirmed unresolved blocker:9338 originals include exactly28 authorized changes,9310 byte-identical and0 missing; all18 wrapper gameplay documents/meta and restored old texture meta pass. Runtime validation remains unrun.

## Gates

- Gate0 compilation: NOT RUN, persistent user constraint against Unity launch/compilation.
- Gate1 Unity tests: NOT RUN for the same reason.
- Gate2: listed static/offline checks and integration PASS; independent final review PASS. Runtime cross-validation NOT RUN.
- Gate3 runtime statistics: NOT RUN.
- Human gates: actual Unity import/Console, creator load/save/reopen, animated browser, game UI/battle visibility, aim and subjective visual acceptance. Offline renderer is approximate, not a Unity screenshot.

## Handoff and learning

Use existing BadNorthPreview entries and the three Curated folders' Recipe.json files. Mage details are in HANDOFF.md. Old unused split Mage files are retained for recovery but are not referenced by the new active source/output. Original Priest remains separate and unchanged. No portraits, Unity launch, compilation, commit or push were performed.

Retrospective: production/retros/badnorth-native-mage-20261016.md. Existing asset-resource-standard already covers source identity, real grip tracks, palette reconstruction and protected sources; no additional standard needed. Historical previous-wave manifests remain unchanged and describe the prior revision.
