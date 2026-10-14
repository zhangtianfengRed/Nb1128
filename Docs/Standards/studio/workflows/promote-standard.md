
# Workflow: Promote Standard

## Purpose

Convert repeatable implementation knowledge into a durable repository standard after delivery.

## When To Use

- after fixing a bug
- after implementing a feature
- after completing a refactor that exposed a reusable pattern
- when repeated review comments indicate a missing rule, checklist, or template

## Decision Rule

### Promote to project-level standard

Write into:

- `Docs/Standards/project/`

Use project-level standards when the rule depends on:

- this game's architecture or data format
- this game's puzzle or combat rules
- this game's content pipeline
- this project's tooling or release constraints

### Promote to common workflow or process standard

Update:

- `Docs/Standards/pipeline/`
- `Docs/Standards/skills/`
- `Docs/Standards/studio/`
- `Docs/Standards/rules/`

Use this path when the rule is reusable across the whole repository or changes the shared development workflow.

## Required Steps

1. Summarize what changed and what was learned.
2. Decide whether the learning is project-specific or repository-wide.
3. If project-specific, add or update a document under `Docs/Standards/project/`.
4. If repository-wide, update the appropriate file under `Docs/Standards/`.
5. If neither is needed, state why no standard update was required.
6. Mention the standardization result in the final delivery report.

## Output Requirement

The delivery should explicitly state one of:

- project-level standard created or updated
- repository standard created or updated
- no standard change needed, with reason

## Template

Project-level documents should use:

- `Docs/Standards/studio/templates/PROJECT_STANDARD.md`

## Rules

- Do not close a bug-fix or feature task without performing this review.
- Prefer updating an existing standard over creating near-duplicate documents.
- If a repository-wide rule would conflict with an existing core standard, stop and update the correct source rather than creating a side document.
