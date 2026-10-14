# Task

## Summary

- 为战斗准备阶段新增“点击我方/敌方兵种打开详情”交互。
- 点击命中链路改为全层 Raycast + 地块回退，并补充敌方 `Ref` 兜底解析，修复“拖拽正常但敌方点不开”。
- 兵种详情继续复用现有 `MainSoliderInfoView`，通过运行时桥接层支持默认模式、战斗只读模式和敌方只读模式。
- 敌方宝石改为战斗前随机生成并真实生效：基于我方同槽位同等级映射，优先随机不同类型，候选为空时回退同级任意类型。
- 敌方只读详情改为读取敌方战斗内宝石快照，不再固定空槽。
- 开战、结束战斗、关闭战斗界面时统一收起详情浮层。
- 战斗内补充详情 Prefab 的异步预热，降低真机首点等待 Addressables 时表现为“无响应”的风险。
- 三选一界面弹出时自动关闭兵种详情，避免界面冲突。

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
  - 主界面兵种详情入口统一走共享桥接链路
  - `MainSoliderInfoView` 增加战斗只读 / 敌方只读模式支持
  - 兵种详情宝石槽支持读取运行时快照，而不是强依赖玩家 `GemMgr` 实时状态
  - 战斗准备阶段点击我方/敌方兵种打开详情
  - 敌方战斗宝石快照构造与详情展示
  - 敌方战斗宝石词缀接入 `AffixMgr` 运行时状态
  - 三选一弹窗与兵种详情的冲突收口
  - 战斗生命周期关闭点统一收起详情
  - 任务状态、任务文档、验证报告
- Out:
  - 敌方宝石落盘或背包联动
  - 新增 prefab、场景、资源挂点
  - 战斗进行中查看详情

## Risks

- 点击与拖拽共用同一输入入口，若状态机处理不严谨，容易出现误触详情或误触拖拽的问题。
- 战斗点击实际命中链同时受士兵 Collider 和地块 Collider 影响，若层级或遮挡异常可能出现漏点。
- 敌方宝石按兵种类型共享快照，后续若改成“单体敌人独立宝石”，需要改数据维度和词缀作用域。
- Unity MCP 当前无会话，无法直接读取 Editor Console；本轮编译结论来自本地 `dotnet build`。
- 当前会话无独立 review lane，本次只能做 fallback self-review。

## Validation Plan

- 静态核对主界面详情、战斗我方只读详情、战斗敌方只读详情三条打开链路。
- 静态核对战斗点击命中是否支持“士兵 Collider / 所在我方地块”双路径。
- 静态核对战斗界面显示和布阵开始时是否已提前异步预热 `MainSoliderInfoUI`。
- 静态核对敌方宝石快照生成规则、详情渲染规则和 `AffixMgr` 的 Camp B 词缀接入。
- 静态核对三选一弹窗出现时是否主动收起详情。
- 本地执行 `dotnet build Client.sln`，确认 `Assembly-CSharp` 无新增编译错误。
- 记录 Unity MCP 会话缺口，并将点击判定、层级遮挡、拖拽误触列为人工门禁。

## Human Gates

- Unity Editor Play 验证战斗准备阶段点击我方/敌方兵种打开详情
- Unity Editor Play 验证点击与拖拽不会互相误触
- Unity Editor Play 验证三选一弹窗出现时详情自动关闭
- Unity Editor Play 验证敌方宝石词缀在战斗内有实际效果
- Unity Editor Play 验证开始战斗、结束战斗、退出战斗时详情自动关闭
- Unity Editor / 真机验证详情层级、遮挡和点击手感
