# Workflow

Current stage: Production. Existing Unity 2022.3 project, gameplay/config/prefab and asset pipelines are already established. This task is a visual resource migration and animation integration, not a gameplay redesign.

1. Freeze before-state and assign separate implementation/review owners.
2. Obtain official 3.6 C# runtime, isolate names and implement renderer/browser.
3. Import source data and generate 151 definitions without triggering Unity.
4. Map all 26 existing soldier families to new visual roles and update team/level wrappers while retaining business roots and addresses.
5. Bridge authored animations to existing animation/gameplay events, with pooled lifecycle and UI previews.
6. Independent static review and deterministic data/reference checks. No compilation or Unity launch under the user's explicit instruction.
7. Deliver editor menu, mapping reference and pending manual verification steps.
