# TapTap 小游戏接入验证

- 主工程已导入官方 `com.taptap.minigame` 2.0.21。微信 SDK 与根目录元文件位于本目录的 `removed-plugins`，WeChat 构建入口在缺少 SDK 时会明确报错。
- Unity MCP 在当前会话不可用。使用 Unity 2022.3.62f3 批处理切到 WebGL 并调用 SDK 验证入口。Unity 返回 0，日志无 C# 编译错误。验证后复查了原 WebGL 和 Standalone 编译宏恢复。
- 首次编译暴露了已废弃的 Build Report Inspector 预览版调用与当前 Unity 不兼容。移除该可选编辑器包后重跑通过。
- 独立复查核对了 SDK 导出成员、同步导出流程、微信备份和现有抖音 JS 库的导出名。
- 现阶段缺少小游戏 AppID，未执行正式 ZIP 导出、资源上传和客户端扫码验证。TapTap 平台登录、广告、支付和云存档属于后续接入。现有 WebGL 广告模拟会直接完成奖励流程，发布前需按产品要求验证。
- 真机门禁覆盖首次启动、资源下载、战斗和卡牌打开及体验。构建入口与资源部署步骤见 [BuildTool README](../../Client/Assets/Editor/BuildTool/README.md)。
