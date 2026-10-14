# numberBattle Agent Entry

This file is the lightweight `gamestudio` routing entry for agents working in `numberBattle`.

## Read Order

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/process-rules.md`
3. `Docs/Standards/rules/project-business-rules.md`
4. `Docs/Standards/studio/workflows/start-task.md`
5. `production/session-state/active.md` when the task is already in progress

## Gamestudio Entry Points

- Default workflow entry: `.codex/skills/start/SKILL.md`
- Broad or ambiguous request: `.codex/skills/deep-interview/SKILL.md`
- Performance / GC / leak / mini-game / resource optimization: `.codex/skills/performance-optimization/SKILL.md`
- Static hotspot triage: `.codex/skills/hotpath-search/SKILL.md`
- Independent review and closeout: `.codex/skills/code-review/SKILL.md`, `.codex/skills/task-close/SKILL.md`, `.codex/skills/promote-standard/SKILL.md`

## Delegation Rules

- The main agent is the leader and coordinator by default, not the default implementer for non-trivial work.
- If a behavior-changing task touches 2 or more files, 2 or more disciplines, or requires both validation and review, spawn at least:
  - one implementation lane
  - one independent review lane
- If a performance task is not trivial, spawn at least one specialist lane before coding and keep review independent.
- The main agent may code directly only for a truly small patch:
  - one file
  - no architecture, asset, build, or pipeline change
  - no separate specialist lane needed
- `code-review` must be performed by a different subagent than the implementation owner. If subagent spawning is unavailable, label the result as fallback self-review and keep it as an explicit residual risk.
- Update `production/session-state/active.md` when lane ownership changes.

## Notes

- `Docs/Standards` remains the formal source of process, validation, and project rules.
- `.codex/` provides execution routing, role prompts, and workflow skills.
- `Docs/gamestudio/` documents local workflow boundaries and review expectations.
- `production/` and `.gamestudio/` store active task state, plans, reviews, and retros.
- Existing feature-specific documents under `Docs/` remain the source of truth for feature intent and business decisions.
