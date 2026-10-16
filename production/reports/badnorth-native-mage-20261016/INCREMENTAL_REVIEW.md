# Incremental review

Independent reviewer: review_restore. Not final runtime acceptance.

## Findings

- Resolved: Mage generator initially baked minion0 while Recipe squadLevel3 caused C# to rebuild a different tier. Final Recipe squadLevel1/identity0/Beanie matches the actual composition. Read-only verifier was rerun successfully: Parts exact, 27 keys resolve, float output matches, native Spearman actions/root1001 and volumetric staff.
- Pending short-blade correction: short-weapons prism used a triangle fan for a concave crescent. Independent signed-area check gives polygon area .012689 vs sum of absolute fan areas .020977, with two reversed triangles. This is actual overlapping/outside fill, not a subjective silhouette preference. Requested ear-clipping front/back faces before extrusion.
- Integration verifier initially required Spearman_Fall although the real source provides Spearman_Death and Archer_Fall. Reported to integration owner to check the actual contract rather than fabricate action names.
- P1 found during final protection: existing `Curated_1006_Mage/Source/MageParts.png.meta` was overwritten with the 7923-file baseline JSON. The snapshot function assigned `p` to the report path, reused `p` for archive loops, then wrote the baseline to the last asset meta instead. This also explains the missing integration-before.json. Reported to root/owner for exact archive restoration and distinct variable naming. A whole-Mage-folder allowlist had hidden this in owner checks; independent exact changed-file review caught it. Must restore original bytes before acceptance, even though that old atlas is no longer reachable by the new PC Mage.

## Actual asset and code observations

New Mage is a PC body with a soft cap, gray-blue body and warm-white cap/grip/staff tip. Final first-look image inspected. Private old Priest files may remain as unreferenced historical assets, but active output has no split Rig or Priest action family. Creator maps the Mage alias to English_Spear and removes the old ordinary-RGBA body exemption. Source/catalog/recipe use the PC foundation.

Eight-direction image inspected: volumetric shaft and stone remain visible up/down. GripBack/GripFront are local XY planes; the original Spear_0 sprite's hand was also a local XY plane under the same aim chain. Original Billboard shader uses UnityObjectToClipPos rather than camera-facing reconstruction. Vertical grip narrowing is therefore an inherited portable planar-hand limitation; do not claim volumetric hands or introduce a new animation system.

Additional12 wrappers captured against the original9338-file hash baseline, without rebasing. Final scope is18 selected wrappers,138 unrelated wrappers protected. Source-generated short equipment must survive recipe rebuild; Athena's previous explicit elite-spear selection must be cleared/locked so it cannot restore the long spear. Body scaling and all original animations remain unchanged.
