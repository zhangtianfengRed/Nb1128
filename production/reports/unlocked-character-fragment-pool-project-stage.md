# Project Stage Report

## Detected Stage

Production.

## Evidence

- The affected battle settlement, shop refresh, item unpacking, level progression, and persisted player state are existing shipped runtime systems.
- The request changes live reward eligibility semantics rather than introducing a new prototype module.
- Existing accounts and milestone backfill behavior must remain compatible.

## Stage-Specific Risks

- Different reward sources currently construct different fragment pools.
- Empty-pool fallbacks can silently reintroduce locked-character fragments.
- Existing unlocked characters must never be relocked.
- Level milestone direct grants must remain capable of unlocking the next character.
- Old-save backfill based on `PassLevelId` must continue to work.

## Recommended Workflow

Use the existing-system modification workflow, followed by targeted EditMode coverage, Unity compilation/Console validation, and independent code review.
