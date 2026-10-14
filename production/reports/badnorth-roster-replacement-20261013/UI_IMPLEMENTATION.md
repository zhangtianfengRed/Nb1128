# Bad North UI integration

Owner: /root/implement_ui. Implementation frozen for independent review.

- Hero roster cards bypass old SkeletonGraphic only for mapped IDs 1001–1004, 1009–1010, 1017–1024. Existing 12 role types retain the existing Spine route.
- Detail, unlock celebration, and round recruit use the actual embedded BadNorthCharacter visual, rendered by a shared per-address ARGB32 256×256 stage into a square RawImage. Canvas Mask/RectMask2D remain supported and graphics do not intercept clicks.
- Native PreparePreview initializes idle (including frozen Onehanded walk-first-frame), with unscaled Animator time and combat adapter disabled; BattleUnitTint applies the canonical Blue/Red palette. No gameplay owner/component or damage callback is instantiated into a stage.
- Main formation and legacy unlock retain their world display route and now use the native idle helper, unified blue tint, and uniform xyz scaling for mapped mesh assets.
- Stage cameras render explicitly at at most 12 fps, share by exact resource address, use isolated layer 31 at distant positions, and release camera/stage/RenderTexture on last observer hide. Free stage slots are reused without wrap collisions. RawImage square dimensions preserve source aspect; parent legacy 150/200/300x scale is compensated.
- Async card/detail lifecycle tokens reject hidden/rebound results. Detail destroys cached replacement preview on Hide so reopening after battle reacquires an authoritative resource rather than depending on an unloaded prefab reference. Existing upgrade effect uses the legacy roleRoot mount for replacement preview.

## Static evidence

Checked all six edited UI files for balanced braces; all four active Canvas presentation routes call BadNorthUIPreview.Create; source contracts verify alpha format/transparent clear, disabled camera automatic rendering, 12 fps cap, unscaled native idle, disabled combat adapters, and paired cleanup. Exact pre-edit files retained in baseline-ui; UI_DIFF.patch records minimal edited-script changes. No skill/stat/config changes in this lane.

## Not executed / manual gates

Per explicit user request, no Unity launch, client compilation, PlayMode, AssetBundle build, or rendered screenshot validation was performed. User must validate card composition, scroll masking, details ally/enemy tint, unlock placement/entrance, recruit while paused, main formation depth/scaling, repeated UI hide/show and battle exit. Mobile GPU cost of animated RenderTexture previews remains a device profiling gate (one stage per simultaneously visible resource address, 12 fps; 256² + depth each).
