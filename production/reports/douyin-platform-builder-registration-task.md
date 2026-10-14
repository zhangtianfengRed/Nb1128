# Douyin Platform Builder Registration Task

## Project Stage Report

- Stage: Production
- Evidence: 工作副本已更新到 SVN r466；项目已有完整的 `BuildTool` 平台适配结构，且 r463 的 `PlatformBuilderRegistry` 明确注册了 Douyin、WeChat、WebGL 三个平台。r464 删除了 Douyin 分支，缺陷延续至 CI 使用的 r466，因此 BuildTool 初始化阶段报告 `No platform builder registered for Douyin.`。
- Stage-specific risks: BuildTool 平台路由属于发布链路入口；错误构造器映射会阻断目标平台构建。验证若直接调用完整 BuildTool，还可能触发 CDN 或平台上传，因此本任务限制为注册逻辑、编辑器编译和静态映射验证。
- Recommended workflow: 按“修改已有系统”流程执行最小回归修复，完成静态注册断言、本机匹配 Unity 版本批处理编译，并由独立审查通道复核后交付；真实 CDN、平台上传和完整发布继续保留为发布流程门禁。

## 历史修改调查

- r464 提交作者为 `zhangtianfeng`，提交说明为“贴图替换；15张地图随机选取”。
- r464 同时修改大量地图、贴图、战斗资源与配置；`PlatformBuilderRegistry.cs` 仅删除 Douyin 的 6 行注册，未删除 `DouyinPlatformBuilder` 实现，也没有与平台注册相关的提交说明或配套改造。
- 证据支持的判断：该删除与 r464 的声明目标无业务关联，极可能是混入大提交的无关本地改动或误提交。
- SVN 不记录操作者的主观动机，因此无法证明当时“为何主动删除”；本任务不把上述高概率推断表述为确定事实。

## 目标与成功标准

- 在 SVN 最新工作副本上恢复 `Douyin` 到 `DouyinPlatformBuilder` 的注册。
- 保持 `WeChat` 到 `WeChatPlatformBuilder`、`WebGL` 到 `WebGLPlatformBuilder` 的现有映射不变。
- Unity 2022.3.52f1c1 批处理验证无新增项目脚本编译错误。
- 不执行真实 CDN 上传、平台上传或完整发布；仅提交本任务的 5 个精确文件，排除既有 TapTap Goose 未纳管文件。

## 范围

- 行为代码：`Client/Assets/Editor/BuildTool/Adapters/PlatformBuilderRegistry.cs`
- 任务与验证证据：`production/reports/douyin-platform-builder-registration-*.md`
- 受影响子系统：Unity Editor BuildTool 的平台构建器初始化路由。

## 非目标

- 不修改各平台构建器实现、构建参数、CDN 配置或上传流程。
- 不处理 r455-r466 的其他玩法、资源或配置变化。
- 不执行完整构建、CDN 上传或平台发布。
- 不改动现有未纳管的 TapTap Goose 迁移文件。

## 风险

- 平台名称大小写或映射构造器错误会继续导致初始化失败。
- 编辑器批处理编译能覆盖类型可见性和项目脚本编译，但不能替代 CI 环境中的完整 Douyin 构建门禁。
- 工作副本含既有未纳管文件，验证与交付需明确排除这些文件。

## 验证计划

1. 核对 SVN 更新到 r466 且无冲突，确认既有未纳管 TapTap Goose 文件未被改动。
2. 静态断言 Douyin、WeChat、WebGL 注册均存在，平台名与构造器一一对应且各出现一次。
3. 优先探测 Unity MCP；不可用时使用 `D:\Unity\Unity2021.3.16\2022.3.52f1c1\Editor\Unity.exe` 执行批处理编辑器编译/最小验证。
4. 检查 Unity 日志中是否存在项目脚本编译错误或与注册修复相关的阻塞错误。
5. 核对最终 `svn status` 与 `svn diff`，确保行为代码仅包含 Douyin 注册恢复；提交时显式指定源文件、活动状态、两份报告和一份回顾，排除既有 TapTap Goose 未纳管文件。
