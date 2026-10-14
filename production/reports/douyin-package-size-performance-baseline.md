# Douyin Package Size Performance Baseline

## Task

- Summary: 修复抖音小游戏 Jenkins #29 因原始项目体积 `30.604 MB > 30 MB` 被 tmg 拒绝的问题。
- Scope: 抖音 WebGL 主包；仅处理 `Resources/GUI/HeroPortrait` 与 `Resources/GUI/TroopPortrait` 中未被引用的 `*_source.png` 美术源图。
- Target platform / build target: Douyin / WebGL。
- Device / scene: 不涉及运行时设备或单一场景；本次指标为上传项目与归档包体。

## Baseline Metrics

- Jenkins #22，SVN r446：归档 `tar.gz` 为 **25.58 MiB**，构建与 tmg 上传成功。
- Jenkins #29，SVN r467：归档 `tar.gz` 为 **29.35 MiB**；tmg 按原始项目口径报告 **30.604 MB > 30 MB**，上传失败。
- #29 Jenkins workspace 主要文件分布：
  - `data-package/f5ac06c5fd984f23.webgl.data.unityweb.bin.br`: 21.21 MiB
  - `wasmcode/b49553dfc5c1ef12.webgl.wasm.code.unityweb.wasm.br`: 7.72 MiB
  - `webgl.framework.js`: 476.44 KiB
  - `images/background.png`: 264.98 KiB
  - `images/unity_logo.png`: 3.74 KiB
  - `StreamingAssets/__cp_js_files/p8sdk-tt-2.0.33.js`: 687.75 KiB
  - `StreamingAssets/__cp_js_files/p8sdk-bridge.js`: 10.67 KiB
  - `StreamingAssets/aa/catalog.json`: 211.43 KiB
  - `StreamingAssets/aa/settings.json`: 3.87 KiB
- 16 张 `*_source.png` 原始文件合计 **25,674,526 bytes（24.49 MiB）**，位于 Unity `Assets/Resources` 时会参与 Unity 资源导入及 Player 打包。
- 基于当前 WebGL 压缩产物的专项估算，移除这批源图预计可从 WebGL 主包减少约 **0.8125 MiB**；该值不是 Jenkins 实测结果，最终以同配置重构建为准。
- 当前仅比 tmg 30 MB 阈值超出 0.604 MB，预计收益可能使上传过线，但余量较薄。

## Hotspot And Decision

- 首要热点是 `data-package`（21.21 MiB），且 16 张源图位于 `Resources`、无运行时引用，属于可安全排除的冗余 Player 输入。
- 16 个源图 GUID 在 `Client/Assets` 的非 `.meta` 文件中引用数均为 0；代码搜索未发现 `Resources.Load` 或其他 `*_source` 路径加载。
- P8SDK 两个脚本合计约 698.42 KiB，但 SDK 是渠道集成能力，移除或裁剪可能改变渠道行为，因此不是第一方案。
- 正式 portrait 文件与其 `.meta` 保持不动，避免运行时视觉和 GUID 关系变化。

## Budget And Validation Plan

- Gate 0: 保留 SVN 历史，将 16 张源图及各自 `.meta` 移至 Unity `Assets` 外的 `Client/ArtSource/Portraits`。
- Gate 1: 验证 Unity 2022.3.52f1c1 批处理编译返回 0，且无新增 C# 编译错误。
- Gate 2: 核对 SVN move、正式 portrait 完整性、引用复查和工作副本污染。
- Gate 3: Jenkins 使用与 #29 相同配置重建，记录归档 `tar.gz`、原始项目体积和 tmg 上传结果。
- Follow-up: 若 tmg 上传通过但归档仍大于 29 MiB，评估 `stripEngineCode` 开/关 A/B；在真实数据证明必要前不改 SDK、构建设置或运行时资源策略。

## Evidence References

- Jenkins #22 / #29 日志与 workspace 文件统计（主代理调查证据）。
- `Client/Assets/Resources/GUI/HeroPortrait`
- `Client/Assets/Resources/GUI/TroopPortrait`
- `production/reports/douyin-package-size-performance-report.md`
