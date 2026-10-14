# Task: Douyin JingJie API Updater Build Fix

## Summary

- 回退工作副本全部本地版本化改动及 SVN 未版本控制项，更新到仓库 HEAD。
- 修复抖音 JingJie Jenkins 的 Unity API Updater 错版 PDB 异常，并区分、处理正式 Build 的抖音上传凭据门禁。
- 成功标准：两类错误均有日志与仓库证据；两个仓库的补丁最小且不破坏 External Dependency Manager 或凭据 opt-out；相关静态/编译检查通过；独立审查无阻塞问题；生产 Jenkins 完整构建与上传成功。

## Routed Workflow

- `start` → `project-stage-detect` → `modify-existing-system` → Pipeline 04（内容/配置）→ Pipeline 06（验证/发布）→ independent `code-review`。
- Project Stage: Release Hardening。

## Governing Standards

- `Docs/Standards/rules/process-rules.md`
- `Docs/Standards/rules/project-business-rules.md`
- `Docs/Standards/studio/workflows/modify-existing-system.md`
- `Docs/Standards/pipeline/04-content-and-config.md`
- `Docs/Standards/pipeline/06-validation-and-release.md`
- `Client/Assets/Editor/BuildTool/README.md`

## Scope

- In:
  - SVN 清洁回退、更新和状态确认。
  - `Google.VersionHandler.dll`、伴随符号、Unity `.meta` 与 API Updater 兼容性。
  - 区分 InstallDeps 的符号异常与正式 Build 的 `DeployFailed=70`，完成可在仓库内实施的最小修复。
  - 只读核对 Jenkins controller 上的凭据 ID/作用域、#20 参数动作与 seed-job 行为，不读取凭据秘密。
  - 修复 `I:/Project/jenkins-config` 中无参构建的 credential ID 回退，并保留显式空值 opt-out。
  - 明确 `uploadToPlatform=true` 对 Jenkins 抖音凭据注入的要求。
  - 编译/静态检查、独立 code review、验证归档。
- Out:
  - 玩法、UI、广告位或 JingJie 业务规则改造。
  - Jenkins 全局软件安装策略、Unity 授权和 npm 弃用告警治理。
  - Jenkins 凭据库中的秘密创建、读取或写入。
  - 未经证据的第三方 SDK 大版本升级。

## Affected Subsystems

- Unity Asset Import / API Updater。
- External Dependency Manager for Unity 编辑器插件。
- BuildTool 抖音 WebGL/JingJie CI 构建链路。
- Jenkins Folder Credentials、Job DSL seed、参数回退与 `uploadToPlatform` job 参数。

## Risks

- 删除或屏蔽错误文件可能导致 Version Handler / Android Resolver 功能缺失。
- Windows 本地验证无法完全覆盖 macOS arm64 + Unity 2022.3.52f1c1。
- Unity 版本差异可能改变符号读取行为，必须把 Jenkins 重跑保留为发布门禁。
- 未注入抖音账号凭据时，构建+上传仍会按设计以 `DeployFailed=70` 失败；凭据不得落盘到 SVN。

## Validation Plan

- 从附件中确认 API Updater 异常、InstallDeps RC=0、正式 Build 凭据报错与 `DeployFailed=70` 的时间顺序。
- 检查 DLL 与 PDB/MDB 的配对、格式、哈希、SVN 历史和 `.meta` 导入设置。
- 对补丁执行格式/状态/引用完整性检查及可用的项目编译或 Unity batchmode 检查。
- 由非实现负责人执行独立 code review。
- 核对远端凭据存在性、历史成功构建、#20 `ParametersAction`、masking 和 seed-job 时间线，证明“凭据存在但未绑定”的触发条件。
- 合并并 reload 修复后，在原 Jenkins 抖音 JingJie job 重跑构建+上传；若目标只是产包，则以 `uploadToPlatform=false` 重跑。确认不再出现 Error 131，且相应模式退出码为 0。

## Human Gates

- 自动发布门禁已由 seed #14788 与 JingJie #22 通过；可选人工项仅为二维码扫码/终端试玩冒烟。
- 本任务不涉及体验、数值、文案或视觉验收。
