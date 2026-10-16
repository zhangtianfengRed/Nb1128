# Complete character builder retrospective

## What worked

The user's actual MyHero output exposed defects not detected by source GUID checks. Independent source-space inspection found inverted lookup pixels, broad material matching that included the shadow, ineffective portrait-derived controls, and runtime equipment selectors omitted from a static Prefab-only inventory. Separate implementation and review lanes traced all 12 LevelMesh/LevelSprite resources and protected 41 current user files.

## What failed previously

An offline example produced by a different composition path did not validate the editor's GPU baking implementation. Describing the prior creator as an animated-character tool was stronger than its unexecuted editor workflow evidence justified. Five helmets and static native weapons also did not establish complete PC equipment coverage.

## Reusable learning

Validate the actual generated output and the implementation's coordinate convention, exact shader consumer and active part choices. Inventory dynamic visual selectors. Compare each supported combination against independent source-space evidence, and keep editor/runtime/visual acceptance explicitly separate from serialized closure.

## Promotion review

Updated Docs/Standards/project/asset-resource-standard.md, Composed Character Assets section. These are stable safeguards for this project's encoded character pipeline, not a claim that portable rendering reproduces the original compiled shaders. No repository-wide process change needed.

## Remaining gate

Unity launch, compilation and actual editor save/playback remain unrun under the user's existing constraint. Final independent static conclusions are recorded separately in production/reports/badnorth-character-builder-20261016/REVIEW.md.
