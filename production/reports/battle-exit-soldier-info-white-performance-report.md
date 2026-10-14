# Performance Report

## Scope

- Summary: 修正兵种详情跨主界面/战斗使用时的 Addressables 所有权，避免静态 Overlay 复用已卸载 Sprite 依赖。
- Platform: 目标小游戏真机；依据上一任务上下文暂按抖音小游戏处理，最终渠道尚待确认。
- Module / scene: 主界面兵种详情、战斗入口与战斗退出后的资源生命周期边界。

## Baseline Vs After

- Baseline:
  - 进入战斗前，`MainUIResourceReleaser` 会释放 `MainSoliderInfoUI`。
  - r432 起的 `SoliderInfoOverlay` 会跨主界面/战斗静态持有 `infoView` 与 `ensurePrefabTask`。
  - 用户截图显示角色与文字仍正常，但详情 Prefab 的背景、面板、按钮等 Sprite 变白。
- After:
  - 共享 Overlay key 不再进入主界面专属释放集合。
  - ownership test 最终 `1/1 PASS`，项目脚本编译无错误。
  - Addressables FastMode PlayMode 生命周期 fixture 在 3 个独立 Unity 进程中连续 `3/3 PASS`；每轮由真实 `ResMgr` Addressables 缓存加载详情 Prefab，精确确认 26 个 UI Sprite/Texture 在 `UnloadForFight()` 后存活。
  - Addressables Packed PlayMode fixture 同样在 3 个独立 Unity 进程中连续 `3/3 PASS`；每轮重建当前 r454 的 settings/catalog/content-state，确认 `MainSolider` 为 PackTogether，并从唯一的 1,238,585-byte bundle 加载后执行同一资源清理断言。
  - 当前最终 Packed fixture 额外同时持有同 bundle 的 3 个 main-only sibling handle；战斗清理确实释放三个 sibling cache，而详情 handle/cache 与 26 个 Sprite/Texture 继续有效，最终 `1/1 PASS`。
  - 未取得修复后真机截图、Memory Profiler 或 ref-count capture，因此不声称真机视觉或内存数值已自动验证。

## Optimization Changes

- 将 `MainSoliderInfoUI` 的 owner 明确为跨场景静态 `SoliderInfoOverlay`。
- 保留其他主界面专属 Prefab 的原释放策略，不全局禁用 `ReleaseAssetCaches` 或 `UnloadUnusedAssets`。
- 未增加 Update/协程/逐帧分配。

## Evidence

- Profiler: 未运行
- Memory: 未运行；无批准的内存阈值
- Build / package: 本地重建 Addressables Player Content；未构建小游戏 Player，未上传、安装或发布，未改 BuildTool 或发布链
- Runtime lifecycle: FastMode 与 Packed PlayMode 各在独立 Unity 进程重复运行 3 次，两组均 `3/3 PASS`；Packed 组覆盖真实 production PackTogether bundle，但不是目标小游戏真机证据
- Code search:
  - r313 新增主界面释放名单。
  - r432 新增战斗共享 Overlay 与战斗内预热。
  - `PanelOpen.Fight()` 是实际 FightPanel 的统一入口。
  - `MainSolider` schema 为 PackTogether。
  - 详情 Prefab 的异常区域映射到直接 Sprite 依赖。

## Regressions Avoided

- 未用“永久禁止所有资源卸载”掩盖问题。
- 不修改战斗单位预加载器和所有结束分支，降低行为回归面。
- Editor ownership test 防止共享 Overlay key 被再次误分类为主界面专属资源。
- FastMode fixture 防止 `ResMgr` 缓存或 UI Sprite/Texture 在现有 `UnloadForFight()` 链路中再次失效。
- Packed fixture 防止释放同一 PackTogether bundle 的 main-only sibling handles 时连带使共享详情资源失效。

## Remaining Risks

- PackTogether bundle 会随共享 Overlay owner 持续驻留；这是稳定成本，未量化。
- 战斗内先打开详情时，动态 `roleObj` 仍可能受战斗预加载 handle 释放影响。
- Packed fixture 已覆盖 PackTogether bundle 的编辑器 AssetBundle 生命周期，但不覆盖目标小游戏宿主/GPU；仍缺少真机视觉回归与重复战斗内存平台验证。

## Human Gates

- 目标真机分别覆盖胜利、失败、主动退出和可用 PVP 路径，各重复至少 3 次。
- 扩展覆盖战斗内打开详情后退出，再打开同一兵种。
- 检查 UI Sprite、角色材质/动画及 Addressables 相关日志。

## Promotion Result

- Project-level standard updated:
  - `Docs/Standards/project/asset-resource-standard.md` 新增跨场景资源 owner、静态缓存与 Addressables handle 同生命周期、PackTogether 拆分边界规则。
  - 本次具体 `MainSoliderInfoUI` key 继续由 Editor ownership test 约束，不把业务 key 写入通用规范。
