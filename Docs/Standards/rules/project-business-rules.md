# Project Business Rules

本文档定义 `numberBattle` 项目专用的业务类规范和项目约束。

这里记录的是当前项目独有的实现环境、事实源、业务接入方式和交付要求；不负责定义通用流程。

## 事实源

- 当前项目的运行时实现、配置、Prefab、场景结构，以仓库内现有内容为事实源。
- `Docs/` 下已有专项方案、系统说明、问题分析文档继续保留；涉及具体功能和业务逻辑时，优先引用对应专项文档。
- 若某个业务模块没有单独文档，则以当前仓库中的现有实现和配置为准，不额外创造第二套业务规则。

## 项目实现约束

- 优先复用现有模块、配置结构、Prefab 挂点和交互链路，不为单次需求新增第二套并行系统。
- 修改已有系统时，必须识别并核对受影响的脚本、配置、Prefab、资源和文案。
- 涉及玩法、战斗、数值、UI 表现的改动，默认视为项目专用业务改动，需要结合现有实现验证兼容性。

## 项目验证约束

- 若当前环境可用 Unity MCP，则验证阶段必须优先通过 Unity MCP 执行。
- 至少确认当前项目编译错误为 0。
- 至少读取 Unity 控制台，确认无新增相关错误或阻塞。
- 仅当 Unity MCP 不可用或连接异常时，才允许用本地等价手段临时替代，并在 `VALIDATION_REPORT.md` 中说明原因。

## 构建与发布约束

- 发布前流程必须引用 `Client/Assets/Editor/BuildTool/README.md`，不得另写一套冲突的构建规范。
- 配置、资源、Prefab 的挂载和同步结果属于项目专用交付检查项，不能只做代码编译确认。

## 业务人工门禁

- 体验手感
- 数值平衡
- 文案表达
- 视觉层级与表现质量

## Monetization Tracking Rules

- Any new monetization entry, reward-doubling flow, ad-waiver flow, paid conversion flow, or other commercial feature must ship with business analytics in the same change.
- Business analytics for monetization must cover at least: entry show, user click/trigger, success, and failure. If the entry is not actually visible, it must not report a show event.
- Do not rely only on generic SDK/ad-platform success logs. The business layer must emit its own project event names and business properties so the feature can be analyzed independently.
- Monetization analytics should include enough business context to locate the scenario, at minimum the entry type and the related battle/page/module context. Add error information on failure when available.
- When changing monetization display rules, keep analytics semantics aligned with the final UI behavior. For example, hidden entries must not report exposure, and disabled/completed states must not be reported as fresh entry exposure.
