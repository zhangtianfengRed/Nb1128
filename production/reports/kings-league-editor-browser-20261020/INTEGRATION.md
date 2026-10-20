# Battle and UI integration

Implementation owner: `/root/unity_integration`. Independent review owner: `/root/viewer_review`.

## Scope and result

- Replaced all 26 active soldier types (1001–1026), all 156 blue/red/level prefab addresses, with 26 distinct Kings League HD characters.
- Preserved original root/body/attPoint/hitPoint/hpPoint/shadow, physical components, local transforms, loading GUIDs, and business wrapper documents. Only body visual children are rewired. The generator compares a canonical SHA256 of those preserved documents before every write or verification.
- Kept unit/skill/config/workbook values unchanged. Infantry/ranged/caster/healer behavior still belongs to the existing battle and skill code. Cavalry/artillery retain their original gameplay while using available new-library character appearances.
- Sources: `Client/Assets/KingsLeague/Roster`. All browser assets remain independently available in `Client/Assets/KingsLeague/Library`.

## Animation integration

`KingsLeagueBattleAnimator` uses actual parsed Spine 3.6 animation data and durations. It resolves idle/run/defeated/knockback and skill aliases against real names. Charged attacks use cast/charge → release/shoot → backswing. A single authored melee attack stays a single action.

`BaseAnimator` selects the new bridge first and scales each complete authored attack sequence to the existing configured attack interval. Damage/projectiles remain solely in the existing `Attack_Enter` → `OnStartAttack` callback. The bridge marks the callback consumed before invoking it; cancellation increments a revision so callback-driven death, skill changes or pool reuse cannot resume the previous attack. Hide/disable/revive clear pending callbacks.

Authored contact markers (`hit`, `Attack_Enter`, `shoot`, `release`, `strike`, `damage`, `blade`, `jab`) take priority. When absent, charged actions release just after the release-phase boundary; a single melee clip uses its midpoint. `idle`, `running_dust`, `clear_particle`, and generic `attack` cues never deal damage. In particular, warrior_infernal contains generic `attack` cues at frame zero and near its ending; these are deliberately excluded from contact events to prevent an immediate duplicate/early hit. These explicit fallback timings require visual acceptance in the editor.

Projectile origins first follow the replacement's authored arrow/weapon/hand bone, transformed through the renderer's actual normalization; visible front/upper mesh bounds are the fallback, followed by the preserved old attPoint. The release pose is selected before invoking the gameplay callback so synchronous projectiles see the released hand position. Body facing and effect colors route to the new model. Existing actual-heal logic calls the new recovery presentation only after HP changes, preserving skill cooldowns and HP ownership.

The initial 1020 candidate `kuregon` failed the real-binary locomotion check (no run action). It was replaced with `bandit_chief`, whose attack/idle/run/defeated/knockback clips are all present. `animation-contract.json` records every final mapping, actual phase name, duration, event, selected impact timestamp and preserved gameplay parameters.

## UI paths

The existing shared preview entry now recognizes Kings League characters, covering the soldier card grid, details, unlock, home lineup and round recruitment. It instantiates only the visual component hierarchy into the shared RenderTexture stage. The new visual runs unscaled idle animation while its combat bridge is disabled. Existing Canvas masking, shared-stage reference counting, card framing and release behavior are retained.

## Offline checks performed

- `kings-league-integrate.py --write`, followed by read-only `kings-league-integrate.py`: PASS.
- 156 preserved-wrapper SHA256 comparisons and exact original prefab metadata comparisons: PASS.
- Local YAML fileID uniqueness/reference closure: PASS for all generated wrappers.
- Real independent HD binary metadata: all 26 mappings have attack/release, idle, run, death and hit actions; no idle fallback is accepted as an attack.
- Full sequence speed/interval arithmetic at .1, .5, 1, 2 and 4 seconds per role: PASS.
- Python source AST parse: PASS.

No Unity, C# compiler, asset refresh/import, build or Play Mode was invoked. Compiler/console, live rendered facing, visual phase/contact alignment, team tint, skill effects, pooling and gameplay acceptance remain editor/manual gates. Independent review is recorded separately.

## Reproduction

Run `production/scripts/kings-league-integrate.py` with the bundled Python for read-only verification. Add `--write` only when intentionally regenerating the authorized visual migration. `integration-scope-before.zip/json` preserves the 160 original modified files; `integration-before.zip` also preserves prefab metadata. These are historical pre-migration snapshots and are never overwritten by regeneration.
