# UI blank follow-up audit (2026-10-14)

Read-only UI investigation; no Unity launch, compilation, or UI implementation mutation.

## Findings

All mapped UI sources use replacement routes before legacy Spine logic:
- MainSoliderItem.InitRole checks IsMapped then LoadBadNorthCardAsync and returns before InitHeroPortrait/LoadSpine.
- MainSoliderInfoView.InitRoleAsync, MainUnlockSoliderView.InitRoleAsync, and RoundSkillOptionItem.LoadIconPrefabAsync create BadNorthUIPreview and return before old world/Spine animation paths.
- MainLevelView.PlayRoleIdleAnimation calls PrepareWorldPreview and returns before SkeletonAnimation/SkeletonGraphic/Animator fallbacks. Legacy MainUnlockSolider also calls PrepareWorldPreview.

BadNorthUIPreview.Acquire directly calls BattleUnitTint.Apply on the cloned replacement visual before its first Camera.Render. PrepareWorldPreview also directly calls BattleUnitTint.Apply. Therefore the indexed MaterialPropertyBlock texture-loss defect found/fixed in the runtime lane is shared by all replacement UI paths as well as combat; UI does not bypass that defect merely by rendering through a RenderTexture.

Static camera audit: cloned renderers recursively layer31, camera cullingMask1<<31; orthographic camera positioned approximately6.26 units from bounds center, near .01/far20; explicit Camera.Render at12fps; ARGB32 texture with clear alpha0. All active RawImage dimensions are square. No additional UI-specific visibility fault was proven from those sources.

Read actual C:/Users/admin/AppData/Local/Unity/Editor/Editor.log (not sandbox LOCALAPPDATA). Its latest1800-line tail contains replacement source/shader imports but no BadNorth card-load failure, BadNorthUIPreview exception, Camera.Render exception, or shader compilation error. Historical unrelated destroyed-scene exceptions and editor UI repaint stacks do not prove a replacement UI loading failure.

## Evidence boundary

Source proves the shared tint invocation and legacy Spine bypass. Without executing the editor/rendering, it does not prove the post-fix images are visible. No speculative fallback to old art, disabled palette, or additional UI patch was made. User-run fresh playback after the runtime texture-property correction remains necessary.
