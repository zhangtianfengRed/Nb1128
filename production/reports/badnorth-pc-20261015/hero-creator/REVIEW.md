# Independent Hero Creator review

Reviewer: /root/review_restore, separate from implementation. Static review only; no Unity launch or compilation.

## Findings

- P2 resolved: temporary parts library originally remained active outside PreviewRenderUtility after baking and could render in the user scene. Current Rebuild destroys it immediately after Bake, and construction failures call Clear; InstantiateLibrary validation failure destroys its local object.
- No further blocking finding in the reviewed save/preview/adapter scope. Unity editor execution and GPU bake remain unverified under the user constraint.

## Reviewed behavior

- Saved parts texture imports as uncompressed sRGB with alphaIsTransparency disabled. Each cloned body material receives the persistent texture and is created as an Asset before prefab save. ownedMaterials is then cleared, preventing cleanup from destroying saved assets. Source materials are cloned, not edited.
- Animated and portrait outputs save separately in a unique folder with recipe. Default animation is reset before animated save. Original actions/controller remain shared; portrait is a composed visual prefab, not falsely advertised as native animated portrait.
- Preview utility owns battle/portrait scene objects; close/rebuild cleans preview, texture and transient materials. Playback subscription is removed on disable. User Play-mode creation is disabled.
- Existing loaded preview scene is updated with Undo and marked dirty; it is not overwritten on disk. Unloaded preview registration changes the serialized prefab list. Generated animated prefabs are registered, composition worktables excluded.
- BadNorthPcVisualMotion retains aimInterpolator and computes identity-to-target Quaternion.Lerp. Existing battle/attack helpers invoke it only for a BowAimer/Archer with that component. Other families retain the previous branch; Priest has neither relevant node nor new component. Original world-space up semantics are adapted to existing project camera/mirror handling rather than claimed pixel-identical.
- BadNorthCharacter.Play restores source layer weights before explicitly enabling the requested layer. Independent controller audit resolves all 227 action/state/layer/clip references; ship Highlight can therefore play despite source default weight zero.
- HeroCompose alpha-over blend is paired with RGB unpremultiplication before persisting part lookup. Current project color space is Gamma. Source lookup/SDF body animation remains separate from portrait raster composition.

Protected-file evidence: reviewer-final-protection.json, 185 unchanged, including final Priest and 111 existing material edits. Shared helper changes are intentional reviewed scope, not described as byte-unchanged.

Final follow-up: fixed cached framing and play-mode Tick guard inspected; no additional finding.
