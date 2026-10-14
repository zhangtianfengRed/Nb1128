# Douyin Package Size Performance Report

## Scope

- Summary: 将未引用的 16 张 portrait 美术源图排除出 Unity Player 输入，同时保留 SVN 历史和源文件可编辑性。
- Platform: Douyin / WebGL。
- Module: 主包 `data-package` 所包含的 `Assets/Resources` 资源。

## Baseline Vs After

- Before: Jenkins #29（SVN r467）归档 29.35 MiB；tmg 原始项目 30.604 MB，超过 30 MB 限制。
- Why an earlier build succeeded: Jenkins #27 使用 SVN r462，归档 **27.94 MiB** 并成功；r464 的地图/贴图资源批次带来资源增长，同时误删 Douyin builder 注册。后续 r467 恢复注册后构建才能继续到 tmg 包体门禁，因此“曾成功、后来先报注册错误、修复注册后再报超限”是两个连续但不同的回归。
- Local after-state: 16 张 `*_source.png`（25,674,526 bytes / 24.49 MiB）与 16 个 `.meta` 已从 `Client/Assets/Resources/GUI/{HeroPortrait,TroopPortrait}` 以 SVN move 迁至 `Client/ArtSource/Portraits/{HeroPortrait,TroopPortrait}`，不再参与 Unity 导入或 Player 构建。
- Jenkins #30 after source exclusion: tmg 原始项目为 **30.0837 MB > 30 MB**；相对 #29 的 30.604 MB 实测减少约 **0.5203 MB**，但仍超限 0.0837 MB。
- Jenkins #31 after P8 derivative（SVN r469）: **SUCCESS**；BuildTool `Result=Succeeded`，Douyin `tmg upload OK`，30 MB 门禁通过；归档为 **28.80 MiB**，较 #30 的 28.83 MiB 进一步下降 0.03 MiB。

## Optimization Changes

- 迁移 Hero 源图 6 张：`caocao`、`guanyu`、`jiaxu`、`lvbu`、`zhaoyun`、`zhouyu` 的 `*_source.png` 及 `.meta`。
- 迁移 Troop 源图 10 张：`assassin`、`bow`、`knight`、`mage`、`pao`、`priest`、`shield`、`spear`、`sword`、`tank` 的 `*_source.png` 及 `.meta`。
- 正式 16 张 portrait PNG 及 `.meta` 保持原位，不修改代码、Prefab、构建设置、P8SDK 或 Addressables 配置。
- 保留 `Client/Assets/P8SDK/Scripts/p8sdk-tt-2.0.33.js` vendor 源不变；同 basename 派生物位于 Unity Assets 外的 `Client/BuildInputs/P8SdkDerived/p8sdk-tt-2.0.33.js`，不产生 `.meta`，官方 `P8SDKInitialize` 递归扫描 `Assets/P8SDK` 时仍只看到 vendor 版本。
- 可复现生成入口位于 `production/scripts/p8sdk-derived`；`package.json` 与 `package-lock.json` 将 Terser 精确锁定为 5.46.0，`generate.js` 明确设置 `compress=false`、`mangle=false`，并在写入前后验证源/输出 hash 和 312,697-byte 大小。
- 确定命令：进入仓库根目录后执行 `npm ci --prefix production/scripts/p8sdk-derived --ignore-scripts`，再执行 `npm run verify --prefix production/scripts/p8sdk-derived`。`node_modules` 由 SVN ignore 排除，不纳入提交。
- `P8SdkStreamingAssetsUtility` 仍从 `Scripts` 选最高 SDK 版本；仅当 basename、版本、源 SHA256 和派生 SHA256 均匹配批准值时选择 Assets 外 `BuildInputs/P8SdkDerived` 中的派生物，否则明确失败并在 PlayerBuild 前阻断。复制到产物时 basename 与原加载关系不变。

## Evidence And Validation

