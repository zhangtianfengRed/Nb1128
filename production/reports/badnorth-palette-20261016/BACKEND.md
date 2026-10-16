# 新组合角色独立色块后端

实现入口：`Client/Assets/BadNorthReusable/Editor/BadNorthColorBlocks.cs`。

`Build(instance, owned)` 读取当前组合实例的真实材质、身体查色图及装备 UV，返回稳定色块列表。`Apply(session, choices)` 只为有显式选择的来源创建新纹理/材质；空选择不更换任何引用。`RegionPreview(slot)` 返回供面板定位的临时部件查色图，调用方负责销毁，不修改角色。

身体覆盖包括静态 Sprite 和控制器所有动画的 Sprite 引用，以编码 RG 双线性插值凸包及查色过滤邻域计算；原 encoded MainTex、B 亮度和 SDF alpha 不改。装备按实际 mesh UV 三角形或动画 Sprite rect 的并集覆盖。当前 PC 角色没有会开启初始禁用 renderer 的动画曲线；当前仅处理启用且活动的可见 renderer。

分区先将高置信颜色以 RGB 距离 0.055 合并压缩噪声，再按四邻域连通区拆分；相同原色的分离区域可独立设置。低 alpha 和过滤边缘 RGB 由相邻区域延伸归属，alpha 原值保留。小区域仍有独立项，面板可折叠，不因隐藏而漏掉白化。

key 包含 renderer 相对路径、材质序号、原内容 SHA、材质查色参数/原乘色和连通区域成员 hash；装备还包含源纹理 GUID/mesh GUID。身体内容相同的瞬态 composed 与保存 Parts 不因 importer GUID 有无而改变 key。数值用 InvariantCulture。替换相同布局但不同内容素材不会误命中旧配方。

显式改色使用新色乘原区域的中性亮度比例，不乘原 hue。显式白色即使等于代表色也会中和整个区域；恢复原色应删除对应 choice。原材质/Sprite/均匀顶点 RGB 因子折入新纹理，alpha 因子保留。新 Sprite 材质使用独立 `ColorBlockSprite.shader`，原图只提供 alpha；身体和 mesh 继续使用原 shader 的副本。

限定当前项目 Gamma 颜色空间；Linear 会明确拒绝，未声称跨色彩空间等价。多纹理 Sprite 装备动画、非均匀 mesh 顶点色会提示并保留原图。阴影和程序化旗面不纳入此查色分区，旗面仍使用既有旗形/颜色/纹章控件。旧角色、Priest、用户作品和原素材不做迁移。所有新临时 Texture/Material/Mesh 均交给调用方 owned 保存或释放。

验证数量、镜像图与保护哈希由本目录独立验证报告记录。未启动 Unity 或运行编译，CPU 镜像与静态检查不等同 Unity 视觉验收。

## 持久示例

`GeneratedHeroes/Palette_Demo/Palette_Demo_Animated.prefab` 复制已有 Standard 英雄的完整动画结构，只替换身体材质为独立副本及 RGBAFloat 查色图。原查色图 191 个连通 seed 区中，最大区域（1629 seed pixels）改为 cyan；其余 RGB 及全部 alpha 保留。`Recipe.json` 为 v4，key 已由 hero lane 独立计算交叉核对。

生成命令：`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe production/scripts/badnorth-palette-demo.py`。该命令依赖 Pillow/NumPy 和 palette verifier 模型，目标目录已存在即拒绝覆盖。RGBAFloat YAML 数据长度、float32 alpha 及 GUID 闭包见 `palette-demo-validation.json`。这是离线序列化实例，尚无 Unity 导入/实际保存测试；不称为已执行 Editor Save。

按用户持续要求，示例已追加至旧 Preview 最后一项（24→25），root fileID 为 `1709254077376921`。仅新增一行，删除该行可逐字节恢复原 scene；基线见 `preview-before-palette-demo.unity`，结果见 `preview-palette-demo-validation.json`。也可通过组装器打开/另存新作品。
