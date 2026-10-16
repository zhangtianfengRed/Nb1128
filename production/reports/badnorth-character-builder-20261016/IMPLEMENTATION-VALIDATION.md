# Implementation validation — 2026-10-16

## Delivered

- `Editor/BadNorthHeroCreator.cs`: full battle-body window, 13 native roles, supported PartTex composition, 15 real equipment options, real color targets, action preview, independent save and v1/v2 load. No portrait creation/UI.
- `Editor/CharacterEquipmentCatalog.json`: 12 original LevelMesh/LevelSprite choices plus 3 compatible Viking native variants. Original assets already imported; no user texture settings changed.
- `GeneratedHeroes/MyHero_Repaired`: independent sword/shield soft-helmet normal-tier prefab, CPU lookup, body material and v2 recipe; root normalized and default Idle sampled as Editor Save does. Original MyHero retained.
- Existing BadNorthPreview appended repaired GUID 305f0d77d6b6786bb474c3061f7bf172 exactly once, preserving preceding entries.
- GeneratedHeroes README documents actual fields, support matrix and runtime validation limits.

## Checks

Read-only command from D:/Nb:

`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe production/scripts/badnorth-verify-character-builder.py`

Result PASS_OFFLINE: 41 protected user files unchanged, 15 equipment options, 12 native level options, prefab/material refs resolved, repaired lookup matches fixture, Preview registration exactly once, four rendered Idle frames each contain body and shield.

Offline visualization uses saved body Sprite keys, PNG lookup, shield mesh vertices/UV/indices and prefab world transforms. `repaired-full-idle.png` and `.gif`; body pixels 10131/10375/10602/9983, shield triangle pixels >5400 in each. This is approximate threshold SDF with no Unity derivative AA or shadow, not a runtime screenshot.

CPU fixture generator: `badnorth-character-repaired.py` (writes new repaired folder and fixtures); visualization generator: `badnorth-character-preview.py` (writes report images only). Do not confuse generation scripts with the read-only verification command.

## Explicit limits

No Unity launch, compile, window execution, Save/Load click-through or runtime integration performed. Core body source sprites and controllers remain shared references, as with normal Unity prefab assets; output no longer depends on EditorWindow transient objects. No numeric gameplay/skill assignment. Independent review is in REVIEW.md and reviewer acceptance JSON; follow that review for remaining findings.
