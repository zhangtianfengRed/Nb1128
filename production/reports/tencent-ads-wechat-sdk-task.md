# Task

## Summary

- 接入腾讯广告微信小游戏 SDK，并与现有抖音平台逻辑彻底隔离。
- 通过 Unity 源侧 + BuildTool 后处理注入微信导出产物，不直接改动 `WXProj/minigame` 成品目录。
- 打通 IAA 必报事件、OpenID 短连获取、本地存档注册/回流判定与 Editor Mock 隔离。

## Routed Workflow

- `Docs/Standards/studio/workflows/modify-existing-system.md`
- `Docs/Standards/studio/workflows/validation-report.md`

## Governing Standards

- `Docs/Standards/rules/AGENTS.md`
- `Docs/Standards/rules/process-rules.md`
- `Docs/Standards/rules/project-business-rules.md`
- `Docs/Standards/studio/workflows/start-task.md`

## Scope

- In:
  - 微信小游戏腾讯广告 SDK 注入与桥接
  - OpenID 获取与注册/回流判定
  - IAA 必报事件埋点
  - 广告位与道具消耗字段映射
  - Editor 下真实上报隔离
  - 接入说明、任务记录、验证报告
- Out:
  - 运营侧 DataNexus / 微信后台配置
  - 微信与抖音真机回归
  - 线上质量看板验收
  - 分享 / 收藏 / 订阅功能新增

## Risks

- 微信构建注入链路若时序错误会污染 `game.js` 或导致 SDK 初始化缺失。
- OpenID 短连若影响主流程，会造成微信登录时序回归。
- Unity 自动化编译受本机 LicenseClient 环境限制，本次无法获得完整批编译结论。
- `items.item_type` 的部分业务行为当前只能按 `68=其他` 兜底。

## Validation Plan

- 静态检查关键接线、字段来源、平台隔离与构建注入逻辑。
- 尝试 Unity batch compile 验证项目编译。
- 尝试 `dotnet/msbuild` 验证 C# 工程编译可行性。
- 人工执行微信真机联调、抖音回归、微信云测试。
- 运营查看 DataNexus 日志与 T+1 质量看板。

## Human Gates

- 微信真机联调
- 抖音回归
- 微信小游戏云测试
- DataNexus 日志与质量看板验收
