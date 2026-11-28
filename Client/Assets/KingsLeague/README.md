# Kings League 新角色库

## 编辑器浏览

Unity 打开项目并完成自身导入后，选择菜单：

**Tools → Kings League → 角色动画浏览器**

左侧是 151 组素材，可搜索和按角色、头像、场景、特效分类；右侧直接读取骨骼内的真实动画和皮肤，可切换动作、暂停、调整速度、缩放与镜像。无需进入 Play Mode。选择资源可定位到对应定义文件。

## 游戏角色替换

已将现有 26 类士兵/英雄的蓝红阵营、三个等级，共 156 个加载预制体切换到新素材。加载地址、GUID、业务根、碰撞体和业务挂点保留。技能、数值和配置表保持原值。

新模型的动作通过 `KingsLeagueBattleAnimator` 接回原有动画接口，处理待机、移动、分段攻击、命中回调、攻速、受击、死亡和回池取消。卡牌和其他 UI 预览使用同一套新模型。角色的外观变化不意味着修改其原有兵种或技能规则；原骑乘/攻城单位可能使用新库中的步行外观。

当前 26 个兵种共使用 19 个素材角色。2026-10-25 按用户认可的候选替换了十个红框角色，骑兵允许使用无坐骑的重甲外形。当前十项增量映射与源动作证据见 `production/reports/role-replacement-20261025/bindings-manifest.json`、`source-validation.json` 和 `VALIDATION_REPORT.md`；其余十六个兵种保持原选择。英雄在初始归一化之前选择明确的 tier 皮肤；基础职业禁用源素材中默认同时叠加的 33 个可选头脸装饰槽，保留职业自身头部和武器。

枪兵采用 Philippe tier_2 的长锥木杆、盾及原前向攻击，是长枪近似，并非标准步兵长枪。骑兵改用 Philippe tier_3 的无坐骑重甲外形；长柄斧近似关羽/重戟，重剑近似陌刀，重弩近似投石车；没有新造长枪、坐骑或投石车。牧师改用 Ophelia tier_2，以其原生攻击姿态表现原有治疗回调，该源没有独立治疗动画。原始全量清单如下，十项外观以 2026-10-25 增量报告为准：

- `production/reports/kings-league-role-match-20261021/角色匹配说明.csv`：兵种、角色、皮肤、真实武器和近似限制。
- `production/reports/kings-league-role-match-20261021/final-role-contract.json`：最终选择及实际动画预览证据。
- `production/reports/kings-league-role-match-20261021/integration-manifest.json`：156 个加载预制体及保护校验。
- `production/reports/kings-league-role-match-20261021/animation-contract.json`：真实动作、时长及命中时机。

## 卡牌底板

主卡普通/英雄底板及招募四品质底板已改用 APK 自带的品质框和底板。`UI/Cards/` 包含原始合成四款、主卡适配两款和招募适配四款，共 10 张 PNG；`PROVENANCE.json` 记录原图、裁剪、来源哈希、透明度分析和组合方式。这些 UI 源图已经是直通透明度，未再次反预乘。

卡面尺寸、标题、肖像、锁、进度、品质切换和文字逻辑保持原值。主卡底尖压至 26 像素，招募底尖压至 44 像素，中段延展，避免文字或进度落到透明角。当前报告中的 `MAIN_CARD_LAYOUT_PROXY.jpg` 和 `ROUND_CARD_DESC_PROXY.jpg` 为离线布局代理，不是 Unity 运行截图。

## 目录

- `Library/<name>/`：151 组 HD 骨骼、图集、PNG 和角色定义。原始像素为预乘透明度，纹理保持原值，不进行 alpha 扩边。
- `Roster/`：26 个在用游戏角色的源预制体。为保留 GUID，文件名沿用旧映射名称；内部 definition 和 initialSkin 才是当前角色选择。
- `Runtime/`：角色定义、渲染和战斗动作适配。
- `LegacySpine36/`：官方 Spine 3.6 C# 核心，独立命名空间 `KingsLeague.Spine36`。
- `Shared/`：专用 PMA 渲染材质和 Shader。
- `Editor/`：角色动画浏览器。
- `UI/Cards/`：APK 品质卡框、底板组合及其来源记录。

原项目还有 Spine 4.2 接口调用，故保留原插件；新素材由匹配的独立 3.6 核心读取。请使用本工具和新角色定义，不把 3.6 骨骼直接交给 4.2 的 SkeletonDataAsset 导入。

## 验证边界

按用户要求，制作过程中没有启动 Unity、刷新资源、编译 C# 或进入 Play Mode。已做源数据、引用、骨骼解析和独立静态审查。Unity 实际编译、画面、动画播放以及战斗/UI 效果由打开编辑器后的人工验收确认；静态通过不表示这些运行检查已经通过。

详情面板 MainSoliderInfoUI 的同款旧角色卡背景也已替换为新的 Rare 底板，保持原229×341尺寸和内容。

## 通用 UI 换肤已撤回

此前批量 UI/Theme 换肤已按用户反馈撤回，面板、按钮、图标、文字颜色、动态底图和金币恢复该批次之前的状态。角色、皮肤、战斗缩放、先前卡牌调整和生命周期修复保留。Theme 文件仅作未采用候选，旧生成记录不代表当前启用设计。回退记录见 production/reports/kings-league-ui-rollback-20261021。

