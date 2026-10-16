# Character assembler: independent color regions

User asks to create new character palettes in the existing assembler, with independently assignable original color blocks rather than a global tint multiplied by colored artwork. Follow-up explicitly limits the goal to new compositions without affecting old characters.

Production / modify existing system. hero_editor owns editor and recipe integration; implement_assets owns isolated palette assets/helpers and any new shader; review_restore independently reviews source/color semantics, reference persistence and protection; root coordinates. Use the project start/code-review/task-close workflow.

Do not whiten shared originals or modify old shaders/materials/prefabs. Encoded sprite RG is lookup addressing, B lighting and A SDF, so preserve that data. New outputs own their palette resources. Default palette preserves present appearance; individual replacement must not multiply by old hue. Preserve shading, transparency, animation bindings and old recipe compatibility. No portraits, Unity launch/compilation, or Git publication. Temporary work stays on D.

Acceptance: controls correspond to actual visible regions; default/reference render values match, a saturated replacement affects only the selected region, white can remove inherited hue, source assets and prior compositions remain unchanged, saved outputs reference persistent resources and survive editor-preview cleanup. Offline verification is not Unity execution or human visual acceptance.

Implementation contract: editor-only color-block session built from renderer/material/source regions, with disconnected regions independently keyed even if their source RGB is equal. Body targets lookup pixels reached by all animation sprites; equipment targets sampled texture/vertex color sources. Unchanged regions remain byte-identical; changed regions use selected RGB with neutral scalar shading. Original alpha and encoded sprites remain untouched. New recipes use v4; older recipes retain legacy multiplication until explicitly converted in the editor. The conversion affects only the preview/new output.

Stage evidence: existing production character prefabs, shipped action controllers, composer, saved user works and established browser are present. Main risk is compatibility and asset isolation, not a new gameplay architecture. Extend the existing editor and persistent output path.
