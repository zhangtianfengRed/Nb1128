# Curated wave 1 retrospective

The existing assembler, source palette partitioning and native animation families supported a deliberately chosen five-character batch while preserving previous works. Side-by-side references clarified the user's actual requirement: different hues are welcome when saturation, contrast, materials and shape complexity remain coherent.

Three source assumptions needed correction: Twohanded's empty Weapon node had no attack motion; replacing Spear_0 also removed its baked-in hand; and custom Mage meshes did not inherit the original sprite's death alpha. Independent review caught the hand and fade issues before final delivery. New source prefabs also needed protection from the generic Prepare pass.

Early contact sheets were too late and clipped long weapons. Future batches should render one complete source/variant pair early, at a fixed scale with enough margins, before expanding to all roles. Freeze assets only after visibility, grip and reset checks; dependency hashes must be refreshed after any later repair.

Promoted three project-specific rules into Docs/Standards/project/asset-resource-standard.md. No common workflow rule or second asset standard is needed. Unity execution and subjective visual acceptance remain explicit unrun gates under the user's constraint.
