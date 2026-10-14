# Skill: code-review

## Purpose

Run independent review for behavior-changing code, workflow docs, or integration logic.

## Read First

- `Docs/gamestudio/review-checklist.md`
- `Docs/Standards/skills/run-validation.md`

## Independence Requirement

- For behavior-changing code, the review lane must be a different agent than the implementation owner.
- The leader should spawn a `code-reviewer` subagent unless child-agent spawning is unavailable.
- If a true independent lane cannot be spawned, the result must be labeled `fallback self-review` and treated as residual risk, not as equivalent to independent review.

## Required Review Shape

- findings first
- ordered by severity
- file or scope references
- missing-test notes
- remaining risks
- reviewer identity
- `independent review` or `fallback self-review`

## Mandatory Checks

- local vs reference-source boundary confusion
- duplicated rules that should stay in `Docs/Standards/`
- missing validation
- unsafe ambiguity in bindings or asset resolution for UI work
- implementation lane and review lane separation

## Output

- prioritized findings
- open questions
- change summary only after findings
