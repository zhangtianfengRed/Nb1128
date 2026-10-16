# Independent review contract — in progress

Reviewer: review_restore, independent from hero_editor / implement_assets. Uses repository code-review skill. No Unity, compilation, runtime execution, or Git publication under user constraint; offline references must not be described as executing the C# window.

- Raw HeroLevelDependent evaluates max(0,squadLevel-1), inclusive min/max. Hero removes maxLevel==0 nodes and decrements only minLevel; minion removes Hero-tagged subtrees. Crown remains a separate conditional branch. Verify actual active sprites and pixels for all five helmet families and three armor tiers in both modes; do not replace hero rules with level+1.
- Original Agent scale includes squadTemplate.level; Giant uses serialized 1.2/1.225/1.245/1.255 indexed by squadLevel and inverse FlagPole correction. Verify saved localScale and source-equivalent visible dimensions, with fixed camera scale across examples.
- RandomMesh has eight Berserker shield references (prior audit JSON). Check recipient leaf, persistent MeshFilter binding, native defaults, and original 12 level selector references retained.
- Banner variant shape/texture/border/color must be sourced; original banner composer cropping affects geometry, not just atlas UV. Check generated asset reference closure and helper reinitialization without EditorWindow lifetime. Portable waving must be labeled approximate if not source-equivalent physics.
- Preview scene/window cleanup, temporary hideFlags, shared material mutations, saved default pose, scale after animation sampling, and recipes round-trip require static code checks.
- Protection baseline captures existing Characters, Models, RebuiltSprites, GeneratedHeroes and texture importer metadata. New outputs are permitted; existing user works and source character assets must remain unchanged unless individually authorized.
- Visual comparisons use fixed world scale and explicit ground/reference marks; per-object bounds framing is insufficient for height comparison.

Status: awaiting implementation; no final acceptance yet.
