# Complete animated character builder

Stage: Production; modify existing editor/content pipeline. Existing PC asset catalog, animation controllers and browser are the source of truth.

User requirements: full animated character assembly, not portrait creation; no portrait UI or new portrait output. Include actual PC helmets, weapons and shields; choose compatible equipment, levels and colors, preview actions, save independent reusable character prefabs and register them in existing BadNorthPreview. Current MyHero is reported unusable and is a diagnostic fixture, not accepted output. Preserve it as evidence; fix generation pipeline and provide corrected output separately.

Owners: hero_editor implementation; review_restore independent review; root scope, source inspection, validation coordination and closeout.

Scope: real equipment catalog and supported family mappings, editor assembly/preview/save/load, example and usage documentation. Do not promise arbitrary weapon/animation combinations. Do not generate every Cartesian product; tool is the user-requested deliverable. Do not alter original Priest, gameplay configuration or user import settings. Existing modified Client files protected by user-work-before.json.

Constraints: no Unity launch/compilation; no commit/push in this new task. Temporary data remains on D. Static evidence and any offline renders must not be described as runtime acceptance.

Minimum verification: source-to-option completeness and compatibility; selections change actual animated body/equipment; animation curves cannot reset user choices; material/texture persistence and prefab reference closure; save/load recipe semantics; generated character independently usable in Preview; original/user files unchanged. Independent code review required. Unity GPU bake/import/playback remain explicitly unrun.

## Source discoveries / acceptance refinements

Independent raw-prefab census confirms LevelMesh/LevelSprite equipment selection: three English bow meshes, three English shield meshes, three spear sprites and three flagpole sprites (12 references across 4 components). These dynamic source choices are required, beyond the static mesh currently assigned to each prefab. Preserve 13 native role appearances, including native Viking atlas offsets, plus five actual PartTex helmet choices and explicitly compatible armor tiers.

MyHero Parts.png is inverted relative to source-space lookup layout; old GPU baking orientation is a suspected cause. Old broad HasProperty(_PartTex) test also admits shadow materials. Fix deterministic composition and exact body shader selection. Old Skin/Hair/Maille controls did not target combat body colors; new controls must have a proven rendered target. Keeping the right lookup half alone does not establish embedded-weapon preservation; independently scanned body samples address x<64, so validate source encoded coordinates rather than assumptions.
