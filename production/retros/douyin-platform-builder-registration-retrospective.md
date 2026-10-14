# Douyin Platform Builder Registration Retrospective

## What Worked

- 从 CI manifest 的 `InitFailed` 和 `No platform builder registered for Douyin.` 直接定位平台注册表，避免被后续通知 404 和旧版 `Editor.log` 干扰。
- 对照 SVN r463、r464、r466 精确确认删除发生版本，并在 r466 上实施最小 6 行恢复。
- 使用 Unity 2022.3.52f1c1 批处理编译、三平台静态映射断言和独立审查形成互补证据，同时避免触发 CDN 或平台上传。

## What Failed Or Slowed Work Down

- r464 是包含大量贴图、地图、Prefab、配置和代码的宽范围提交，`PlatformBuilderRegistry.cs` 的无关删除没有在提交说明中体现，导致缺陷直到 CI 构建才暴露。
- CI 使用 `-logFile -` 将日志写到标准输出，却在失败后查找不存在的 `ci-build.log` 并回退读取旧 Unity 2022.3.10 的 `Editor.log`，增加了诊断噪声。
- BuildTool 目前没有直接覆盖 `PlatformBuilderRegistry.TryCreate` 的可执行单元测试，只能使用静态映射断言作为本次最小替代。

## Reusable Learning

- 调查历史修改原因时应同时核对提交说明、完整变更范围和配套改造；若三者不一致，只能给出证据强度明确的推断，不能把操作者动机写成事实。
- 平台注册表属于构建入口，后续建立 BuildTool 测试程序集时应覆盖每个平台到具体构建器的映射及未知平台错误路径。
- CI 归档日志路径应与 Unity 的 `-logFile` 参数一致，避免失败后引用陈旧的全局 Editor 日志。

## Promotion Recommendation

- No standard change needed。
- 现有 `Docs/Standards` 已要求 BuildTool 以 README 为事实源、编译验证、控制台检查和独立审查；本次无需新增重复规则。
- 可复用但尚未实施的改进列为后续工程项：增加平台注册表单元测试，并修正 Jenkins 日志落盘/归档一致性。
