# Display regression — independent diagnosis and review

Date: 2026-10-14. Reviewer: `/root/review_integration` (independent review, no implementation ownership). Final changed game source: `Client/Assets/BadNorthReusable/Runtime/BattleUnitTint.cs` only. No Unity launch or client compilation was performed.

## Finding and resolution

**P1 — the common tint path replaced SpriteRenderer texture bindings with an indexed material property block. Resolved in source; runtime recovery is not yet verified.**

The previous `ApplyEffect` called indexed `GetPropertyBlock(properties, i)` and `SetPropertyBlock(properties, i)` for SpriteRenderer as well as MeshRenderer. These overloads select a material-level block, rather than the SpriteRenderer renderer-level block containing its sprite texture. Unity's version-matched documentation explicitly states: “only the per-Material block is used” when both block scopes exist. See [Unity 2022.3 Renderer.SetPropertyBlock](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Renderer.SetPropertyBlock.html). This is replacement precedence, not merging of independent property names.

All 13 `Characters/*/Prefabs/*_Body.mat` materials have `_MainTex: {fileID: 0}`. They intentionally rely on the SpriteRenderer supplying the current animated sprite to the `[PerRendererData] _MainTex` property. The shared ColoredCharacter shader decodes red/green channels of that sprite into a parts palette; an incorrect texture therefore also corrupts alpha decoding. Both the battle path and the UI preview call the same BattleUnitTint method, so this is a common rendering failure independent of their animation/display entry points.

Read-only pixel evidence from the actual PNGs, inspected with System.Drawing:

- Actual `Swordsman0001.png` encoded pixel `(67,44)` is RGBA `(65,218,0,255)`. With the English body offset `(0,128)`, its parts lookup lies near `(32.63,237.43)`; the four relevant palette texels `(32/33,236/237)` all have alpha 255. This is valid opaque decoded sprite data.
- Missing sprite input falls back to shader white `(1,1,1,1)`. The same material then looks up palette coordinate `(128,256)` in `PartTex_Median_BlurAlpha.png` (512×256, bilinear, Clamp U/V). All four clamped contributing texels have alpha 0, so SdfCoverage is zero and `clip(alpha - .01)` discards the body.
- This exact all-zero fallback applies to the nine body materials whose Y offset is 128. Other palette offsets differ: Viking_Sword and Viking_Twohanded yield neighbor alpha `0,255,0,0`; Viking_Berserker and Viking_SwordShield yield `0,255,0,255`. Their fallback is also invalid sprite decoding, but the evidence does **not** justify claiming all 13 materials produce alpha zero at the same fallback coordinate. Missing/garbled body rendering is the supported general conclusion.

Final source rereview: SpriteRenderer now uses the nonindexed `GetPropertyBlock` / `SetPropertyBlock` pair, adds only tint fields, and explicitly clears the obsolete indexed slot-0 block with `SetPropertyBlock(null, 0)` for surviving pooled/reloaded instances. It does not pin `_MainTex` to a static texture. MeshRenderer/Spine paths retain their indexed overrides for multiple atlas pages. Shared material defaults, shaders, skills, stats, prefab mapping and projectile behavior remain unchanged.

## Original Spine hypothesis and UI review

The mapped battle prefabs already contain the BadNorth Animator/BadNorthCharacter path and no old Spine visual. BaseAnimator dispatches to the native adapter; mapped cards dispatch to BadNorthUIPreview before the legacy SkeletonGraphic path; detail/unlock/recruit inspect the BadNorth visual and render it through RawImage. Thus active replacement presentation does not require Spine to display this asset set. Unmapped units still use their original Spine path. No additional blocking route, prefab transform, native binding or UI camera issue was identified in this review; this is static inspection, not a rendered scene assertion.

## Checks and evidence limits

- Final resource verifier executed independently and passed: 480 reachable resources, 140 controller clip references, 286 binding paths; 84 mapped prefabs (24 held-arrow visuals / 60 without), 72 retained prefabs, 156 GUIDs, preserved wrapper/config hashes and closed local fileIDs.
- Final sprite branch reviewed for nonindexed read/write, old indexed-block removal and absence of static SetTexture assignment. The previous static integration review missed this renderer/property-block contract; its reference/brace checks did not establish visibility.
- The literal real log `C:/Users/admin/AppData/Local/Unity/Editor/Editor.log` exists. Read-only inspection finds BadNorth runtime/shader import entries. A sandbox-expanded LOCALAPPDATA path is not evidence that the real log is absent. Existing import/log evidence does not establish that this new fix was rendered or that visible recovery occurred.
- No compiler, Unity launch, PlayMode interaction, screenshot or GPU pixel verification was performed. The correction is supported by API precedence, shader/data analysis and source inspection. Actual character visibility in both battle and UI remains a user editor gate; report it as pending until observed.

## Disposition

Independent static rereview PASS for the narrow rendering fix; no remaining actionable P0–P3 in the changed source. Do not claim the user's visual symptom is fully verified resolved. User editor validation must cover mapped blue/red units and animated bodies, UI card/detail/unlock/recruit display, sprite changes during movement/attack, and retained Spine atlas tint/buff restoration.
