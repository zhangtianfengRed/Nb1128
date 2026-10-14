# Task

## Summary

- 合入战斗内克制说明所需运行时图片资源，统一落到 `Client/Assets/Resources/GUI/Icon/Com/FightCounter/`。
- 将 `img_icon_jz`、`img_icon_yc`、`img_icon_ck` 复制到 `Client/Assets/AddressablesContent/GUI/Icon/Com/FightCounter/` 并加入 `Icon_UI` Addressables 组。
- 通过一次性 Editor 工具生成 3 个运行时 prefab，并把两个完整面板以静态 nested prefab 形式嵌入 `FightUI.prefab`。
- 战斗内实时 overlay 恢复入口，并改为管理两个折叠面板和拖拽中的克制提示。
- `FightUI.prefab` 增加静态入口容器与完整面板实例：`FightUI/FightRealtimeOverlay/DamageStatisticsPanelAnchor/FightDamageStatisticsPanel` 与 `FightUI/FightRealtimeOverlay/CounterRelationPanelAnchor/FightCounterRelationPanel`。
- 准备阶段默认收起；战斗阶段首次对基地造成正伤害时进入“垃圾时间”，若玩家未手动切换过，则两个折叠面板自动展开。
- 玩家手动展开或收起后的状态覆盖默认逻辑，并持续到本场战斗结束。
- 拖拽克制 tip 改为按小队显示，不再按单兵铺开；tip 以当前拖动方视角显示图标关系，并支持绿色/红色两种“克”节点显隐。
- `MainSoliderInfoView` 增加兵种类型图标接线，等待 `MainSoliderInfoUI` prefab 补 `TypeRoot` / `TypeIcon` 节点后即可生效。

## Routed Workflow

- `Docs/Standards/studio/workflows/modify-existing-system.md`
- `Docs/Standards/studio/workflows/validation-report.md`

## Governing Standards

- `Docs/Standards/rules/AGENTS.md`
- `Docs/Standards/rules/process-rules.md`
- `Docs/Standards/rules/project-business-rules.md`
- `Docs/Standards/studio/workflows/start-task.md`

## Scope

- In:
  - 克制资源 PNG 合入与 UI Sprite 导入
  - 3 个克制组 icon 的 Addressables 化与 key 常量
  - 一次性 Editor 工具生成 prefab，并在验证后删除工具代码
  - `FightRealtimeOverlayView` 管理伤害统计折叠面板、固定图克制说明折叠面板、拖拽克制提示
  - `FightUI.prefab` 中的静态 nested prefab 实例与运行时接管
  - `FightMgr` 增加“垃圾时间”一次性触发状态和事件
  - `BaseLiving.DealDamageTo` 在基地受击后上报垃圾时间触发条件
  - 伤害统计折叠面板默认折叠、自动展开、玩家覆盖状态
  - 克制说明折叠面板默认折叠与玩家覆盖状态
  - 拖拽克制 tip 的小队级聚合、图标化和颜色切换
  - 兵种详情界面的兵种类型图标代码接线
  - prefab 结构核对、编译验证、结果归档
- Out:
  - 克制说明固定图的最终像素级排版微调
  - 拖拽浮动 tip prefab 的最终美术定稿与节点摆放
  - `MainSoliderInfoUI` prefab 上的 `TypeRoot` / `TypeIcon` 节点补建
  - 固定图克制说明面板的配置驱动化
  - prefab 挂点位置在真机上的最终体验调优

## Risks

- `FightCounterRelationPanel` 当前定义在 `FightRealtimeOverlayView.cs` 中，prefab 资产不会序列化该脚本引用，运行时依赖 overlay 初始化时动态补挂组件。
- 折叠面板默认逻辑与玩家手动覆盖逻辑交织，若生命周期调用顺序变化，容易出现自动展开/收起时机回退。
- 资源、prefab、运行时代码三条链路同时变更，若 Unity 重新导入失败，容易出现资源缺失或 prefab 丢组件。
- `FightCounterRelationTip.prefab` 由人工继续调整，当前代码仅按约定节点名/显式引用驱动；若节点命名偏离约定，tip 会退化为空显示。
- 当前会话未开独立 review lane，本次仅做 fallback self-review。

## Validation Plan

- 使用 Unity MCP 执行一次性菜单，生成并覆盖 3 个 prefab。
- 使用 Unity MCP 执行一次性菜单，将 `FightDamageStatisticsPanel.prefab` 与 `FightCounterRelationPanel.prefab` 静态嵌入到 `FightUI/FightRealtimeOverlay/*Anchor`。
- 使用 Unity MCP 读取 prefab 层级，确认 `FightUI` 中能直接看到完整 panel、`FoldBtn`、`TotalBtn`、`AverageBtn`、固定图背景节点与 tip 文本节点。
- 本地执行 `dotnet build I:\\Project\\numberBattle\\Client\\Assembly-CSharp.csproj -nologo -clp:ErrorsOnly`，确认小队级 tip、详情图标接线和 Addressables 常量无新增编译错误。
- 删除临时 Editor 工具后再次通过 Unity MCP 刷新工程，确认 Unity Console 错误数为 `0`。
- 将运行时默认折叠、垃圾时间自动展开、玩家覆盖逻辑列为人工门禁。

## Human Gates

- Unity Editor Play 验证准备阶段两个折叠面板默认收起
- Unity Editor Play 验证首次对基地造成正伤害后，未手动操作时两个折叠面板自动展开
- Unity Editor Play 验证玩家手动展开或收起后，默认逻辑不再覆盖
- Unity Editor Play 验证拖拽克制 tip 立即显示、松手 1 秒隐藏、切换拖拽目标即时刷新
- Unity Editor Play 验证拖拽克制 tip 已按小队聚合，不再按单兵重复堆叠
- Unity Editor Play 验证以当前拖动方视角切换绿色/红色“克”节点显隐
- Unity Editor Play 验证当前拖动中的我方小队 tip 只显示所属兵种图标
- Unity Editor Prefab 模式验证 `FightUI/FightRealtimeOverlay/DamageStatisticsPanelAnchor/FightDamageStatisticsPanel` 与 `FightUI/FightRealtimeOverlay/CounterRelationPanelAnchor/FightCounterRelationPanel` 可直接编辑整体美术效果
- Unity Editor Prefab 模式补建并调整 `FightCounterRelationTip.prefab` 的 `AtkIcon` / `DefIcon` / `CounterGreenText` / `CounterRedText`
- Unity Editor Prefab 模式补建 `MainSoliderInfoUI` 的 `TypeRoot` / `TypeIcon`
- Unity Editor / 真机验证固定图克制说明面板的视觉尺寸、锚点、层级和遮挡
