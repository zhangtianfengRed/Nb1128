# Kings League 新角色库

## 编辑器浏览

Unity 打开项目并完成自身导入后，选择菜单：

**Tools → Kings League → 角色动画浏览器**

左侧是 151 组素材，可搜索和按角色、头像、场景、特效分类；右侧直接读取骨骼内的真实动画和皮肤，可切换动作、暂停、调整速度、缩放与镜像。无需进入 Play Mode。选择资源可定位到对应定义文件。

## 游戏角色替换

已将现有 26 类士兵/英雄的蓝红阵营、三个等级，共 156 个加载预制体切换到新素材。加载地址、GUID、业务根、碰撞体和业务挂点保留。技能、数值和配置表保持原值。

新模型的动作通过 `KingsLeagueBattleAnimator` 接回原有动画接口，处理待机、移动、分段攻击、命中回调、攻速、受击、死亡和回池取消。卡牌和其他 UI 预览使用同一套新模型。角色的外观变化不意味着修改其原有兵种或技能规则；原骑乘/攻城单位可能使用新库中的步行外观。

完整角色对应表及各动作、时长和命中时机见项目根目录：

- `production/reports/kings-league-editor-browser-20261020/integration-manifest.json`
- `production/reports/kings-league-editor-browser-20261020/animation-contract.json`

## 目录

- `Library/<name>/`：151 组 HD 骨骼、图集、PNG 和角色定义。原始像素为预乘透明度，纹理保持原值，不进行 alpha 扩边。
- `Roster/`：26 个在用游戏角色的源预制体。
- `Runtime/`：角色定义、渲染和战斗动作适配。
- `LegacySpine36/`：官方 Spine 3.6 C# 核心，独立命名空间 `KingsLeague.Spine36`。
- `Shared/`：专用 PMA 渲染材质和 Shader。
- `Editor/`：角色动画浏览器。

原项目还有 Spine 4.2 接口调用，故保留原插件；新素材由匹配的独立 3.6 核心读取。请使用本工具和新角色定义，不把 3.6 骨骼直接交给 4.2 的 SkeletonDataAsset 导入。

## 验证边界

按用户要求，制作过程中没有启动 Unity、刷新资源、编译 C# 或进入 Play Mode。已做源数据、引用、骨骼解析和独立静态审查。Unity 实际编译、画面、动画播放以及战斗/UI 效果由打开编辑器后的人工验收确认；静态通过不表示这些运行检查已经通过。
