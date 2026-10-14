# Validation Report

## Summary

- 已完成友盟 `LoginFlow` / `LevelEndFlow` 运行时接线，并新增 Unity Editor `Data Report Viewer` 用于查看本轮运行中的 `DataReportMgr` 打点结果。
- 本轮增量进一步把 `Date` / `Time` 收口到 `DataReportMgr` 统一入口，全部 Umeng 事件会自动带时间字段；本地 `dotnet build Client.sln` 已通过，剩余门禁为 Editor Play 与真机验收。

## Validation Scope

- `LoginFlow` / `LevelEndFlow` 事件名、字段名、时间格式、状态映射
- 全部 `DataReportMgr` 事件的统一 `Date` / `Time` 注入
- 登录成功、战斗开始、结算展示、应用关闭链路中的埋点调用
- Editor-only `DataReportDebug` 记录器
- Unity Editor `Data Report Viewer` 的筛选、显示和快照保留策略

## Process Validation

- Executed Checks:
  - 静态阅读 `DataReportMgr`、登录链路、战斗链路、应用关闭钩子
  - 静态核对统一入口对空 payload / 对象 payload 的 `Date` / `Time` 补齐逻辑
  - 静态核对 `DataReportDebug` 的记录字段、SessionState 快照、Play Mode 清理逻辑
  - 静态核对 `Data Report Viewer` 的菜单路径、筛选项、展示字段和清空逻辑
  - 运行 `dotnet build Client/Client.sln -nologo -clp:ErrorsOnly`
- Result:
  - 静态检查通过
  - 本地编译通过：`173` warnings，`0` errors

## Project-Specific Validation

- Analytics flow checks:
  - `LoginFlow` 仍通过 `DataReportMgr.TrackLoginFlow(...)` 上报
  - `LevelEndFlow` 仍通过 `DataReportMgr.TrackLevelEndFlow(...)` / `TrackInterruptedLevelEndOnQuit()` 上报
  - `Date` / `Time` 统一在 `DataReportMgr.TrackEvent(string eventName, string propsJson)` 注入，覆盖全部 `DataReportMgr` 事件
  - Editor 记录入口展示补齐时间字段后的最终 payload
- Editor viewer checks:
  - 菜单路径：`Tools/NumberBattle/Analytics/Data Report Viewer`
  - 快速筛选：`All` / `LoginFlow` / `LevelEndFlow`
  - 退出 Play 后保留最后一轮快照，下一次进入 Play 自动清空
  - `Clear` 只清空检查器快照，不影响真实埋点调用
- Build / compile fact source:
  - `dotnet build I:\Project\numberBattle\Client\Client.sln -nologo -clp:ErrorsOnly`

## Result

- Pass:
  - 运行时埋点链路与 Editor 检查器代码均已接入
  - 检查器覆盖全部 `DataReportMgr` 事件，并支持针对 `LoginFlow` / `LevelEndFlow` 的快速核对
  - 快照保留策略符合“保留最后一轮 Play 结果”的要求
  - 全量事件时间字段逻辑已收口到统一入口设计
  - `dotnet build Client.sln` 通过
- Fail:
  - 未完成本代理主导的 Play Mode 人工走查
  - 未完成微信 / 抖音真机验收

## Change Archive

- Feature Implementation Summary:
  - `DataReportMgr` 增加统一 `Date` / `Time` 注入与 Editor-only 调试记录入口
  - 新增 `DataReportDebug`，记录 `time/state/eventName/propsJson`
  - 新增 `DataReportViewerWindow`，支持搜索、快速筛选、复制和清空
  - `LoginFlow` / `LevelEndFlow` 的业务字段仍保留，但时间字段由中心层统一生成
- Bug Fix Summary:
  - 无独立 bugfix；本轮为可观测性增强
- Impact Scope:
  - 友盟运行时上报层
  - Unity Editor 调试工具链
  - 登录、战斗开始、结算、应用关闭相关埋点验证流程
- Verification Conclusion:
  - 当前可认为“代码实现完成，静态核对通过，本地编译通过，但仍需人工 Play / 真机验收封口”
- Remaining Items:
  - 在 Unity Editor Play 模式下用 `Data Report Viewer` 核对 `LoginFlow` / `LevelEndFlow`
  - 在 Unity Editor Play 模式下抽查 `rookie`、`level_x`、`division_x` 等普通事件也带 `Date` / `Time`
  - 微信真机验证
  - 抖音真机验证
  - 小游戏容器 `OnApplicationQuit` 覆盖率确认

## Not Covered

- Editor 实际 Play 操作下的窗口显示截图或录屏
- 微信 / 抖音小游戏容器里的真实网络上报结果
- 友盟后台接收与分析侧配置

## Known Risks

- Editor 检查器只反映 `DataReportMgr` 侧的调用结果，不直接证明小游戏容器中的 JS SDK 成功落网。
- `OnApplicationQuit` 在小游戏容器中的回调时机仍需真机确认。
- 非对象型 payload 当前会被降级为空对象并只保留统一时间字段；当前仓库静态检查未发现此类调用。
- 当前会话无独立评审 lane，本次仅做 fallback self-review。

## Human Gates

- Required:
  - Unity Editor Play 验证 `Data Report Viewer`
  - 微信真机验收
  - 抖音真机验收
  - `OnApplicationQuit` 容器覆盖率确认
- Status:
  - Pending
