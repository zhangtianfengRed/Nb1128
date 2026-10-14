# Unlocked Character Fragment Pool Validation Report

## Validation Scope

Runtime reward eligibility across `PlayerMgr`, `PropMgr`, `ShopMgr`, and `FightStatisticsMgr`, including saved random shop/daily entries and the milestone direct-grant exception.

## Checks Executed

1. Static entrypoint audit:
   - shared API present in Player, Prop, Shop, and Fight paths;
   - no Prop iteration over all `soliderRefs` for random packages;
   - no Shop all-fragment random helper;
   - no battle fallback from fragment item ids to `typeAndLvDic` unit type keys.
2. Configuration audit of `tb_level_ref.json`:
   - 15 milestone rows found after assigning 唐刀队、虎豹骑、秦王破阵 to 青铜2、青铜1、白银2;
   - all 15 have `passRewardItemId == unlockFragmentId` and `passRewardNum >= 5`.
3. Structural checks:
   - brace counts balanced in all changed runtime/test files;
   - all random paths call `GetUnlockedCharacterFragmentIdArray()`;
   - milestone `passRewardItemId` / `passRewardNum` direct settlement remains present.
4. Compilation:
   - the open Unity editor initially reported two errors in the new NUnit assertions; both were fixed;
   - the final full `Assembly-CSharp` runtime and `Assembly-CSharp-Editor` source sets were compiled directly with Unity 2022.3.52f1c1's current Bee response files and Roslyn compiler;
   - both compilations returned exit code 0 with no C# errors; only pre-existing warnings in unrelated files;
   - the open Unity editor then completed its own final Tundra rebuild successfully and reloaded both assemblies.
5. Added targeted EditMode fixture `UnlockedCharacterFragmentPoolTests` with four tests:
   - unlocked-only, item-id, deduplication, and sorting behavior;
   - empty pool has no fallback;
   - all runtime entrypoints reject legacy fallback patterns;
   - milestone direct grant remains an explicit exception.
6. Unity Test Runner execution in the already-open Unity 2022.3.52f1c1 editor:
   - `UnlockedCharacterFragmentPoolTests`: 4 passed, 0 failed, 0 skipped, 0 inconclusive;
   - each of the four listed tests reported `Passed`.

## Result

Static validation, Unity compilation, and the targeted EditMode fixture all passed. The implementation satisfies the confirmed rule: random character-fragment sources only use currently unlocked characters, while milestone direct grants can still introduce the next character.

Independent review by `/root/review_unlocked_fragment_pool` finished with `PASS` and no P0-P3 findings after verifying the 4/4 Test Runner evidence, legacy-fallback scans, milestone configuration, and corrected state comments.

## Not Covered

- No live account save, shop UI, daily claim, package-opening animation, or full battle settlement was exercised.
- No platform build or device run was performed.

## Known Risks

- If runtime initialization is corrupted and no character data is available, random fragment rewards/slots are omitted rather than granting an unauthorized fragment. This is intentional fail-closed behavior and emits a warning.
- A previously persisted random locked-character shop/daily entry is rerolled from the current unlocked pool; if that pool is empty, the entry is removed.
- Random reward distribution changes because later locked characters no longer dilute the pool; this is the requested behavior but remains a balance/experience change.

## Human Gates

- Confirm on an old account that already-unlocked characters remain unlocked.
- Confirm a milestone first-clear still grants the configured five fragments and unlocks the target character.
- Confirm battle, item package, shop, and daily reward samples never show a locked-character fragment.
- Product/balance owner should accept the resulting distribution change.

## Implementation Summary

- Added one authoritative, deterministic fragment-item-id pool based on runtime character unlock state.
- Routed both Prop unpack implementations, both shop/daily rules, and battle drops through that pool.
- Removed every discovered full-pool and unit-type fallback.
- Added repair for persisted random shop/daily entries that violate the new rule.
- Preserved milestone direct grants, old-save backfill, and existing character levels without migration or relock.
