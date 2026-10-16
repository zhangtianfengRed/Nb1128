# Incremental independent review

Owner review_restore. Not final acceptance; assets are still being implemented. No Unity/compile/Git operations.

## Resolved design issue: GuanYu weapon motion

Actual `Viking_Twohanded/Animations/Twohanded_Attack.anim` has only the BodyAnim/BodySprite/BodySprite sprite curve, no Weapon Transform animation. The source prefab's Weapon object has only a Transform. A newly attached long blade on that slot cannot inherit a hand-following swing and risks duplicate baked weapon artwork. English_Spear/Spearman_Attack actually animates BounceAnim/SpearAim/SpearAnim. Root confirmed GuanYu switches to this independent weapon chain, using its real thrust motion; do not describe it as recovered Twohanded slashing. Final checks must still inspect complete attack frames and absence of duplicate weapons.

## Scoped runtime review

Read initial BadNorthCuratedVisual, BattleUnitTint and BadNorthUIPreview patch. No confirmed code blocker: normal effect is checked separately from team color; marker + RGBA-white effect uses clamped .12 strength, otherwise old amount 1 remains. SpriteRenderer non-indexed property-block behavior is retained. UI scale correction is gated by marker on the source character root. Final generated assets must put the marker on that same root, only on the five new sources and their 30 wrappers; unrelated Palette_Demo/old works must not receive it. Battle root scale must equal authored scale × 2.5 so UI division restores authored proportions.

## Visual criteria clarification

User allows other hues. Compare saturation strength, brightness contrast, material/shadow treatment and broad color-block complexity against actual PC references; do not impose exact source RGB matching. GuanYu uses Spear movement; Charlie retains Tank weapon and existing gameplay DOJump with Run pose, without adding native jump displacement.

## Outstanding final evidence

Actual five prefabs, recipes, original-PC comparison sheet and action frames; editor reload support for custom equipment; exact 30 wrapper semantic diff and marker placement; actual UI mapped role list; source/old works/config/skill/meta protection. Source assets were not yet written when this incremental note was created.

## Findings after first assets landed (pending fixes)

- P2: `BadNorthBuild.Prepare` protects generated `_Animated.prefab` but not catalog-authored `/Source/Base.prefab`. These new rebuild sources would enter `PrepareMaterials`; if retaining an English/Viking root name, they also enter the canonical controller adaptation branch. Requested explicit catalog-based protection before generic preparation. Creator authoredSource path/unit matching and lockedEquipment validation itself has no confirmed blocker.
- P2: new Mage mesh staff does not inherit old sprite death alpha. The reused Priest_Death curve fades StaffVisual m_Color.a to .37615741 at .66666667, .030291522 at .76666667 and 0 at .8. New StaffWood/Crystal/CrystalShade/Socket MeshRenderers have no equivalent binding, so they can remain visible after the body disappears. Requested Mage-only fade compatibility, keeping original Priest assets unchanged.
- Confirmed GuanYu source disables original Spear_0 SpriteRenderer and attaches all three new mesh pieces under its animated Transform chain. Final full-motion/aim geometry and visual inspection remain pending.

## Freeze-candidate review

Prepare source protection and Mage alpha findings are fixed. `reviewer_mage_alpha.py` passes 7 private clips × 4 material alpha tracks with runtime/editor curve equality and GenericBinding CRC/type checks; Death ends at zero. `reviewer_recipe_pixels.py` independently resolves 14 saved choices (10 body + 4 shield) and compares actual serialized float textures against recipe replay with maximum channel error 2.97e-8 and exact float32 alpha. This uses the reviewed offline partition model, not C# execution.

Final visual candidate now includes original PC references and uncut weapons, reduced blade size and dark red shield. New focused finding: the original spear sprite includes the visible blue glove; disabling that whole renderer also removes the glove. GuanYu's three replacement meshes contained only pole, blade and collar, leaving no visible hand at the grip. Root confirmed and authorized a minimal glove matching the actual source grip, with integration paused for this single fix. Do not enlarge the scope into another style iteration.
