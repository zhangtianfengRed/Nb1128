# numberBattle Workflow Entry

Use the shared standards in `Docs/Standards` and the local `gamestudio` execution layer in `.codex`.

## Read Order

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/process-rules.md`
3. `Docs/Standards/rules/project-business-rules.md`
4. `Docs/Standards/studio/workflows/start-task.md`
5. `production/session-state/active.md` when continuing existing work

## Specialized Routes

- For performance, GC, memory, leak, package-size, or mini-game optimization work, use `.codex/skills/performance-optimization/SKILL.md`.
- For static hotspot triage, use `.codex/skills/hotpath-search/SKILL.md`.

## Notes

- Prefer `.codex/skills/start/SKILL.md` as the default workflow entrypoint.
- Record active progress in `production/session-state/active.md`.
- Record validation and review outputs through the local `gamestudio` closeout flow.
