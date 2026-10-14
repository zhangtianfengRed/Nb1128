# Battle-only visibility — independent review

Reviewer: `/root/review_integration`, independent review with no implementation ownership. Date: 2026-10-14. The user confirmed UI visibility after the earlier property-block fix, but battle remained blank. No Unity launch or compilation was performed.

## Findings resolved in this iteration

1. **P1 — native character render queues precede the actual board despite the unit SortingGroup.** Source body materials explicitly set queue 2040; Billboard equipment sets 2050, Palette equipment sets 2061. These explicit material queues override the shader Queue tag. The original Spine main pass uses Transparent / ZWrite Off. The active `FightScenes/Map/bg` SpriteRenderer references `Resources/Material/2to3.mat` (GUID `5ab6e0ff327843f7a3a42b1754c231bf`), which uses built-in Standard shader fileID 46, custom queue 3000, Mode 3, ZWrite 0. Its sorting order is -10 and its local Z is 0. Thus this is not the inactive alternative bg using default Sprites material.

   Main Camera is at Z -10 facing +Z. Roles spawn from the actual cell layout points (`BaseLivingCenter.AddRole` → `FightBgItemData.GetPoint`); the scene cells/points and native body include positive Z offsets. The lower-queue native character renders before the board, and the board can subsequently pass the depth test and cover it. SortingGroup Y order cannot pull an opaque-queue draw after a later transparent queue. Isolated UI preview cameras have no board, explaining the changed symptom without repeating the earlier texture diagnosis. This is evidence for a concrete render configuration defect, not proof of every runtime cause of missing units.

2. **P2 — normalizing all materials to queue 3000 must preserve part order.** All native renderer sorting orders originally equal zero; prior body/equipment queues supplied relative ordering. Moving them to the same queue without local sorting ranks loses the authored body/equipment ordering. Requested generator ranks based on previous relative queues (body 0 / Billboard 10 / Palette 21, including held arrows) within the existing body SortingGroup. Resolved and independently rereviewed: the generator assigns local ranks 0/10/21 from recorded original material queues only within the native visual subtree, including held arrows. Original root/body/wrapper renderer orders remain outside this rewrite.

## Independent factual checks

- Main Camera mask 8147 includes both Default (0) and Map (8). Generated visual children use Default; retained legacy Spine children also use Default. A blanket layer exclusion does not follow from current scene data.
- Active board material and renderer were resolved from their exact GUIDs, not inferred from a screenshot or similarly named inactive bg.
- Runtime initialization already detects Animator when no Spine is present and routes through BadNorthBattleAnimator. No additional actionable spawn/animation binding issue was identified in this inspection.
- Official version-matched rendering rules: [Unity 2022.3 Built-in rendering order](https://docs.unity3d.com/2022.3/Documentation/Manual/built-in-rendering-order.html) and [Sorting Groups](https://docs.unity3d.com/2022.3/Documentation/Manual/class-SortingGroup.html). Render queues are distinct ordered groups; internal SortingGroup order is controlled by child sorting settings, not individual child camera distance.

## Final disposition

Independent static rereview PASS after material/generator freeze; no outstanding actionable P0–P3. The final ColoredCharacter shader uses Transparent / ZWrite Off and preserves SDF clip and default depth testing. Exactly 13 directly referenced materials (11 bodies, Billboard and Palette) now use custom queue 3000, so material overrides agree with the shader and board. All native body/equipment/held-arrow renderers retain local ranks 0/10/21 within their existing unit SortingGroup. The source material changes consist only of their queue scalar, independently checked by restoring the previous scalar and comparing recorded hashes and unchanged meta hashes. Generator scope preserves wrapper nodes, colliders, gameplay points, config and loading GUIDs; unreferenced character materials remain untouched. No ZTest Always, map/material alteration, camera culling change, or gameplay coordinate workaround is needed for the identified mismatch.

Runtime/visual gates remain open: preparation and actual combat, multiple maps, both teams, movement/attack/death/pool reuse, body/equipment layering, crossing units and castles, and UI retention. Static checks cannot establish visible recovery.


## Independently executed final checks

- Read the actual material-reference closure and generator rank policy, including inactive held arrows, active native sprites/meshes, excluded Decal shadows and preserved original wrapper shadow.
- Executed `production/scripts/badnorth-align-material-queues.py` in its read-only default mode: exit 0; 13 directly referenced materials match the repair manifest, exact minimal scalar reconstruction and meta hashes.
- Executed `production/scripts/badnorth-integrate-prefabs.py` in its read-only default mode: PASS for 13 queue-3000 / ZWrite-Off materials and local ranks 0/10/21; PASS 480 reachable resources, 140 controller clip references, 286 binding paths, 84 mapped prefabs (24 held arrows / 60 without), 72 retained prefabs, 156 GUIDs and preserved wrappers/config.
- No runtime or camera setting change was introduced by these verifiers. The user-confirmed UI recovery belongs to the earlier property-block correction; this battle sorting correction has not yet received a new user-rendered confirmation.

Shared Billboard/Palette materials are also consumed by source preview/environment assets; normalizing these shared queues may change their relative ordering against unrelated opaque geometry. This follows the current project 2D combat pipeline and does not modify textures or materials per frame. The formal standalone BadNorthPreview scene and UI framing/equipment overlap remain visual gates, especially shield/bow/spear layering after the depth-write change. No unsupported assertion of complete visual recovery is made.
