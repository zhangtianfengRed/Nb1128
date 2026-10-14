# Skill: task-close

## Purpose

Close a task only after validation, review, retrospective, and standards-promotion review are complete.

## Required Sequence

1. confirm implementation scope
2. run `gate-check`
3. if behavior changed, confirm an independent review lane ran `code-review`
4. run `retrospective`
5. run `promote-standard`
6. summarize remaining risks and next actions

## Must Not

- close before review if code changed
- treat self-review as equivalent to independent review
- close before promotion review
- claim a gate passed without evidence

## Review Gate

- For behavior-changing code, `task-close` is blocked until `code-review` has been performed by a different lane than the implementation owner.
- If a fallback self-review was unavoidable, record it explicitly as residual risk in the closeout.

## Output

- validation summary
- review summary
- retrospective summary
- promotion result
- residual risks
