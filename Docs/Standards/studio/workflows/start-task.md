# Workflow: Start Task

## 目标

为当前项目提供统一任务入口，不让任务在多个文档之间无序跳转。

## 必读顺序

1. `Docs/Standards/rules/AGENTS.md`
2. `Docs/Standards/rules/process-rules.md`
3. `Docs/Standards/rules/project-business-rules.md`
4. 当前文档
5. 对应的 `Docs/Standards/pipeline/*.md`
6. 相关专项文档或现有实现

## 路由

### A. 新功能或新模块

适用：

- 新增系统
- 新增玩法链路
- 新增 UI / 反馈能力
- 新增配置或资源接入链路

进入：

- `pipeline/01-requirement-and-scope.md`
- `pipeline/02-solution-design.md`
- 后续按需要进入 03/04/05/06

### B. 修改已有系统

适用：

- 运行时逻辑改造
- 重构已有模块
- 修复跨模块问题
- 兼容老逻辑的增量扩展

进入：

- `workflows/modify-existing-system.md`

### C. 只做验证或回归

适用：

- 编译检查
- 回归排查
- 发布前验收
- 问题复现与确认

进入：

- `pipeline/06-validation-and-release.md`
- `checklists/regression-check.md`
- `workflows/validation-report.md`

### D. 外部调研或多模型协作

适用：

- 技术选型调研
- 外部资料归纳
- 复杂问题拆解为调研任务

进入：

- `templates/RESEARCH_BRIEF.md`

### E. 性能优化

适用：

- 内存优化
- GC 优化
- 内存泄漏排查
- 资源导入与美术资源优化
- 微信 / 抖音小游戏专项优化
- Hotpath 搜索与 Profiler 定位

进入：

- `workflows/performance-optimization.md`
- `checklists/performance-review.md`
- `../skills/run-performance-audit.md`
