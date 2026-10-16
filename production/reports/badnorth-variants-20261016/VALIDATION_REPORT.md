# Runtime appearance variants

## Scope and implementation

Extend the existing character assembler and BadNorthPreview, without creating portraits. Recipe v3 adds source-based hero/minion layers, squad levels, normal scale and the Standard hero's serialized Giant scale with inverse FlagPole ancestor compensation. The equipment catalog now contains23 entries, including all8 Berserker RandomMesh shields. Four complete animated examples are registered in the existing scene. The editor and scene preview provide stable world-scale comparison and rulers.

Banner integration adds5 source shapes and13 source trait infoSprites, persistent texture/material/mesh assets and portable waving. The PC exported Unlit/Flag is a dummy shader: the portable white/selected-color mask decode and lightweight motion are adaptations, not claims of original shader or wind-physics equivalence.

## Executed checks

- Leader ran `production/scripts/badnorth-verify-variants.py`: PASS_OFFLINE,23 equipment choices,8 random shields,30 body lookup fixtures with maximum channel difference1/255 against independent source-space references,4 examples registered and reference-checked.
- Leader ran `check_protected.py`:5696 pre-task protected asset files unchanged. Reviewer protection uses a separate5196-file baseline and explicitly allows only the requested GeneratedHeroes README documentation update.
- Leader ran `production/scripts/badnorth-banner-verify.py`:PASS,5 shapes,13 traits,6 persistent banner samples and50 resolved references; frontal wave frame difference8449 pixels.
- Independent reviewer checked source branches, actual trait serialization, animation bindings and persistent references. Existing English clips do not animate the root or compensated Billboard scale. Example clip paths resolve.
- Leader inspected fixed-scale body comparison and corrected banner shape sheet. Body sample heights194/194/217 pixels use the same440pixels/world-unit camera convention; hero/minion layers differ without requiring different height.

## Gates and limitations

| Gate | Status | Evidence boundary |
|---|---|---|
| 0 Compilation | NOT RUN | User constraint: do not launch Unity or compile. |
| 1 Unity tests | NOT RUN | No EditorWindow or SaveAsPrefabAsset execution. |
| 2 Offline cross-checks | PASS, scoped | Source selectors, lookup comparisons, serialized examples and protected resources; not Unity rendering. |
| 3 Runtime statistics | NOT RUN | No runtime session. |

Human gate remains open for actual Unity import, window save/load, scene playback and visual acceptance. No Git commit or push was performed. This change fills the confirmed omissions; it does not establish exhaustive reproduction of every PC runtime appearance combination or gameplay trait behavior.

## Review closeout

Independent REVIEW.md is accepted for static/offline scope, with no remaining blocking finding. Banner persistence and source evidence are in BANNER_VALIDATION.md and reviewer-banner-persistence-results.json. The actual Giant prefab references a persistent26-vertex mesh, material, runtime shader and trait texture. Independent frontal wave sampling keeps the pole fixed; the implementation frame comparison reports8449 changed pixels. The implementation report is IMPLEMENTATION-VALIDATION.md. Retrospective and standards-promotion review are recorded in production/retros/badnorth-variants-20261016.md.
