# Pipeline 06: Validation And Release

## 目标

统一实现后的验证、回归、构建和交付流程。

## 流程门禁

- 编译通过
- 关键脚本和场景无报错
- 最小回归集执行完成
- 已知风险和未验证项写入 `VALIDATION_REPORT.md`
- 本次错误修复或功能实现已完成文档归纳

## 项目专用门禁

- 按 `Docs/Standards/rules/project-business-rules.md` 完成项目专用验证。
- 若环境可用 Unity MCP，必须验证编译错误为 0，并检查控制台无新增相关错误。
- 构建发布时，必须引用 `Client/Assets/Editor/BuildTool/README.md` 作为事实源。
- 配置、资源、Prefab 的挂载和同步结果必须纳入交付检查。

## 条件性门禁

- 配置表同步完成
- Prefab/资源挂载已检查
- BuildTool 可构建
- 平台差异项已确认

## 构建与发布

- 本文档定义流程层的检查时机和交付要求。
- 项目专用构建与发布约束以 `rules/project-business-rules.md` 和 `Client/Assets/Editor/BuildTool/README.md` 为准。

## 交付要求

- 输出 `VALIDATION_REPORT.md`
- 明确：
  - 流程验证结论
  - 项目专用验证结论
  - 错误修复归纳或功能实现归纳
  - 通过项
  - 未覆盖项
  - 已知风险
  - 是否需要人工门禁
