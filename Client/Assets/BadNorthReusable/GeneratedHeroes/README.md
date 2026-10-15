# 组合英雄与动画角色

打开 Unity 菜单 **Tools → Bad North → 英雄创作器**。退出 Play 模式后使用。

窗口默认显示一位已经组合的圆盔英雄。选择肖像样式、原版可选装饰、配色、战斗兵种与装备等级；右侧可切换肖像和动画角色，在动作下拉中播放该兵种的原版动作。

点击“保存肖像和动画角色”，在本目录创建独立文件夹：

- `名字_Animated.prefab`：可直接拖入场景的动画小人，带 `BadNorthCharacter`，引用选中兵种的 PC 控制器与动作。
- `名字_Portrait.prefab`：分层 Sprite 肖像，可继续调整节点。它没有虚构的肖像原生动画。
- `Parts.png` 与 `Materials/`：该英雄独立的战斗外观查表与材质，不改其他角色材质。
- `Recipe.json`：可通过工具重新载入，继续创作。再次保存创建新目录，避免覆盖旧角色。

保存后自动登记到既有 `BadNorthPreview` 角色列表，使用 Previous / Next 查看角色和动作；“定位已保存的角色”会选中动画 Prefab。

如果 `BadNorthPreview` 当前已打开，工具更新内存中的列表并标记场景待保存；保存场景后登记会持久保留。

`PC_Hero_Example` 已提供真实文件：圆盔肖像、精英剑盾动画小人、独立材质与配方，不需要先运行创建器才能查看。

## 可组合范围

肖像使用 PC 的四种 Base（Nun、Helmut、Potter、Steve）及其原有 Pick / Maybe 分支；工具按真实层级显示可选项。颜色挂点来自 `HeroComponentMap` 与 `PsdGroup.spriteRenderers`，没有把任意图片叠到头上。战斗兵种提供民兵、剑盾、弓箭、长矛；各自保留控制器图层及动作列表。

肖像与战斗体共享配色，能对应的 Helmet 选择同步到战斗查表。没有对应战斗 Helmet 的肖像样式使用原 Pointy 模板；面部、发型细节只存在于肖像，不会出现在低分辨率战斗体上。装备等级影响原 Militia / Veteran / Elite 图层；颜色仍可手动调整。工具是当前项目的手工创作器，不复刻原游戏的随机种子、战役特性或升级逻辑。

战斗动画来自 PC 角色，不给静态肖像附加假称“原版”的动作。`BadNorthCharacter.Play(动作名)` 可播放保存小人的动作。接入本项目战斗数值/技能配置属于后续具体角色分配，本工具不自动改配置。

## 验证边界

已离线核对默认例 Prefab 层级、材质/贴图引用、源控制器与动作一致性；按实际编码身体图 + 新 Parts 解码四帧均可见。肖像组合参考图位于 `production/reports/badnorth-pc-20261015/hero-creator/ExamplePortrait.png`。

当前任务未启动 Unity、未编译、未执行窗口点击/保存/重载。首次在 Unity 中仍需检查窗口预览、保存、动画完整播放和场景列表登记。离线图不等于 Unity 运行时验收。

组合查表按原 MonoHero 的 64×126 / PPU 100 矩形烘焙，置于 128×128 查表中，保留原角色编码图和查表寻址。项目的可移植烘焙器使用 alpha-over；原 `Hidden/BlurAlphaBlit` 的后处理源码未在导出文件中恢复，不能宣称边缘滤波逐像素复刻原游戏。
