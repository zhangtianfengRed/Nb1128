# Independent review — PC-native Mage

Owner review_restore; implementation by hero_editor/integration lane. No Unity, compilation, Git or portraits. Status: baseline captured, implementation pending.

9338 current resource/config/code files captured once in reviewer-baseline.json. Six current Mage wrappers saved separately for semantic comparison. Preserve all other 150 wrappers, original Priest, four other curated works, previous generated works, original PC source assets, all gameplay configuration/skills and wrapper GUIDs. Only exact new Mage source/output, required Creator/catalog consistency and six Mage visual subtrees may change after scope confirmation; no blanket folder exemption.

The new output must actually use a PC-native body and its existing animation family, rather than retaining the authored Priest rig or forcing Priest_Cast naming to trigger old behavior. Choose a source with a real animated independent weapon chain. Confirm source sprite includes neither lost hand nor duplicate weapon. New staff must follow actual grip, aim and action transforms through representative frames, and preserve any existing fade/enable/reset behavior. Use the established Bad North intensity/material treatment with deep brown, warm white and restrained dark red direction.

Validate authoredSource/catalog/unitIndex/recipe reconstruction, source family and public action bindings, persistent references, six-wrapper gameplay document preservation, retained single gameplay impact callback and existing IceBall skill. Report the real source action (for example thrust) accurately; do not claim a newly animated cast. Final source image and actual old-PC comparison are required. Existing curated marker/tint/scale policy must remain scoped; all old unrelated works stay unchanged. Offline checks do not establish Unity import/load/save or runtime success.

Latest user clarification supersedes the initial brown/red direction above: retain the accepted gray-blue/warm-white Mage pairing. The screenshot illustrates color intensity/pairing only. Do not impose brown/red as an acceptance condition or introduce another color iteration.

## Authorized extension

User additionally requests shorter Athena/GuanYu weapons, approximately the first-look Mage wand length. Review scope therefore becomes three roles / 18 wrappers, with other 138 wrappers protected; Caesar/Charlie and original Priest remain protected. Original 9338 baseline stays unchanged. Twelve additional current wrapper texts were captured in reviewer-short-weapon-wrappers-before.zip after verifying each still matched that original baseline. Check actual weapon geometry length, unchanged body scale/animation/grip and intact visible hands. The shortened equipment must survive authored-source recipe rebuild, including Athena's previous elite-spear selection; output-only scaling is insufficient.

## Initial confirmed finding

Native Mage generator baked Beanie minion level 0, but saved squadLevel=3 / level=0. C# Compose uses squadLevel rather than legacy level, so a recipe reload would select a different armor layer and palette keys. Requested matching squadLevel and independent composed-lookup reconstruction before acceptance.
