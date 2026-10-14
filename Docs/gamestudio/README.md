# Gamestudio

`gamestudio` is the local workflow system for `numberBattle` in Codex App.

## Source Of Truth

- `Docs/Standards/` remains the formal source of process, validation, and project rules.
- `gamestudio` adds orchestration, roles, review structure, and process memory.

## Main Directories

- `.codex/prompts/`: local role prompts for leads, specialists, and reviewers
- `.codex/skills/`: workflow entrypoints such as `start`, `performance-optimization`, and `code-review`
- `production/`: human-readable session state, reports, templates, and retros
- `.gamestudio/`: machine-oriented plans, interviews, reviews, and logs
- `Docs/gamestudio/`: local workflow docs, source mapping, and review checklist
