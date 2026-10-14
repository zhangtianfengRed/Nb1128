# Unlocked Character Fragment Pool Task

## Goal

Unify every random character-fragment source so it can only produce fragments for characters whose runtime character level is already unlocked. Keep level-milestone `unlockFragmentId` / `passRewardItemId` grants as the sole direct-grant exception that can unlock a new character.

## Success Criteria

- Battle settlement, both item-package paths, shop refresh, and daily rewards use one eligibility source.
- Random sources never fall back to all configured units or to unit type ids when the eligible pool is empty.
- Saved random shop/daily entries that target a currently locked character are repaired before use.
- Existing unlocked characters remain unlocked; no `SoliderLvList` migration or downgrade is introduced.
- Milestone direct grants and old-save milestone backfill remain unchanged.

## Scope

- `PlayerMgr`: authoritative unlocked-character fragment pool.
- `PropMgr`: legacy and collected-gain unpack paths for unpack types 1 and 2.
- `ShopMgr`: shop and daily-reward generation plus saved-entry repair.
- `FightStatisticsMgr`: ordinary random battle fragments.
- Targeted Editor regression tests.

## Non-goals

- Changing unlock costs, milestone levels, fragment quantities, or character levels.
- Relocking or compensating existing accounts.
- Changing explicitly configured, non-random item grants.
- Changing UI presentation or reward animation.

## Risks And Mitigations

- Empty pool: skip the random fragment grant/slot and log a warning; never broaden eligibility.
- Identifier mismatch: the pool is built from `MainSoliderItemData.itemId`, not `soliderType` or battle unit-type dictionaries.
- Initialization/save compatibility: persisted random shop and daily entries are validated against the same authoritative pool; invalid entries cannot remain claimable.
- Milestone unlock regression: `LevelMgr` and the settlement `passRewardItemId` direct path are intentionally untouched and covered by a source/config assertion.

## Minimum Regression Plan

- Verify locked, invalid, duplicate, and unlocked entries in the pool builder.
- Verify an all-locked input returns an empty pool.
- Scan all four runtime modules for the shared API and forbidden legacy fallback patterns.
- Confirm every configured milestone maps `passRewardItemId == unlockFragmentId` with a positive unlock quantity.
- Compile project scripts and run the targeted EditMode fixture when the active Unity editor is available.

