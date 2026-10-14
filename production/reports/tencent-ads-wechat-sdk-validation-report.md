# Validation Report

## Summary

- 已完成微信专属腾讯广告 SDK 接线、BuildTool 注入、OpenID 短连获取、本地存档注册/回流判定、IAA 事件挂点和 Editor Mock 隔离。
- 自动化编译验证未完成闭环：Unity batch compile 被 LicenseClient 环境阻断，`dotnet/msbuild` 又被 Unity 生成工程的项目引用遍历问题阻断。

## Validation Scope

- 微信专属 SDK 注入链路
- Unity C# -> jslib -> `GameGlobal.dnSDK` 桥接
- 登录 / OpenID / 注册回流逻辑
- 教程、战斗、广告、消耗行为上报挂点
- Editor 隔离和抖音链路静态隔离

## Process Validation

- Executed Checks:
  - 静态阅读关键改动文件并核对调用链
  - 检查 BuildTool 步骤注册与微信构建配置
  - 检查广告位映射、消耗映射和道具统计挂点
  - 尝试 Unity batch compile
  - 尝试 `dotnet build` 与 `dotnet msbuild`
- Result:
  - 静态检查通过
  - 自动化编译未获得最终项目编译结论

## Project-Specific Validation

- Unity MCP compile validation:
  - 未执行成功。MCP 服务连接失败：`http://localhost:6543/mcp`
- Unity MCP console check:
  - 未执行。原因同上
- Config / Prefab / Resource checks:
  - 微信 BuildTool 配置已加入 `TencentAdsInject`
  - 新增 Assets 文件已补 `.meta`
  - 无场景 / Prefab 改动
- Build / release fact source:
  - Unity batch compile 日志：`unity-compile.log`
  - dotnet 诊断日志：`dotnet-build.log`
  - msbuild 诊断日志：`msbuild-compile.log`

## Result

- Pass:
  - 平台隔离策略已落地到代码结构
  - 微信构建注入改为 BuildTool 后处理，不直接维护导出目录
  - OpenID 短连、注册/回流、本地存档字段、Editor Mock 已接入
  - IAA 必报事件与广告位/消耗映射已接入主要业务路径
- Fail:
  - 未完成自动化项目编译验证
  - 未完成微信真机联调、抖音回归、云测试和 DataNexus 验证

## Change Archive

- Feature Implementation Summary:
  - 新增 `TencentAdsMgr` / `TencentAdsBridge` / `TencentAdsBridge.jslib`
  - 新增 `TencentAdsInjectorApi` / `TencentAdsInjectStep`
  - 登录、教程、战斗、广告、商城、宝石、兵种升级链路接入腾讯广告事件
  - 增加 `PlayerVO` 持久化字段支持注册/回流判定
- Bug Fix Summary:
  - 修复微信短连协程对 `OnOpenIdReady` 的重复调用
  - 补齐新增 Unity 资源文件的 `.meta`
  - 将 `items` 序列化改为对象数组，避免字符串数组结构风险
- Impact Scope:
  - 微信小游戏广告与登录链路
  - BuildTool 微信构建后处理
  - 主玩法、广告、商城、宝石、兵种升级相关埋点
- Verification Conclusion:
  - 当前可认为“代码实现完成，自动化验证不充分，需人工回归封口”
- Remaining Items:
  - 微信真机联调
  - 抖音回归
  - 微信小游戏云测试
  - DataNexus 日志与质量看板确认

## Not Covered

- 微信真实构建产物 `game.js` 注入后的运行结果
- 真实 `openid` 获取与断连时序
- 运营后台配置结果
- 分享 / 收藏 / 订阅后续扩展能力

## Known Risks

- Unity LicenseClient 环境问题导致本轮无法完成 batch compile。
- Unity 生成 `.csproj` 在本机 `dotnet/msbuild` 环境下项目引用遍历失败，不能替代 Unity 编译。
- `items.item_type` 对“碎片消耗/宝石分解”等行为仍是 `68=其他` 兜底映射。
- 无独立评审 lane，本次仅做 fallback self-review。

## Human Gates

- Required:
  - 微信真机联调
  - 抖音回归
  - 微信小游戏云测试
  - DataNexus / 微信后台配置与验收
- Status:
  - Pending
