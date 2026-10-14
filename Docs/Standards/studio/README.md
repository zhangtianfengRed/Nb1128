# Studio Layer

`Docs/Standards/studio/` 是当前项目的任务协作层。

它补充主流程，但不替代：

- `rules/AGENTS.md` 仍然是项目级规则入口。
- `pipeline/` 仍然是研发主流程。
- `studio/` 负责任务路由、角色分工、交接格式、检查清单和模板。

## 结构

- `workflows/`：任务路由和协作流程
- `roles/`：固定角色职责
- `checklists/`：执行前、交付前、回归检查清单
- `templates/`：标准任务、进度、验证、调研模板

## 使用方式

从 `workflows/start-task.md` 开始，根据任务类型进入对应流程。
