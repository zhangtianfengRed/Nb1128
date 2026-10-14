# Validation Report

## Summary

- 基于 SVN r454 完成兵种详情白图缺陷的高置信静态根因定位与最小修复。
- 根因是资源所有权规则在 r432 发生变化后未同步：r313 的主界面释放器仍会释放后来已被主界面和战斗共用的 `MainSoliderInfoUI`，而静态 `SoliderInfoOverlay` 继续保留实例与加载任务。
- 自动门禁已通过：静态 ownership test、3 个独立 Unity 进程中的 Addressables FastMode 生命周期 fixture，以及 3 个独立 Unity 进程中的新鲜 Player Content + Packed Play Mode fixture 均通过。目标小游戏真机的最终视觉结果仍是人工门禁，不能由编辑器 Packed Mode 代替。

## Validation Scope

- `Client/Assets/Src/Game/Modules/Main/MainUIResourceReleaser.cs`
- `Client/Assets/Src/Game/Modules/Main/Tab/Solider/MainSoliderInfoView.cs` 中 `SoliderInfoOverlay` 的持有方式
- `Client/Assets/Src/Game/Modules/Fight/FightView.cs` 的共享详情预热入口
- `Client/Assets/Src/Game/Modules/Fight/FightUnitAddressablesPreloader.cs` 与胜利、失败、结算、PVP 退出路径
- `Client/Assets/AddressableAssetsData/AssetGroups/MainSolider.asset` 及其 PackTogether schema
- `Client/Assets/AddressablesContent/Prefab/Main/Unit/MainSoliderInfoUI.prefab` 的直接 Sprite 依赖
- `Client/Assets/Editor/MainUIResourceOwnershipTests.cs`

## Process Validation

- Executed Checks:
  - Gate 0 — `PASS`：使用本地 Unity `2022.3.52f1c1` 批处理导入并编译项目脚本；未出现 `error CS` 或项目相关编译错误。
  - Gate 1 — `PASS`：最终运行 EditMode filter `MainUIResourceOwnershipTests`，结果 `1/1 passed, 0 failed`。
  - Gate 1A — `PASS`：在 3 个相互独立的 Unity 进程中运行 `MainUIResourceFastModeRuntimeTests`，三次结果均为 `1/1 passed, 0 failed`，耗时分别为 `1.0650s`、`1.0296s`、`1.0798s`。
  - Gate 1A 每轮均由 Addressables 官方 PlayMode hook 配置 FastMode，通过真实 `ResMgr.PrewarmAddressables()` 加载并确认 source 为 Addressables，实例化详情 Prefab，精确捕获 26 个非空 `Image.sprite.texture`，执行真实 `MainUIResourceReleaser.UnloadForFight(false)` 与 `Resources.UnloadUnusedAssets()`，再确认缓存 Prefab 以及全部 Sprite/Texture 引用仍存活。
  - 状态恢复修正后的当前最终源另执行 FastMode smoke，结果 `1/1 passed, 0 failed`（`1.0515s`）。
  - Gate 1B — `PASS`：在 3 个相互独立的 Unity 进程中运行最终 `MainUIResourcePackedModeRuntimeTests`，三次均为 `1/1 passed, 0 failed`，耗时分别为 `1.1031s`、`0.9882s`、`0.9916s`。
  - 独立复核发现公开 `ContentStateBuildPath` getter/setter 不能恢复三个原始序列化字段后，fixture 改为逐字段捕获、恢复并校验；当前最终源重新执行 Packed smoke，结果 `1/1 passed, 0 failed`（`1.1455s`）。日志确认原始值为 default-profile + 两个空 raw path，退出时在同一 Editor 会话恢复成功。
  - Gate 1B 每轮先用 production `BuildScriptPackedMode` 重建当前 r454 的 `settings.json`、`catalog.json` 和隔离的 content-state，确认 `MainSolider` schema 为 `PackTogether`，新 catalog 精确引用唯一且非空的 `mainsolider_assets_all_8d117fd215cc9c90dcc2e2c7c10a25a4.bundle`（1,238,585 bytes），再由官方 `BuildScriptPackedPlayMode` 运行与 Gate 1A 相同的真实加载、清理和 26 个 Sprite/Texture 存活断言。
  - 当前最终源进一步预热同 bundle 的 `MainSoliderUI`、`MainSoliderItemUI`、`MainUnlockSoliderUI` 三个 main-only sibling；`UnloadForFight()` 后断言这三个 sibling cache 已释放，同时 `MainSoliderInfoUI` handle/cache 与 26 个 Sprite/Texture 仍存活。最终 Packed run 为 `1/1 passed, 0 failed`（`1.1232s`）。
  - Packed fixture 开发过程中的 run1/run2 失败均发生在产品断言之前：run1 是 EnterPlayMode 后 `[UnitySetUp]` 二次进入的夹具状态判断，run2 是把 Addressables 合法的内容哈希缓存复用误判为“bundle 不新鲜”。最终判定改为“本轮 settings/catalog/content-state 新鲜、catalog 精确引用唯一非空 bundle”，随后独立进程连续 `3/3 PASS`。
  - FastMode 与 PackedMode 每轮退出时均记录 Addressables editor state 已恢复；当前最终源额外记录三个 raw ContentStateBuildPath 字段已恢复。验证后 `ProjectSettings.asset`、Addressable settings、原 content-state 与 `MainSolider` schema 的 SHA-256 全部回到测试前基线，测试生成的 6 个非业务 SDK `.meta` 已清理，当前无测试 Unity 进程。
  - Gate 2 — `PASS`：交叉核对 SVN r313/r432 历史、当前调用链、Prefab Sprite GUID 与 Addressables PackTogether 所有权，证据一致。
  - Gate 3 — `NOT RUN`：未执行 Memory Profiler、Addressables ref-count 统计或真机循环统计；本缺陷也没有已批准的数值阈值。
  - 最终独立审查：`/root/review_resource_lifetime` 以 `independent review` 模式复核生产补丁、最终测试实现、build layout 与 `final4` 日志，结论 `PASS`；P0/P1/P2 均无，补强增量无新增 P3。此前 raw ContentStateBuildPath 恢复和 sibling refcount 两项测试问题均已关闭。
