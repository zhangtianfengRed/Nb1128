# Task

## Summary

- 基于 SVN r454 排查并修复：真机进入战斗、任意方式结束并退出后，再打开兵种详情界面时，多处 UI 图片显示为白色。
- 当前首要假设是战斗退出清理错误释放了局外兵种详情仍会复用的共享 Sprite / Texture / Addressables 资源。

## Routed Workflow

- `Docs/Standards/studio/workflows/modify-existing-system.md`
- `Docs/Standards/studio/workflows/performance-optimization.md`
- Stage: `Baseline -> Hotpath Search -> Targeted Profiling -> Optimization Plan -> Validate -> Review -> Promote`

## Governing Standards

- `Docs/Standards/rules/process-rules.md`
- `Docs/Standards/rules/project-business-rules.md`
- `Docs/Standards/project/asset-resource-standard.md`
- `Docs/Standards/project/minigame-optimization.md`
- `Docs/Standards/skills/run-performance-audit.md`

## Scope

- In:
  - 兵种详情 UI 的 Prefab、Sprite、Texture、材质及动态加载/缓存链路。
  - 战斗进入、战斗结束与退出时的资源清理、Addressables/AssetBundle handle 释放和缓存清理。
  - r449-r454 中与兵种/UI 资源归属和加载有关的变更。
- Out:
  - 兵种数值、文案、详情页视觉重做。
  - 与本缺陷无关的全局资源系统重构或包体优化。
  - 未经证据支持的全局禁用资源释放。

## Success Criteria

- 首次打开兵种详情界面显示正常。
- 进入战斗并以任意正常结束路径退出后，再次打开兵种详情界面，背景、面板、按钮、图标等 Sprite 不再变白。
- 修复保留明确、成对且可解释的资源持有/释放关系，不以永久不释放共享资源掩盖问题。
- Unity 项目编译错误为 0，控制台无本改动引入的相关错误。
- 无法自动覆盖的真机视觉结果明确列为人工门禁。

## Risks

- 资源引用计数修正不当可能从“提前释放”转为泄漏。
- 编辑器与真机小游戏的加载/释放时序不同，编辑器验证不能替代真机回归。
- 缓存的 UI Prefab/实例可能继续持有已销毁 Unity Object，单纯重新赋值或重新加载可能掩盖真实所有权问题。
- r449 调整了相关 Addressables 分组，需排除资源被同时打入战斗组与局外 UI 组造成的依赖归属耦合。

## Validation Plan

- 对照截图和 Prefab/代码定位变白的具体 `Image` 与资源来源。
- 静态追踪战斗退出的所有结束路径、资源清理入口、缓存和 Addressables/AssetBundle release 调用。
- 对候选资源核对 Addressables group、bundle 依赖和加载/释放 owner。
- 执行针对性自动化/静态检查，以及可用的 Unity 编译与控制台检查。
- 若当前环境能运行目标小游戏或获得真机包，执行“首次详情 -> 战斗 -> 退出 -> 再次详情”回归；否则登记人工真机门禁。

## Human Gates

- 目标渠道真机按复现路径确认详情页全部图片正常。
- 确认修复后的视觉层级与原始正常状态一致。

## Resolution Status

- SVN 已更新并核验为远端 HEAD r454。
- 根因已确认并完成最小修复：`MainSoliderInfoUI` 不再由主界面专属释放器回收，资源所有权与跨场景静态 `SoliderInfoOverlay` 对齐。
- 静态 ownership、FastMode 与 Packed/PackTogether 生命周期自动门禁均通过；目标渠道真机视觉门禁仍待具备宿主与测试包的设备执行。
