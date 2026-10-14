# Douyin JingJie Display And AdId Task

## Request
- 抖音 JingJie 包需要使用和微信 JingJie 包相同的 Loading 界面 logo。
- 其他由平台/AppId 控制的显示节点也需要命中 JingJie 规则。
- 抖音 JingJie 包激励广告位 ID 改为 `kkia7477ac2idjr5rh`。

## Scope
- BuildTool 抖音 JingJie 配置：
  - `Client/Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin_JingJie.asset`
- BuildTool 运行时配置注入：
  - `Client/Assets/Editor/BuildTool/Core/AdRuntimeConfigSync.cs`
  - `Client/Assets/Src/Game/Modules/Ad/AdBuildRuntimeConfig.cs`
- 平台 UI 节点显隐：
  - `Client/Assets/Src/Game/Modules/Com/Platform/PlatformUINodeVisibility.cs`
- 静态核对资源：
  - `Client/Assets/Scenes/Loading.unity`
  - `Client/Assets/Resources/Prefab/Com/GamingAdvicePanel.prefab`

## Findings
- `Loading.unity` 已存在 `tt490a3fb7d76c738407` 的 AppId 规则：
  - 默认抖音 icon 在抖音 JingJie AppId 下隐藏。
  - 微信 JingJie icon 在抖音 JingJie AppId 下显示。
  - 默认 12+ 声明在抖音 JingJie AppId 下隐藏。
  - 微信 JingJie 8+ 声明在抖音 JingJie AppId 下显示。
- `GamingAdvicePanel.prefab` 已存在 `tt490a3fb7d76c738407` 的 AppId 规则：
  - 默认抖音备案声明在抖音 JingJie AppId 下隐藏。
  - 微信 JingJie 备案声明在抖音 JingJie AppId 下显示。
- 运行时 AppId 此前主要依赖 P8 登录回调写入；Loading 场景早于 P8 登录，可能在首屏应用规则时拿不到 AppId。

## Implementation
- `AdRuntimeConfigSync` 在构建注入的 `Resources/Build/ad_runtime_config.json` 中增加：
  - `app_id`
  - `wechat_app_id`
- `AdBuildRuntimeConfig` 增加读取方法：
  - `GetAppId()`
  - `GetWeChatAppId()`
- `PlatformUINodeVisibility` 在运行时 AppId 和 provider 之后，读取构建注入的 AppId 作为兜底，保证 Loading 阶段也能命中抖音 JingJie AppId 规则。
- `BuildToolConfig_Douyin_JingJie.asset` 的 `douyinRewardedAdId` 改为 `kkia7477ac2idjr5rh`。

## Non-Goals
- 不改 `Loading.unity` 和 `GamingAdvicePanel.prefab` 的节点规则 YAML；现有规则表达的目标行为已经正确。
- 不改默认抖音包广告位。

## Manual Gate
- 需要抖音 JingJie 真机包确认：
  - Loading logo 使用微信 JingJie logo。
  - 8+ / 备案声明等 JingJie 显示节点与微信 JingJie 包一致。
  - 激励广告拉起使用新广告位 `kkia7477ac2idjr5rh`。
