# Performance Baseline

## Task

- Summary: 战斗退出后再次打开兵种详情，真机上多个 UI Sprite 区域显示为白色。
- Scope: 兵种详情 UI 资源、战斗资源清理、Addressables/AssetBundle 引用与缓存生命周期。

## Target Platform

- Platform: 抖音小游戏真机（依据上一任务上下文与截图形态的工作假设；最终渠道需由真机回归确认）
- Device tier: 用户提供的实际设备，具体型号未知
- Build target: 小游戏/WebGL 派生目标，具体 Jenkins 构建参数待确认

## Baseline Metrics

- FPS / frame time: 本缺陷不涉及帧率，未测
- Total memory: 未提供 capture
- Mono memory: 未提供 capture
- GC alloc / frame: 未提供 capture
- Scene-load or transition peak: 未提供 capture；故障发生在战斗退出后的资源生命周期边界
- Package / first-package: 非本次目标，未测

## Baseline Complaint

- 首次进入兵种详情可正常显示。
- 进入战斗，以任意方式结束并退出后，再次打开兵种详情即出现异常。
- 截图中兵种角色与文字仍能显示，但大面积背景、信息面板、按钮和部分图标呈纯白，符合 Sprite/Texture 依赖失效或被销毁后的表现。

## Suspected Hotspots

- 战斗退出的资源卸载/缓存清理入口。
- 被战斗和局外 UI 同时引用的 SpriteAtlas、Texture、Addressables bundle 或 prefab dependency。
- 缓存 UI 实例/Prefab 对已释放 Unity Object 的悬空引用。
- r449-r454 的 `Icon_UI`、`FightUnits_Blue_*` 分组和兵种资源加载改动。

## Root Cause Evidence

- r313 创建 `MainUIResourceReleaser` 时，`MainSoliderInfoUI` 仍按主界面专属资源分类。
- r432 新增 `SoliderInfoOverlay`，静态缓存详情实例和 Prefab 加载任务，并在 `FightView` 中预热/使用；旧释放名单未同步。
- `PanelOpen.Fight()` 先调用 `UnloadForFight()`，旧逻辑会 `Addressables.Release` 该 Prefab 并触发 `Resources.UnloadUnusedAssets()`。
- `MainSoliderInfoUI` 位于 PackTogether 的 `MainSolider` group；截图中变白区域均可映射到其直接 Sprite 依赖。
- 因而异常在进入战斗时埋下，退出后重用静态 Overlay 才显现。

## Evidence References

- Profiler: 未提供
- Memory capture: 未提供
- Build / package report: 修复后本地 Packed Player Content 证据见 `temp/main-ui-resource-packed-fixture-run3.log`、`run4.log`、`run5.log`
- Search evidence: SVN r449 修改相关 Addressables 分组与详情资源；r454 修改 `MainSoliderItem.cs`
- Visual evidence: `C:\Users\Administrator\.codex\attachments\4cd5fffe-8b9f-418e-bd1a-be3e2e982d5e\image-1.jpg`
- History evidence: SVN r313 与 r432 的 path-specific diff/blame
- Unity evidence: `temp/main-ui-resource-ownership-final.xml` / `.log`，FastMode `run1`-`run3`，Packed `run3`-`run5`

## Next Specialist Lanes

- `unity-memory-specialist`: 定位共享资源所有权、释放纪律、缓存悬空引用并实施最小修复。
- `code-reviewer`: 实现完成后独立审查行为回归、泄漏风险和验证缺口。
