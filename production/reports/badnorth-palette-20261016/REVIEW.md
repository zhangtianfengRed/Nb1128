# Independent review — palette replacement

结论：当前版本静态代码与离线证据验收通过，无已确认的剩余阻断问题。审查者独立于实现者；未启动 Unity、编译、运行 Editor Save 或执行 GPU shader，不能据此称 Unity 运行验收通过。

## 范围与已解决问题

- 新建 v4 使用实际连通色区替换；旧 v1–3 保留旧乘色，显式转换后以当前外观为默认。空 choices 不分配替换纹理，保持原始资源。旧作品和 BattleUnitTint 玩法规则未改。
- 解决了按位置生成 key 导致跨外观串色的问题：包含源内容、采样参数、色因子与区域信息；装备额外包含纹理/mesh GUID。身体不依赖瞬态纹理 GUID，避免 composed 保存后失配。
- 解决显式白色等于代表色时被跳过的问题（Tank 曾暴露该回归）。所有显式选择均替换整区；“原”通过删除 choice 恢复，不能用代表色代替。
- Save 仅重映射仍引用 composed 的 owned 材质槽，不覆盖已调色 lookup；先持久化纹理/mesh，后材质，最后 prefab。Clear 不销毁持久化资产。
- 身体使用静态及全部 controller sprite 帧覆盖；独立 inventory 覆盖 13 原生族。现有 PC clips 未发现会覆写 RGB/Tint/显示状态的对应曲线。装备使用真实 UV，未支持的多纹理换帧/不均匀顶点色明确警告，不冒称通用支持。
- 色块很多时常用/细节分组和定位图保留全部槽；名称按实际来源，不伪称固定皮肤/衣服语义。

## 独立验证

- `reviewer_protection.py`：6062 旧资产仅 Preview 场景发生变化；50 旧 JSON 全部保持原哈希。`reviewer_demo.py` 对任务开始时独立场景副本验证，唯一差异恰好为追加一行 Palette_Demo 引用。GeneratedHeroes/README.md 为另行授权文档更新，不计作资源原封不动声明。
- `reviewer_fixture_images.py`：直接读取 15 张已保存身体对照图，白化可见像素 RGB 三通道相同，单区红色无旧底色 G/B。结果在 `reviewer-rendered-fixture-colors.json`。这是独立读取离线图片，不是 Unity 截图。
- 实现模型 `palette-model-results.json` / 装备结果合计 48 案例覆盖原生、组合、legacy tint 和 23 装备选项；默认恒等、alpha、非选区隔离及白化模型通过。模型方法与 C# 静态对照，未将 Python 执行当作 C# 执行。
- `reviewer_demo.py` 直接解码实际保存的 PaletteLookup.asset：RGBAFloat 262144 字节，128×128，alpha 与源 Parts 逐 float32 相等；1630 改色像素与目标 RGB 比例最大误差 8.03e-8。源内容 identity 与配方 key 一致，texture → material → prefab 持久引用成立。见 `reviewer-demo-results.json`。
- `reviewer_border_probe.py` 对 Standard 全 86 帧的编码像素中心做残色探测通过；它不是所有子像素/导数抗锯齿的穷尽证明。

## 明确限制

当前只支持项目现用 Gamma 色彩空间，Linear 会明确拒绝；新色块 shader 的实际 GPU/导入效果及编辑器保存、关闭窗口后重开流程仍需 Unity 验收。离线 Demo 为序列化示例，不是 Editor Save 执行证据。色区来自近色聚类与连通性，细节可能产生小槽；目标色保留中性明暗而不是强制每像素同一个 RGB。旗面已有单独配色流程，本功能未改旧旗面或 Priest 资源。