- Pre-change reference check: 16 个源图 GUID 在 `Client/Assets` 非 `.meta` 文件中命中 0；代码中的 `Resources.Load` / `*_source` 路径命中 0。
- SVN history: 32 个文件均显示为 `A +` / `moved from`，源路径显示对应 `moved to`。
- Unity compile: `PASS`。Unity 2022.3.52f1c1 以 `-batchmode -nographics -quit -accept-apiupdate` 导入并编译，日志记录 `Application will terminate with return code 0`；`error CS`、`Scripts have compiler errors`、`Compilation failed`、`Fatal Error` 均为 0。
- Pollution check: `PASS`。Unity 验证生成的 6 个未纳管 WX-WASM-SDK `.meta` 已按验证前基线精确清理；用户原有 TapTap Goose 未纳管文件保持不动，未发现其他新增污染。
- Build / upload: Jenkins #31 全链路通过；Unity exit code 0，BuildTool success，Douyin tmg upload OK，Jenkins `Finished: SUCCESS`。
- Third-stage hashes: vendor SHA256 `AF8C7D9C36438419FF35C035A93FF273C4FE9BB828B860E76A6A6B041FB7D477`；generated SHA256 `E7D5AA1A0E68B8E5E9505AF87EE6163BAEADCE15828444F175FD0FAAF00E20BF`。
- JavaScript validation: vendor、derived 与验证脚本 `node --check` 均通过；隔离 VM/stub（非安全边界）执行确认版本同为 2.0.33，`window.P8SDK` 52 个 API key 与 `window.P8LogSDK` 8 个 API key 集合完全一致。
- Utility validation: Unity 2022.3.52f1c1 批处理执行 `BuildTool.Validation.P8SdkGeneratedValidation.Run`，确认从 Assets 外 `BuildInputs/P8SdkDerived` 选择派生物、以原 basename 复制 312,697 bytes，并对源 hash 篡改、派生 hash 篡改、未批准 2.0.34 三种场景全部明确拒绝；还验证 cleanup finalizer 能删除模拟的半写 JS 与 `.meta`。
- Unity compile: 第三阶段验证进程 return code 0；`error CS`、编译失败、fatal 均为 0。
- Third-stage pollution check: Unity 自动生成的 6 个未纳管 WX-WASM-SDK `.meta` 已精确清理；用户原有 5 个 TapTap Goose 未纳管文件未改。

## Regressions Avoided

- 源图移至 Unity `Assets` 外，不依赖 importer 标签、Editor 文件夹规则或构建脚本过滤。
- PNG 与 `.meta` 成对移动并保留 SVN move 历史；若未来需要回溯源图，仍可从 `Client/ArtSource` 查找。
- 正式资源未移动，运行时资源路径和现有 GUID 不变。
- vendor JS 不修改；SDK 升级、源内容变化或派生文件陈旧都会因版本/hash 门禁而失败，不会静默复用旧派生物。派生物不在官方 P8SDK 编辑器工具的递归扫描树中。
- PlayerBuild 对准备失败改为 fail-fast；cleanup finalizer 在 Prepare 的删除、复制与 `AssetDatabase.Refresh` 之前注册。自动测试证明 finalizer 可清除模拟半写文件，但完整 pipeline 异常时是否执行仍依赖 `PipelineRunner.finally`，最终由受控 Jenkins 验证。

## Remaining Risks

- 源图优化实测收益约 0.5203 MB，低于先前估算；P8 派生后的 Jenkins #31 已通过 30 MB 门禁，但 tmg 成功输出未回显精确项目 MB 值，归档实测为 28.80 MiB。
- parse/print 在语法和导出 API 层面等价，但无法证明 SDK 内部所有时序、副作用和宿主 API 行为完全一致。
- hardcoded hash 门禁意味着 vendor SDK 升级必须显式重新生成、复验并更新批准 hash；这是预期的安全阻断行为。
- P8SDK 不是第一优化方案；未经渠道功能回归不得删除或裁剪。

## Human Gates

- Jenkins 同参数全链路构建：`PASS`（#31 / SVN r469）。
- 已记录归档 28.80 MiB 与上传成功；tmg 成功路径未回显精确原始项目 MB 值。
- 对派生 SDK 产物执行启动、登录、支付、广告展示/关闭、统计上报、分享/侧边栏和渠道 SDK 回归，并检查加载顺序与运行时异常。

## Promotion Result

- 当前状态: implementation complete / local validation PASS / independent review PASS / Jenkins #31 PASS。
- 代码与构建输入已提交 SVN r469；Jenkins 30 MB 与上传门禁已完成。
