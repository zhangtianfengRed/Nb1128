# Hierarchy clone-name fix — independent review

Reviewer: /root/review_restore, separate from patch owner /root. Result: PASS static review; no remaining finding in this small patch. Unity was not launched or compiled.

The PartTex catalog and source prefab contain exactly 89 matching numeric paths and names. The catalog includes an empty-path root named PartTex_Spriteshop. Find(root, "") returns that root. Before the patch, Compose instantiated the source but retained its generated (Clone) suffix, so the first strict name comparison rejected the clone even though the source hierarchy matched. This affects every custom helmet composition, not just the reported Beanie/veteran choice.

The patch restores the instance root from asset.name before validation. This is appropriately narrow: it does not replace the root name with a possibly stale catalog name, skip the root, alter child names, weaken child/path checks, or mutate the source prefab. Errors now include the path, expected catalog name, and actual name, which makes real future mismatches diagnosable.

Other Instantiate sites in BadNorthReusable/Editor were inspected. The battle instance is not subjected to catalog-root-name validation and gets its saved name explicitly; BadNorthBuild clip/capture instances have no equivalent catalog-name check. No second matching defect was found.

Review limitation and correction: the previous independent offline checks validated serialized source names and composition math, but did not model Unity's clone root naming. That gap allowed this editor-execution failure through static acceptance. This review confirms the causal code fix and the source hierarchy; it does not claim that the user interaction was rerun successfully in Unity.

Reviewed BadNorthHeroCreator.cs SHA256: 657c43f19cfe50e5dccd583acdb70df48defd2d145234d4075b92a3529f140c1
