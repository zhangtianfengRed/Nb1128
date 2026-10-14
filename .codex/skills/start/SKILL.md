# Skill: start

## Purpose

Primary local entrypoint for `gamestudio` work in `numberBattle`.

## Use When

- a new request arrives and the correct workflow is not yet chosen
- the task may need interview, stage detection, performance routing, review, or closeout

## Read First

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/studio/workflows/start-task.md`
3. `production/session-state/active.md`

## Routing Rules

- Broad or ambiguous request -> `deep-interview`
- Explicit performance / GC / leak / mini-game / resource optimization request -> `performance-optimization`
- Existing project / existing code change -> `project-stage-detect`
- Explicit design-review request -> `design-review`
- Explicit code-review request -> `code-review`

## Delegation Gate

- If the task changes behavior and touches 2 or more files, do not keep all coding in the leader lane.
- Spawn an implementation lane before editing when the task is multi-file, multi-discipline, or specialist-heavy.
- Spawn an independent `code-reviewer` lane for behavior-changing code before declaring review complete.
- Only keep coding in the leader lane for a truly small patch that does not justify a specialist handoff.

## Required Output

- chosen workflow
- governing standards
- current lane owner
- next action
