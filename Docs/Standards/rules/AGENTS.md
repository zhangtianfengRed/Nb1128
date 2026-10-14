# AGENTS

本文档是 `numberBattle` 的规则入口，不直接承载完整规则正文。

## 规则分层

- `Docs/Standards/rules/process-rules.md`
  - 负责项目通用的流程性规范。
  - 管理任务进入、产出物、验证、交付、归档、人工门禁等流程要求。
- `Docs/Standards/rules/project-business-rules.md`
  - 负责当前项目专用的业务类规范。
  - 管理现有实现事实源、项目专用验证要求、BuildTool、配置/Prefab/资源约束等内容。

## 使用要求

- 不要把流程规则和项目业务规则写在同一份规则正文里。
- 修改流程规范时，更新 `process-rules.md`。
- 修改项目专用约束时，更新 `project-business-rules.md`。
- `pipeline/` 和 `studio/` 只做路由、阶段说明和执行模板，不重复维护规则正文。

## 推荐阅读顺序

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/process-rules.md`
3. `Docs/Standards/rules/project-business-rules.md`
4. `Docs/Standards/studio/workflows/start-task.md`
5. 对应的 `Docs/Standards/pipeline/*.md`
6. 任务相关的现有 `Docs/*.md` 专项文档
