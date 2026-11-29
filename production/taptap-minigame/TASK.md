# TapTap 小游戏接入

首轮接入官方 Unity 小游戏 SDK 和本地导出入口。TapTap AppID 由后台分配，目前预留为构建参数。打包流程以 [BuildTool README](../../Client/Assets/Editor/BuildTool/README.md) 为准。

主工程移出微信小游戏插件及其 Unity 元文件。抖音与微信宏在 TapTap 构建期间隔离。沿用现有 Addressables 内置构建，在播放器打包后将 SDK 导出的资源按版本部署到 CDN。

验收检查包括 SDK 编译与加载、导出 ZIP 结构和资源完整性，以及 TapTap 客户端扫码后启动、进战和打开卡牌。首次接入只覆盖运行和打包，不包含平台登录、广告或付费。

编辑器恢复目标为解决 TapTap 与抖音 SDK 同时提供 PlayerPrefs 的 CS0433。主工程默认关闭 Standalone 和 WebGL 的 DOUYIN_MINIGAME。验证覆盖截图中的三个报错程序集。
