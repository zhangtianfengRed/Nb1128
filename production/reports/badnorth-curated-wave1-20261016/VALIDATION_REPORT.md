# Curated wave 1 validation

## Scope and result

Five independent editable compositions replace roles 1006 Mage, 1011 Athena, 1012 GuanYu, 1013 Caesar and 1015 Charlie. Each is registered in the existing BadNorthPreview and retains a v4 recipe and Source/Base.prefab. Thirty battle wrappers and the exact five UI IDs are integrated; mapped totals are now 20 roles/120 wrappers, with 6 roles/36 original wrappers remaining.

The user permits new hues but requires similar color intensity, material/shadow treatment and simple shapes to existing Bad North characters. Root inspected the final same-scale eight-character offline comparison, including original PC references, and the 24-pose attack/run reference sheet. This is an offline visual check, not Unity or user acceptance.

## Executed checks

- Integration lane executed the final scoped migration and read-only verification: 30 replacements, 126 other wrappers protected, 7748 protected files, 329 reachable dependencies and 17 materials. Dependency/meta hashes and marker, scale and action-list contracts are recorded in curated-prefab-manifest.json.
- Root reran badnorth-curated-recipe-verify.py: five source paths/actions valid, Mage has six actions without Heal, all ten PC body choices reconstruct saved pixels.
- Independent reviewer replayed fourteen choices (ten body plus four Caesar shield): maximum channel error 2.97e-8 and exact alpha at float32 precision. See reviewer-recipe-pixels-results.json.
- Independent Mage verification: seven private clips × four new mesh alpha curves match the original staff's runtime/editor curves and binding CRCs. Death ends at zero; normal actions restore visibility. Original Priest clips remain unchanged.
- GuanYu uses actual animated SpearAim/SpearAnim/Spear_0 hierarchy. The new blade was reduced to 60% of the first draft; simple gloves restore the hand region embedded in the replaced spear sprite. All fifteen source spear clips were checked for visibility curves; no separate sprite alpha/enable behavior needs porting.
- Independent final protection check covers 9199 original files: no missing files, exactly 30 approved wrappers and five authorized hooks changed, with the remaining 9164 byte-identical. Thirty wrapper gameplay documents/meta and marker placement pass. Removing exactly the five new Preview reference lines restores the original scene hash. See REVIEW.md and reviewer-wrapper-results.json.

## Fixes and boundaries

New equipment is project-authored simple mesh geometry; it is not labeled extracted PC art. GuanYu reuses spear thrusts, not new slashing animations. Charlie retains native Tank weapon/animation and the existing gameplay jump. Mage retains the offensive IceBall skill and does not use healing presentation. Gameplay configuration, skills, damage callbacks, collision and attack/hit/health nodes are preserved.

New curated markers retain most of the authored palette during normal team tinting; nonwhite effects and unmarked characters retain the existing tint behavior. New UI scale restores authored proportions. Catalog-listed source prefabs are protected from generic Prepare conversion. Original Priest and previous works remain protected.

## Gates and residual risks

- Gate 0 compilation: NOT RUN, per persistent user constraint against Unity launch/compilation.
- Gate 1 Unity tests: NOT RUN for the same reason.
- Gate 2: PASS for the explicitly listed static/offline checks only; runtime cross-validation NOT RUN.
- Gate 3 runtime statistics: NOT RUN.
- Independent final review: PASS for static/offline scope by review_restore; no confirmed unresolved blocker. Final glove geometry, wrapper preservation, recipe pixels, private alpha clips and code contracts were reviewed.
- Human gates: Unity import/compiler/Console, actual recipe load/save and browser animation, battle/UI visibility, death/reset behavior and subjective art acceptance remain unverified. Offline rendering does not reproduce all Unity lighting or derivative anti-aliasing.

## Handoff and standards

See HANDOFF.md for paths and editing steps. New assets live under Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_*. No portraits, Unity launch, compilation, commit or push were performed. Temporary work and reports stay on D.

Project asset-resource-standard.md now records three stable lessons: inspect real weapon curves, inherit equipment fade/reset, and protect editable recipe sources from generic conversion.
