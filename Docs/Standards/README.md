# numberBattle Standards

本目录定义 `numberBattle` 的统一研发流程体系，目标是给当前 Unity 项目提供可执行、可交接、可验证的标准化工作方式。

它沿用统一的 Standards 目录分层方式，但只保留当前项目需要的流程骨架，不继承其他项目的品类特有流程。

## 目录结构

```text
Docs/Standards/
├─ README.md
├─ rules/
│  ├─ AGENTS.md
│  ├─ process-rules.md
│  ├─ project-business-rules.md
│  └─ CODEX.md
├─ pipeline/
│  ├─ 01-requirement-and-scope.md
│  ├─ 02-solution-design.md
│  ├─ 03-runtime-implementation.md
│  ├─ 04-content-and-config.md
│  ├─ 05-ui-and-feedback.md
│  └─ 06-validation-and-release.md
├─ studio/
│  ├─ README.md
│  ├─ workflows/
│  │  ├─ start-task.md
│  │  ├─ modify-existing-system.md
│  │  ├─ validation-report.md
│  │  └─ human-handoff.md
│  ├─ roles/
│  │  ├─ orchestrator.md
│  │  ├─ unity-implementation.md
│  │  ├─ content-config.md
│  │  └─ validation-release.md
│  ├─ checklists/
│  │  ├─ pre-task.md
│  │  ├─ pre-delivery.md
│  │  └─ regression-check.md
│  └─ templates/
│     ├─ TASK.md
│     ├─ WORKFLOW.md
│     ├─ VALIDATION_REPORT.md
│     └─ RESEARCH_BRIEF.md
```

## 使用方式

1. 先读 `rules/AGENTS.md`。
2. 再读 `rules/process-rules.md`，确认通用流程要求。
3. 再读 `rules/project-business-rules.md`，确认当前项目专用业务约束。
4. 再读 `studio/workflows/start-task.md`，判断当前任务属于哪条流程。
5. 根据任务类型进入对应 `pipeline/` 阶段文档。
6. 需要跨会话、多阶段推进时，创建并维护 `WORKFLOW.md`。
7. 涉及实现、验证或交付的任务，必须有 `TASK.md` 和 `VALIDATION_REPORT.md`。

## 与现有文档的关系

- `Docs/` 下已有专项方案文档继续保留。
- 本目录负责定义“什么时候写、写什么、如何校验、如何交接”，不替代专项方案本身。
- 构建与平台发布的项目特化细节，以 `Client/Assets/Editor/BuildTool/README.md` 为事实源，在 `06-validation-and-release.md` 中引用，不另起一套规则。

## 核心原则

1. 规则按两层管理：`rules/process-rules.md` 负责流程性规范，`rules/project-business-rules.md` 负责项目专用业务规范。
2. 先明确范围、风险和最小验证集，再进入实现。
3. 任何实现交付都要附带验证结论和已知风险。
4. 体验、视觉、文案、数值等主观项必须显式标注人工门禁。