- Result:
  - 自动化和静态门禁通过。
  - 新增测试包含“所有权策略护栏”、FastMode 快速生命周期覆盖和 Packed/PackTogether 集成覆盖；Packed fixture 执行了真实 `UnloadForFight()`，但 Editor Use Existing Build 仍不等同于目标小游戏真机 GPU/宿主时序，不能表述为真机复现链已自动通过。

## Project-Specific Validation

- Unity MCP compile validation:
  - `NOT AVAILABLE`。已搜索当前可调用工具，未发现 Unity MCP；按项目规则改用本地匹配版本 Unity。
- Unity MCP console check:
  - `NOT AVAILABLE`。等价读取批处理日志，未发现项目相关错误；日志仅包含非阻塞的授权 token 更新提示和进程退出阶段的 Mono thread 清理提示。
- Config / Prefab / Resource checks:
  - `MainSoliderInfoUI` 位于 `MainSolider` Addressables group。
  - schema 为 `PackTogether`；详情 Prefab 与另外三个兵种 UI Prefab 共用 bundle。
  - 截图中变白的背景、面板和按钮均能映射到详情 Prefab 的直接 Sprite 依赖。
  - `FightView` 在战斗内两处调用 `SoliderInfoOverlay.Preload()`，证明该 Prefab 已不是“仅主界面”资源。
  - 当前所有实际 `FightPanel` 创建统一经过 `PanelOpen.Fight()`，因此胜利、失败、主动结算和 PVP 等退出结果都共享同一个已修正的进入边界。
- Build / release fact source:
  - 已执行本地 Addressables Player Content 构建，仅产出/更新 `Client/Library` 与被根目录忽略的 `temp` 证据；未执行小游戏 Player 构建。
  - 明确未调用 tmg `preview`/`upload`、BuildTool `CDNUpload` 或平台部署；没有外部上传、安装或发布。
  - 未改 BuildTool、Addressables group/schema、Prefab 或资源导入设置。

## Result

- Pass:
  - SVN r454 基线与工作副本状态已确认。
  - 根因历史链与当前代码链闭环。
  - 最小实现完成：共享 Overlay key 不再由主界面专属释放器释放。
  - Unity 项目脚本编译通过。
  - ownership EditMode test 最终 `1/1 PASS`。
  - Addressables FastMode PlayMode 生命周期 fixture 在 3 个独立 Unity 进程中连续 `3/3 PASS`，每轮精确验证 26 个 UI Sprite/Texture。
  - Addressables Packed PlayMode 生命周期 fixture 在 3 个独立 Unity 进程中连续 `3/3 PASS`，覆盖 production `PackTogether` bundle、fresh catalog 与实际 AssetBundle 加载/释放边界。
  - 当前最终 Packed fixture 额外覆盖同 bundle 三个 main-only sibling handle 的真实释放，`final4` 为 `1/1 PASS`。
  - 最终独立代码审查 `PASS`，无 P0-P3 自动化实现发现。
