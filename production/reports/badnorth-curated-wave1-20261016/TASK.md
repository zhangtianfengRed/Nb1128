# Curated replacement wave 1

User authorizes a deliberately designed first batch for still-unreplaced roles, created through the character assembler's rules and editable recipes, followed by actual integration. No random combinations. Follow-up explicitly permits new held equipment designed around existing grip positions, length and animation motion; absence of a ready-made weapon is not a reason to exclude a suitable role.

Production / modify existing system. Root art-directs and coordinates; hero_editor owns new assets, v4 recipes and necessary minimal creator authoring support; implement_assets owns precise battle/UI integration; review_restore independently reviews appearance, compatibility and resource protection.

## Locked batch

| ID | Role | Animation/shape foundation | Art direction |
|---|---|---|---|
| 1006 | 法师 | Independent copy of authored Priest casting rig | Existing PC slate cloth, warm gray-white and restrained metal accents; new simple magical staff; no healer identity. |
| 1011 | 雅典娜 | English Spear hero | Pointed elite helmet, long spear; ivory, cool steel and restrained old gold. |
| 1012 | 关羽 | English Spear independent weapon rig | Simple crescent pole blade on native spear grip, broad helmet/heavy armor; source gray-olive cloth and small dull copper accents. Reuses polearm thrust motions, not newly authored sweeping attacks. |
| 1013 | 凯撒 | English SwordShield hero | Square helmet and elite shield; source muted cloth, warm steel and small old-gold areas. A new commander interpretation, not a claim that the old model used sword/shield. |
| 1015 | 查理 | Viking Tank | Native broad heavy silhouette and baked weapon retained; source muted cloth and dull metal. Existing skill's root jump remains authoritative. |

1006 keeps configured offensive IceBall skill and uses cast presentation, not Priest healing.1015 skill already moves the root with DOJump and calls its damage action; do not add a second native jump displacement. All gameplay/ref configs, colliders and gameplay attachment transforms stay intact.

## Acceptance and constraints

- New independent assets and reloadable recipes, no overwrite of prior works, source characters or authored Priest. Original equipment additions must be labeled project-authored rather than extracted PC assets.
- Replace only the locked roles' relevant battle/UI wrappers and mappings. Verify exact paths before writing; expected30 wrappers is a hypothesis until inventory confirms.
- Distinguish five silhouettes and controlled palettes; inspect source-driven contact sheets and representative action frames, grip geometry and visibility.
- Latest user priority: match the CURRENT Bad North roster's overall palette. Use actual PC materials as a reference for saturation, value contrast, shading and material finish, not as an exclusive list of permitted hues. User explicitly allows different colors provided their intensity feels produced by the same workflow. Preserve simple large color regions; avoid excessive saturation, elaborate ornaments or strong glow. Contact sheets must include original PC references alongside the new batch.
- Preserve skill IDs, damage timing callbacks, stats, Addressables/loading identities and gameplay nodes. Ensure UI takes the new visual path, not only the browser scene.
- Register all five new complete characters in the existing browser. User can later reopen recipes and adjust colors/equipment/actions.
- User's no-Unity/no-compilation constraint persists. Offline generated assets follow the same authoring rules, but do not claim GUI interaction, actual Unity saving or runtime visual acceptance. Temporary work stays on D. No Git publication.

