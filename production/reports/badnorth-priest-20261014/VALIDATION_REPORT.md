# 牧师资源与接入验证

日期：2026-10-14。范围：角色 1005 牧师的新制 Bad North 风格资源、真实部件动画、材质、六个原战斗资源地址和 UI 映射。

最新用户选择：已从原生整身礼帽方案切回附件中的红发金头带八部件角色，恢复最后修正过的 rigVersion2 及七个参考基础动作，交由用户后续微调。当前状态以 `restore-part-rig/VALIDATION_REPORT.md` 与独立 `REVIEW.md` 为准；原生方案及本报告保留为历史记录。静态通过不构成用户视觉验收通过。

## 实现归纳

资源集中在 `Client/Assets/BadNorthReusable/Characters/Priest/`，按既有约定建立 `Prefabs`、`Animations`、`Texture2D`、`Material`、`Source`。保留已认可的赤褐短发、奶油色长袍、灰蓝衣襟、金色头饰和弯头法杖，突出原牧师的治疗定位。

概念与八部件图集使用内置 image_gen 生成，原图字节保留；Unity 切片、关节、控制器和动作以原生资源制作。图集为普通 RGBA，使用专用透明 Shader，而非原版编码贴图的解码材质。Shader 支持顶点透明度和现有战斗染色，队列 3000、关闭深度写入，部件排序单独保留。

七个动作：`Priest_Idle`、`Priest_Run`、`Priest_Walk`、`Priest_Cast`、`Priest_Heal`、`Priest_Hit`、`Priest_Death`。动作包含真实 Transform 曲线；施法 0.8 秒，在 0.5 秒调用原攻击回调。原 `MonomerBloodSkill` 执行加血后才通知治疗收势；不额外加血，不修改技能 CD、数值或攻击回调次数。实际速度仍遵从原战斗动画速度。

## 已执行检查

- 对照改造前基线复核全部 23 份 Ref JSON：23/23 哈希一致。
- 目视检查新图集与认可概念的造型一致性；独立读取 RGBA 确认背景 alpha=0，Torso 越过常规 x=768 分界，采用自定义安全分界 x=832，避免裁断身体。
- 静态追踪治疗链路：原治疗业务保持唯一 HP/CD 所有者，视觉通知位于既有 `ChangeHp` 之后。
- 两个只读验证脚本通过：90 个已替换包装 Prefab、66 个保留 Prefab、156 个 GUID；522 个可达依赖、147 个控制器 Clip 引用、349 个动画绑定路径全部闭环。所有 15 个角色材质为透明队列 3000、关闭深度写入；原 13 个材质的历史修复基线单独保留，新牧师的两个材质遵从其部件排序策略。
- 迁移命令逐个校验旧 84 个替换 Prefab 的生成内容一致并禁止写入，仅替换六个原牧师 Prefab；六个原文件及 meta 备份在本报告 `baseline-prefabs/`。没有把迁移后的清单当作迁移前快照；旧清单未另存完整文件，旧 84 字节保持的证据是迁移时一致性断言和只写六个文件的执行范围。
- 离线部件拼装与动作渲染用于检查原生关节和姿态；不替代 Unity 的实际 Animator、材质和战斗渲染验收。
- 最终新增牧师只读检查通过：八个切片/ID/枢轴、原图 SHA 保持、七动作各 35 个原生曲线绑定；Cast 0.5 秒与 Heal 0 秒姿态连续、治疗图标重置、死亡淡出。六个原包装/原 GUID 与备份和改造前基线一致。生成脚本和最终资源已由资产实现通道冻结。
- 独立审查 `/root/review_integration`：最终静态 **PASS**，无未解决 P0–P3，见 `REVIEW.md`。审查修正了新 `Priest_Hit` 原先不能通过通用受击入口选中的问题。审查者直接解析最终七个 `.anim`，每个包含 27 个 Transform 通道，分别有 3/8/8/7/9/4/5 个变化通道，确认是真实动作；直接核对全部 27 通道的 Cast 0.5→Heal 0 接续一致。独立复核 23 配置、66 保留 Prefab、156 meta 与原基线一致。

## 未覆盖项与人工门禁

流程门禁：Gate 0 编译 **NOT RUN**；Gate 1 Unity 单元测试 **NOT RUN**；Gate 2 资源/配置/动画路径交叉验证 **PASS（静态范围）**；Gate 3 运行统计 **NOT RUN（本任务无生成器统计指标）**。项目专用资源绑定检查已完成，客户端编译与 Console、实际战斗/UI 验收仍待用户编辑器执行。

遵守用户已有要求，未启动 Unity、未编译客户端，也未执行 Addressables 构建。静态结果不能证明 Unity 导入、Shader 编译或实际画面通过。

用户编辑器验收步骤：

1. 等待新资产导入和客户端脚本编译，确认无新增相关错误。
2. 在牧师卡片、详情、解锁展示中检查造型、占位、透明背景及朝向。
3. 用牧师参加战斗，检查三档、红蓝双方的待机、移动、施法、受击、死亡及重复入场后的显示。
4. 让己方单位受伤，检查实际加血后出现治疗收势；全员满血时不应因为新视觉多触发治疗。暂停、倍速和单位回收后不应出现残留治疗图标。
5. 目视确认部件接缝、手握法杖、动作幅度和原有角色画风协调。

仍需用户完成上述编译与视觉门禁；不声称运行时验收完成。旧战斗显示和 StopArrange 生命周期修复也仍需实际运行验证。

人工确认后下一步：若导入或视觉出现问题，依据 Console 和对应姿态调整材质/切片/动作；通过后记录用户验收结论。当前不发布或构建内容包。

## 图像来源与提示词

预览场景补充：`BadNorthPreview.unity` 的预览列表已新增牧师并放首位，运行时默认显示。仅新增一个场景引用，原 17 项顺序和其他场景内容保持，18 个引用唯一；七动作可通过已有 GUI 列表选择。详见 `preview-scene-addendum.md` 与独立审查 `preview-scene-review.md`。本补充同样未启动 Unity、编译或执行 Play Mode。

内置工具模式，未使用 CLI/API fallback。认可概念：`production/art/badnorth-priest/priest-v1.png`；概念提示词：`production/art/badnorth-priest/priest-v1-prompt.txt`。交付部件图：`Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestParts.png`；部件提示词：同角色 `Source/PriestPartsPrompt.txt`。这些是新制资源，不标注为原游戏提取的素材或动作。

复盘和标准复核见 `production/retros/badnorth-priest-20261014.md`。本次无需公共标准变更：具体制作参数已保存在角色资源说明和元数据中，运行视觉未验收前不将其提升为全项目规范。