- Fail:
  - 无自动门禁失败。
  - 真机视觉门禁尚未执行，状态为 `PENDING`，不计作自动通过。

## Evidence Files

- Static ownership: `temp/main-ui-resource-ownership-final.xml` / `.log`
- FastMode lifecycle: `temp/main-ui-resource-fastmode-fixture-run1.xml` / `.log` through `run3`
- Packed lifecycle final passes: `temp/main-ui-resource-packed-fixture-run3.xml` / `.log`, `run4`, `run5`
- Raw-field restoration Packed smoke: `temp/main-ui-resource-packed-fixture-final2.xml` / `.log`
- Raw-field restoration FastMode smoke: `temp/main-ui-resource-fastmode-final.xml` / `.log`
- Final shared-bundle refcount coverage: `temp/main-ui-resource-packed-fixture-final4.xml` / `.log`
- Packed fixture development failures retained for audit: `run1`（PlayMode setup re-entry）与 `run2`（incremental bundle timestamp assumption）

## Change Archive

- Feature Implementation Summary:
  - 新增 Editor ownership test，锁定跨场景 Overlay 资源不得被主界面释放器回收。
  - 新增 FastMode 与 Packed PlayMode 生命周期 fixture，覆盖真实 `ResMgr` 加载、缓存、`UnloadForFight()` 和 Sprite/Texture 存活检查；Packed 版本额外重建 production Player Content 并验证 `PackTogether` bundle/catalog。
  - 测试在 domain reload/异常退出后恢复 Addressables builder、runtime path、build-log path 与 content-state path，并用哈希门禁确认 tracked 配置无污染。
- Bug Fix Summary:
  - 从 `MainUIResourceReleaser.s_mainUiKeys` 移除 `Prefab/Main/Unit/MainSoliderInfoUI`。
  - 修正 r313 旧释放策略与 r432 跨场景 Overlay 新所有权之间的耦合。
- Impact Scope:
  - 仅影响进入战斗时的主界面资源清理名单。
  - 不改兵种数值、UI Prefab、Addressables 分组、战斗结束分支或逐帧逻辑。
- Verification Conclusion:
  - 代码、配置静态证据、编译、静态、FastMode 与 Packed/PackTogether 生命周期测试均支持该修复。
  - 最终“白图已在目标真机消失”仍须由人工回归确认。
- Remaining Items:
  - 执行目标渠道真机回归。
  - 后续单独评估战斗内打开详情后，动态 `roleObj` 在战斗资源释放后的生命周期。

## Not Covered

- 最终目标渠道和测试包构建号尚未确认。本机 ADB 可见 Samsung SM-S9210，但未安装抖音或微信宿主；未执行安装或上传，不能作为目标真机证据。
- 未在真机执行“首次详情 -> 战斗 -> 退出 -> 再次详情”。
- 未逐一自动运行胜利、失败、主动退出和 PVP 的完整运行时流程。
- 未执行 Addressables ref-count 统计或多轮 Memory Profiler 对比。
- 未验证“战斗内打开详情后退出，再打开同一兵种”的动态角色材质与动画。

## Known Risks

- `MainSolider` 为 PackTogether；共享详情 Prefab 的进程级 owner 会持续钉住该 bundle。这是稳定内存代价，不是逐局累积泄漏；若内存预算不允许，应另立任务拆分 group，不能恢复错误释放。
- ownership test 依赖私有字段反射，只能防止已知 key 回到已知释放列表；Packed fixture 已覆盖实际 production AssetBundle，但仍无法证明目标小游戏宿主、GPU 与真机渲染行为。
- 战斗内详情的动态 `roleObj` 可能复用 `FightUnitAddressablesPreloader` 持有的 key；退出释放后静态 Overlay 仍可能复用旧实例，属于相邻生命周期风险。

## Human Gates

- Required:
  - 在最终目标渠道和设备上，以同一测试包执行首次打开详情，然后分别通过胜利、失败、主动退出和可用的 PVP 路径结束战斗，再次打开详情。
  - 每类路径建议至少重复 3 次，确认背景、面板、按钮、图标全部正常。
  - 扩展场景：战斗内先打开详情，退出后打开同一兵种，检查角色材质、动画和 UI。
  - 检查真机日志无 `MissingReference`、`InvalidHandle` 或 Addressables 释放异常。
- Status:
  - `PENDING`
