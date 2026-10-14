# Douyin Platform Builder Registration Validation Report

## 验证范围

- SVN r466 上 `PlatformBuilderRegistry` 的 Douyin 注册回归修复。
- Douyin、WeChat、WebGL 三个平台名称与构造器映射完整性。
- Unity Editor 项目脚本导入与编译。
- 工作副本污染、上传/发布副作用和最终差异。

## 已执行检查与结果

### Gate 汇总

- Gate 0（编译）：`PASS`。Unity 2022.3.52f1c1 批处理编译成功，返回码 0，无 C# 编译错误。
- Gate 1（单元测试）：`NOT RUN`。当前 BuildTool 没有可直接调用内部 `TryCreate` 的现成测试程序集；以三平台静态映射断言替代并明确保留缺口。
- Gate 2（交叉验证）：`PASS`。对照 r463 正确实现、r464 精确删除差异和 r466 CI 失败信息，确认恢复内容与原注册边界一致。
- Gate 3（统计门禁）：`NOT RUN / NOT APPLICABLE`。本次为 Editor BuildTool 路由修复，不涉及生成器或玩法统计指标。

### 1. SVN 基线与更新

- `PASS`：更新前工作副本为 r454，`svn status` 仅包含 5 个既有未纳管 TapTap Goose 文件。
- `PASS`：`svn update` 无冲突完成，工作副本更新到 r466。
- `PASS`：r464 删除了 Douyin 分支，该缺陷延续至 CI 使用的 r466；`svn cat -r 463` 显示删除前的正确分支为 `Douyin` -> `new DouyinPlatformBuilder()`。
- `PASS`：既有未纳管 TapTap Goose 文件未被编辑，最终仍保持未纳管状态。
- `PASS`：r464 提交说明为“贴图替换；15张地图随机选取”，完整变更以地图、贴图、战斗资源和配置为主；没有平台注册改造说明，也未删除 `DouyinPlatformBuilder` 实现。现有证据支持“无关改动混入/误提交”的高概率判断，但不足以证明操作者主观动机。

### 2. 源代码静态断言

- `PASS`：`Douyin` -> `DouyinPlatformBuilder` 完整分支出现 1 次。
- `PASS`：`WeChat` -> `WeChatPlatformBuilder` 完整分支出现 1 次。
- `PASS`：`WebGL` -> `WebGLPlatformBuilder` 完整分支出现 1 次。
- `PASS`：最终 `svn diff` 的行为代码仅增加 6 行 Douyin 注册分支，未改变 WeChat、WebGL 或未知平台错误路径。

### 3. Unity MCP / 等价 Unity 验证

- Unity MCP：`NOT AVAILABLE`。当前会话的可调用工具中没有 Unity MCP，因此按项目规则使用本机匹配版本替代。
- Unity executable：`D:\Unity\Unity2021.3.16\2022.3.52f1c1\Editor\Unity.exe`。
- Project：`I:\Project\numberBattle\Client`。
- Mode：`-batchmode -nographics -quit -accept-apiupdate`；未调用 BuildTool。
- Log：`C:\Users\Administrator\AppData\Local\Temp\numberBattle-douyin-registry-validation-20260804.log`。
- `PASS`：日志记录 `Tundra build success (52.82 seconds)`。
- `PASS`：日志记录 `Application.AssetDatabase Initial Refresh End`。
- `PASS`：日志记录 `Exiting batchmode successfully now!` 和 `return code 0`。
- `PASS`：日志扫描未发现 `error CS`、`Scripts have compiler errors`、`compilation failed`、`Fatal Error`、`Aborting batchmode` 或异常终止。
- `PASS`：未执行完整 BuildTool、真实 CDN 上传、平台上传或发布。

### 4. 污染门禁

- Unity 批处理生成了 6 个未纳管 WX-WASM SDK `.meta` 文件；验证后已按精确路径清理。
- `PASS`：最终 `svn status` 中没有 Unity 验证新增的 `.meta`、ProjectSettings 或资源改动。
- `PASS`：没有执行 `svn commit`。

## 提交前改动清单

- Versioned modification：`Client/Assets/Editor/BuildTool/Adapters/PlatformBuilderRegistry.cs`
- Versioned modification：`production/session-state/active.md`（流程状态记录）
- New（本任务报告）：
  - `production/reports/douyin-platform-builder-registration-task.md`
  - `production/reports/douyin-platform-builder-registration-validation-report.md`
- New（本任务回顾）：
  - `production/retros/douyin-platform-builder-registration-retrospective.md`
- Excluded（任务前已存在、保持原样）：5 个 TapTap Goose 迁移文件。

## 错误修复归纳

- 做了什么：在平台注册表中恢复 Douyin 的大小写不敏感匹配和 `DouyinPlatformBuilder` 构造。
- 修了什么：修复 r464 删除 Douyin 注册且缺陷延续至 CI 使用的 r466，导致 BuildTool 初始化抛出 `No platform builder registered for Douyin.` 的回归。
- 影响范围：仅 Unity Editor BuildTool 的平台构建器选择；不改变各构建器实现和运行时玩法。
- 验证结果：三平台静态映射断言通过；Unity 2022.3.52f1c1 项目导入/编译成功并正常退出；污染已清理。

## 未覆盖项与已知风险

- 未执行 CI 上的完整 Douyin 构建、CDN 上传、平台上传或归档；这是为了遵守本任务的副作用边界。
- 本机编辑器编译证明类型与项目脚本可编译，但不能替代 macOS CI 环境、渠道 SDK 和凭据的完整发布验证。
- 注册方法没有独立单元测试；本次使用精确静态断言固化三个现有映射，后续可在 BuildTool 测试体系建立后补充可执行路由测试。

## 人工门禁

- 本修复不改变体验、数值、文案或视觉，无相关主观验收门禁。
- 发布负责人仍需在受控 CI 中执行一次禁用上传副作用的 Douyin 初始化/构建门禁，确认不再出现平台注册错误；真实上传和上线决策由人工发布流程负责。

## 标准沉淀复核

- 结论：本次无需修改项目或仓库标准。
- 原因：现有 BuildTool 事实源、编译门禁、独立审查和发布门禁已经覆盖正确流程；本次暴露的是大提交夹带无关文件与注册表缺少可执行单元测试，属于后续测试建设项，不需要再创建一套重复规则。
