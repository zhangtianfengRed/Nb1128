# Runtime character variants — retrospective

The previous inventory covered base prefabs and level equipment but missed runtime hero/minion layer selection, random shields, serialized trait scales and generated banners. The user-visible result was an incomplete assembly tool despite a valid imported asset graph.

This task uses the original MonoHero/Agent/RandomMesh/FlagMesh selectors and serialized trait assets as evidence. Implementation and independent review are separate. Thirty source-space body comparisons and fixed-camera body samples distinguish valid reference reconstruction from Unity execution. Existing user assets are protected by pre-task hashes; the explicitly updated GeneratedHeroes README is treated as documentation, not an unexplained asset exception.

Review caught banner border/attachment loss and depth-only waving that was invisible in a front orthographic view. These findings show why resource closure alone is insufficient for animated visual assets. Save-time mesh ownership and temporary preview objects also need review.

Promotion review: extended the existing Composed Character Assets section of Docs/Standards/project/asset-resource-standard.md with runtime random/identity/trait inventory and fixed-camera scale checks. No parallel standard was created.

Remaining validation boundary: offline checks do not execute the C# window, asset import, shader compilation or Unity animation rendering. User's no-Unity/no-compilation constraint remains in force; final visual acceptance remains a human gate.
