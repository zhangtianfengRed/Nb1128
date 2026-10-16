# 贴图替换后端交接

已冻结 `Client/Assets/BadNorthReusable/Editor/BadNorthTextureOverrides.cs`。组装器在旧染色与 palette 兼容重建之后调用 Build / Apply，单部件替换优先显示。Preview / Export 返回替换后的当前有效图片；清除选择恢复原图。

- 身体只开放实际 `_PartTex` 外观图；编码身体 `_MainTex`、原动作帧、形状 SDF alpha 不替换。
- 组合头套来自 Compose 中选中 Helmet 后代的真实逐像素 alpha 贡献遮罩。头套与衣甲分别导出裁切图，合并至同一私有 lookup，保留原 alpha。没有可靠头遮罩的原生样本不提供虚构头套入口。
- 普通盾/武器保持原 UV。提示“按原图布局绘制，部分表面共用纹理。”并非独立正面展开。
- 已知 Curated 常量 UV / 1×1 自制武器，只有选图时才克隆 mesh，按几何两个主轴生成稳定 UV 和 256² 编辑图；不改顶点、三角形、变换或原 mesh。普通有效 UV 不重铺。
- 替换图须先导入 Assets，尺寸相符。PNG/JPEG 只读解码，不改原 importer；可读 RGBAFloat `.asset` 亦支持。输入 alpha 不覆盖原形状。
- Save 在 owned 资源持久化后调用 SavedChoices，配方保存本次作品私有裁切输入的 GUID；完整材质输出单独保存。另存会再次克隆，避免外部图片或旧作品后续修改串改。
- 默认未选择图片不克隆/改写原外观。现实现限定当前 Gamma 项目；PNG 导出会将超出 0–1 的 HDR RGB 截断并量化至 8 位，界面给出提示。导出拒绝覆盖已存在文件。

新增 helper/meta 与报告脚本为本 lane 所有；Creator/Store/UI 由 hero_editor lane 接线。没有启动 Unity、编译或执行 Unity 保存验收。

# 验证

执行：

`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe production/scripts/badnorth-texture-mask-verify.py`

依赖 NumPy、Pillow。脚本仅写本报告目录，不写 Assets。5 种真实 Helmet（Pointy/Kettle/Square/Beanie/Round）的贡献遮罩验证通过：头套单改、衣甲单改、同时修改均逐值保持原 alpha 与未选区域；两个独立裁切输入重载后合并与一次处理结果完全相同。结果：`texture-head-body-mask-results.json`，图：`texture-head-body-mask-fixture.png`。

独立审查另有 12 原盾实际三角 UV 花纹采样和 12 定制 mesh 主平面 UV 检查：`reviewer-shield-uv-results.json` / `reviewer-uv-checker-results.json`。这类数学与离线图证据不等于 Unity 渲染或保存实测。
