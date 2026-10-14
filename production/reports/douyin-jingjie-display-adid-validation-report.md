# Douyin JingJie Display And AdId Validation Report

## Scope
- 抖音 JingJie BuildTool 配置广告位。
- BuildTool 构建期 AppId 注入。
- `PlatformUINodeVisibility` 运行时 AppId 兜底。
- Loading 场景与 `GamingAdvicePanel` 的 JingJie AppId 显隐规则。

## Checks
- `rg` 核对广告位：
  - `BuildToolConfig_Douyin_JingJie.asset` 为 `kkia7477ac2idjr5rh`。
  - `BuildToolConfig_Douyin.asset` 仍为原 `2a8k2m5g0rjqqih46f`。
- `rg` 核对 AppId 注入代码：
  - `AdRuntimeConfigSync` 写入 `app_id` / `wechat_app_id`。
  - `AdBuildRuntimeConfig` 暴露 `GetAppId()` / `GetWeChatAppId()`。
  - `PlatformUINodeVisibility` 读取构建注入 AppId。
- `rg` 核对显示节点规则：
  - `Loading.unity` 包含 `Douyin JingJie app uses WeChat JingJie icon` 和 `tt490a3fb7d76c738407`。
  - `Loading.unity` 包含抖音 JingJie 使用微信 JingJie 8+ 声明的规则。
  - `GamingAdvicePanel.prefab` 包含抖音 JingJie 使用微信 JingJie 备案声明的规则。
- 编译：
  - `dotnet build Client/Client.sln -nologo -clp:ErrorsOnly`

## Results
- 静态核对通过。
- `dotnet build` 通过：
  - 0 errors
  - 177 warnings
- 独立 review lane 只读复核通过：
  - no blocking findings
  - 确认广告位只改到抖音 JingJie 配置。
  - 确认 `Loading.unity` / `GamingAdvicePanel.prefab` 的 `tt490a3fb7d76c738407` 规则会使用微信 JingJie 节点。
  - 确认构建注入 AppId 可覆盖 Loading 阶段 P8 登录前 AppId 为空的问题。

## Uncovered
- 未启用 Unity MCP，未读取 Unity Console。
- 未执行 Unity Editor Play 模式。
- 未生成并安装抖音 JingJie 真机包。
- 未实际拉起抖音激励广告验证广告位。

## Risk
- 本次修复依赖 BuildTool `Init` 阶段生成 `Resources/Build/ad_runtime_config.json`；绕过 BuildTool 的手工构建仍可能无法获得构建注入 AppId。
- 最终视觉表现仍以真机包为准。

## Manual Gates
- 抖音 JingJie 真机包 Loading 首屏 logo。
- 抖音 JingJie 真机包 8+ / 备案声明等显示节点。
- 抖音激励广告位 `kkia7477ac2idjr5rh` 拉起验证。
