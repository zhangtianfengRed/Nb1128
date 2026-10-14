# Gamestudio Review Checklist

Use this checklist for document review, workflow review, and implementation review.

## Boundary Checks

- Does the document clearly separate upstream inspiration from local implementation?
- Does it avoid implying that an external template is installed here?
- Does it avoid implying that another project repository is the current local capability?
- Does it avoid implying that a tool exists locally when it has not been verified?
- Does it reference `Docs/Standards/` or `Docs/AgentSkills/` instead of duplicating rules when applicable?

## Workflow Checks

- Does the prompt or skill state its local role and output?
- Does it identify stop conditions for ambiguity and missing prerequisites?
- Does it define when user confirmation or human review is required?
- Does it specify the local validation path?

## Delegation Checks

- For non-trivial code work, was implementation assigned to an execution lane instead of being fully absorbed by the leader?
- For behavior-changing code, was review performed by a different lane than implementation?
- If self-review was unavoidable, was it labeled `fallback self-review` and called out as residual risk?

## Performance Checks

- Does the performance task define a baseline before recommending optimization?
- Does it separate hotspot candidates from profiler-confirmed bottlenecks?
- Does it explicitly cover memory, GC, leak risk, asset import rules, and mini-game constraints when relevant?
- Does it avoid claiming package-size, memory, or frame-time improvements without evidence?
- Does it point to the correct local build tool, optimizer, or memory-monitoring source?

## Role Checks

- Does the role stay inside its ownership boundary?
- Does it name its escalation target for design, technical, or product conflicts?
- Does it avoid silently taking over another discipline's decisions?

## Review Output Checks

- Are findings specific, actionable, and evidence-based?
- Are remaining risks and missing tests explicit?
- Is any learning candidate routed through the local promotion flow?
