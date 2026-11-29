# TapTap 小游戏接入验证

- 主工程已导入官方 `com.taptap.minigame` 2.0.21。微信 SDK 与根目录元文件位于本目录的 `removed-plugins`，WeChat 构建入口在缺少 SDK 时会明确报错。
- Unity MCP 在当前会话不可用。使用 Unity 2022.3.62f3 批处理切到 WebGL 并调用 SDK 验证入口。Unity 返回 0，日志无 C# 编译错误。验证后复查了原 WebGL 和 Standalone 编译宏恢复。
- 首次编译暴露了已废弃的 Build Report Inspector 预览版调用与当前 Unity 不兼容。移除该可选编辑器包后重跑通过。
- 独立复查核对了 SDK 导出成员、同步导出流程、微信备份和现有抖音 JS 库的导出名。
- 现阶段缺少小游戏 AppID，未执行正式 ZIP 导出、资源上传和客户端扫码验证。TapTap 平台登录、广告、支付和云存档属于后续接入。现有 WebGL 广告模拟会直接完成奖励流程，发布前需按产品要求验证。
- 真机门禁覆盖首次启动、资源下载、战斗和卡牌打开及体验。构建入口与资源部署步骤见 [BuildTool README](../../Client/Assets/Editor/BuildTool/README.md)。

## PlayerPrefs 编译冲突

- Standalone 与 WebGL 默认关闭 DOUYIN_MINIGAME，使抖音 ttsdk.dll 的导入约束失效。独立复查通过。
- Unity MCP 不可用，批处理启动时报告工程已被另一 Unity 实例占用。用 Unity 自带 Roslyn 重放受影响程序集的 Bee 编译参数，移除抖音宏和 ttsdk.dll 引用，保留 TapTap 引用。AllIn1SpriteShaderAssembly.Editor、Unity.Addressables.Editor、Unity.VisualScripting.Core 均返回 0。
- 整工程重编译及控制台零错误待当前编辑器刷新确认。本次配置修复无主观验收项。抖音打包入口会重新启用该宏，应使用独立 SDK 配置。

## Bee 编译后端中断

- 18:32 的 Editor.log 显示 Bee 在启动 Roslyn 编译进程时收到 Windows 错误 1455，随后报告缺少 BuildFinishedMessage。1455 表示系统提交内存不足，通常与分页文件容量有关。
- 复查本次 Bee 生成的 AllIn1SpriteShaderAssembly.Editor.rsp，保留了 TapTap 编辑器 DLL 引用，已经没有 ttsdk.dll 引用。该轮编译中断，WebGL 全量编译仍待重试。
