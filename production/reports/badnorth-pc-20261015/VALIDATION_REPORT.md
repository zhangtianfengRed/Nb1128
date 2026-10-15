# PC core migration validation

Status: implementation frozen for independent review. No Unity launch, client compilation, commit or push.

## Implemented scope

PC source layer:1043 lossless reconstructed sprites,58 textures,988 meshes,102 canonical clips,23 canonical controllers. True raw Sprite identity resolves every sprite reference; three Windows casefold name collisions use stable source-identity suffixes. Three misleading language Texture aliases are excluded from sprite identity matching. Full raw remains read-only at D:/BadNorth_PC_Extract/raw-export.

Ready-to-load:13 actors203 entries +4 ships24 entries=17 Prefabs/227 actions,71 distinct actor/ship clips (63actor +8ship). Includes Hero_Warhammer_Jump and previously omitted Onehanded_Idle/Death/Throw. Original controller layer ownership preserved; manual preview states expose every action. Actual absent legacyHead/optional hooks are excluded per binding rather than dropping actions. PC PartOffset role variants explicitly preserved despite legacy dictionary-vs-modern array serialization difference.

Five static assembly templates552 SpriteRenderers and23 renderable environment Prefabs105 SpriteRenderers preserve source hierarchy/sibling ordering, with original script sidecars. They are source worktables, not extra animated characters. Hero creator lane supplies typed composition rules, saved portrait + animated example and generation UI; see its separate evidence. Preview scene has19 entries:Priest,17PC actors/ships,generated animated example. Save registration respects loaded scene edits through Undo/in-memory update/dirty flag; unloaded scene catalog is persisted without opening it.

84 non-Priest battle visuals synchronized.6 Priest wrappers byte-identical;66 unmapped wrappers unchanged;156 combat prefab GUIDs and original gameplay node hashes/configs retained. No stat or skill changes.

## Recovered and excluded script channels

37 recipient custom float channels:9 original Archery.aimInterpolator curves +generic cache restored exactly onto BadNorthPcVisualMotion. Original Preview/Battle bow writer consumes its value via parent-space Quaternion.Lerp, preserving existing mirror/vertical direction handling. No duplicate LateUpdate writer. Explicit manual action layer is enabled after restoring source default weights, so original weight0 shipHighlight can be inspected.

9 parry flags are original Shield.ModifyAttack damage/audio semantics and excluded from this game's battle logic.15 attack/Clash entries have null original binary script pointers (4source clips), no available target consumer.4 shipLand entries (2source clips) reference Longship DDA0FD2C but no matching real source field resolved; preserved raw/source-only unknown legacy property, not described as proven AI-only or no-effect. No entire action omitted. Per-channel raw curves and evidence:custom-binding-policy.json +reviewer-custom-binary.json.

Longship portable shader now consumes animated_Offset as small localY lift, _Highlight as source selection color and _Highlight1 as white highlight. Original export is DummyShaderTextExporter; these are functional portable approximations, not originalcompiledshader equivalence. UI layer defaults keep original zero-speed neutral Off behavior before explicit playback.

## Verification

Latest core-validation.json:PASS,5348 external GUID occurrences,5410 local YAML documents,1925 existing metadata GUIDs preserved,166 protected original files,111 pre-existing user materials unchanged,zero duplicate projectGUIDs. Approved changes outside immutable set are exactly Longship shader +BadNorthCharacter/AttackPreview/BattleAnimator and newPC motion component; their separate semantic review is required. Other shaders/runtime remain original. Two unrelated UI font materials with missing font dependencies classified source-only, no character consumer.

Integration read-only:90 mapped/66retained,24visual held arrows,15 transparent queue3000 materials and legacy0/10/21 +Priest authored ordering,566 reachable dependencies/172controller clip references/516binding paths PASS. Historical13material queue-repair evidence is retained unchanged; PC material replacement has separate hashes.

Priest verifier:7×121serialized curve samples,21nodes/2unanimated sockets/65bindings,hand-staff/shoulder/soles/timing/BodyFeel PASS. Priest source art/material/controller/clips and6wrappers match PC-before baseline byte-for-byte;23configJSON unchanged. Generated hero verifier is owned by hero_editor lane.

## Repeatable commands

Python: C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe.

- production/scripts/badnorth-pc-verify.py
- production/scripts/badnorth-integrate-prefabs.py (no--write)
- production/scripts/badnorth-verify-priest.py (Pillow/NumPy supplied by that runtime)
- production/scripts/badnorth-align-material-queues.py (no--write)
- Generated hero/creator validation: use the independent creator-lane report; badnorth-hero-example.py writes generated output and is not a read-only check.

Write/rebuild order documented in Assets/BadNorthReusable/README.md. Never run Priest overwrite generator after manual animation edits. Reports and baseline are evidence, not runtime assets.

## Limits and manual gate

User explicitly forbids launching Unity/compilation, so project rule compilation/console/runtime checks remain unexecuted. Static PASS is not Unity load/import, shader compiler, appearance or gameplay acceptance. Human check in existing Bad North Preview and real battle remains necessary, particularly original renderer approximations, unknown legacyLand channel and shipUI effect scale. No further approval request or automatic Unity launch is introduced.
