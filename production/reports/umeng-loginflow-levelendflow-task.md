# Task

## Summary

- 接入友盟 `LoginFlow` / `LevelEndFlow` 两类业务埋点。
- `PlayerId` 统一使用当前登录成功得到的 `openId`。
- 覆盖登录成功、应用关闭、战斗开始、结算展示、战斗中关闭应用的埋点链路。
- 新增 Unity Editor 打点检查器，用于查看 `DataReportMgr` 当前运行结果。
- 全量 Umeng 事件统一补充 `Date` / `Time` 字段，并在检查器中展示最终 payload。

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
  - `DataReportMgr` 新增 `LoginFlow` / `LevelEndFlow` 强类型上报入口
  - `DataReportMgr` 统一补齐全部 Umeng 事件的 `Date` / `Time`
  - `DataReportMgr` 增加 Editor-only 调试记录入口
  - Unity Editor `Data Report Viewer` 查看器
  - 登录成功后写入 `PlayerId=openId`
  - 战斗开始记录关卡会话
  - 结算展示时上报关卡结束流水
  - 应用关闭时补发战斗中断和登出流水
  - 当前任务状态、任务文档、验证报告
- Out:
  - 服务端 `UllPlayerId` 持久化
  - 友盟后台事件配置
  - 微信 / 抖音真机验收执行
  - 自动规则校验 / 报错型检查器
  - 切后台 / 失焦登出语义扩展

## Risks

- Editor 默认不走真实登录时拿不到 `openId`，新流水会按设计跳过而不是发空 `PlayerId`。
- `OnApplicationQuit` 在小游戏容器中的实际触发覆盖率需要真机确认。
- Editor 检查器只保留最后一轮 Play 结果，不做跨编辑器重启累计。
- 当前中心层默认只处理对象型 payload；若未来引入数组或非法 JSON 上报，需要单独定义兼容策略。
- 当前会话无独立 review lane，本次只能做 fallback self-review。

## Validation Plan

- 静态核对事件名、字段名、格式、状态映射与字段来源。
- 静态核对统一入口对全部事件补齐 `Date` / `Time` 的逻辑。
- 静态核对 Editor 检查器的记录范围、筛选和快照保留行为。
- 运行本地可执行检查，确认改动文件没有明显语法错误。
- 输出验证报告并列出需要人工真机确认的门禁项。

## Human Gates

- 微信真机验证 `LoginFlow` / `LevelEndFlow`
- 抖音真机验证 `LoginFlow` / `LevelEndFlow`
- Editor Play 验证 `Data Report Viewer`
- 小游戏容器内 `OnApplicationQuit` 触发覆盖率确认
