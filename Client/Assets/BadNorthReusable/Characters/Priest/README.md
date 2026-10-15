# Priest：新制牧师视觉资源

此目录是依据用户确认的奶油白、灰蓝治疗者造型新制的普通 RGBA 分层角色，**不是 Bad North 原 APK 提取角色**。沿用项目 BadNorthReusable 的动画和战斗视觉适配接口；兵种仍为 1005，现有治疗技能 300001、目标判定、治疗数值及技能规则不变。

- `Texture2D/PriestParts.png`：透明分层原图，8 个部件为 Head、Torso、ArmLeft、ArmRight、FootLeft、FootRight、Staff、HealSigil。原图字节保留；Sprite 切片与关节枢轴只在 `.meta` 定义。上排边界为 0/384/832/1152/1536，防止 Torso 在 x=768 被截断；下排为四个等宽格。切片边界按 alpha≥16 的主体加 2 像素余量裁定，排除极低透明度噪点。
- `Prefabs/Priest.prefab`、`Priest_Preview.controller`：可直接导入的 21 节点（含BodyFeel及两个不入动画的肩部静态挂点）、8 SpriteRenderer 角色与控制器，根节点 ID 1001，含 Animator、BadNorthCharacter、BadNorthBattleAnimator。原有 6 个蓝红三档 Priest 战斗 Prefab 保留原 GUID、根层级、碰撞与攻击/受击/血条挂点，替换其视觉子树。
- `Animations`：7 个新编 Transform 动画：`Priest_Idle` 呼吸待机，`Priest_Run` 双脚交替迈步，`Priest_Walk` 慢步，`Priest_Cast` 抬臂举杖施法，`Priest_Heal` 治疗释放与圆环脉冲，`Priest_Hit` 受击后仰，`Priest_Death` 倒地并淡出。每个动作重置部件的位移、旋转、缩放和 alpha，避免复用残留。
- `Material/PriestSprite.shader`：专用普通 RGBA 透明 Shader，保留 SpriteRenderer 的完整顶点 RGBA，支持透明度动画与现有 `_BattleTint` 战斗染色；队列 3000、ZWrite Off，保留正常深度测试。局部分层为双脚 0、袍身 1、杖 2、左袖 3、右袖 4、头 5、治疗圆环 20，使双手可读且手掌位于杖杆之前。无需编码贴片的 palette/parts 查色逻辑。
- `Source`：已确认概念图、生成提示和 `PriestAuthoring.json` 切片/枢轴/动作参数清单。概念大图不被运行 Prefab、材质或动画引用。

施法动作长 0.8 秒，0.5 秒时通过原有战斗攻击入口执行技能；**只有原治疗技能真正执行 ChangeHp 后**才切换 0.3 秒的 `Priest_Heal`，播放圆环后恢复待机。无合法治疗目标时只完成施法收势，不假播放成功治疗。死亡、取消及复用由现有适配器处理。

第二版骨架将关节和贴片尺度分开：`Rig → BodyFeel → Body → Neck / ShoulderSocketLeft / ShoulderSocketRight → ShoulderLeft / ShoulderRight`，静态Socket下挂动画肩关节，肩关节下挂袖子Visual；`ShoulderSocketRight → ShoulderRight → HandGrip → Staff → StaffVisual / StaffTip → HealSigil`。所有骨节点保持单位缩放，只有 Visual 节点携带贴片尺度。手掌定位依据原图实际像素，法杖的真实杆中轴定位在同一握点，避免独立摆动离手；袖根接入原袍身自带圆肩的下半部。双脚骨直属 Rig，与 Body 起伏分开，支撑脚保持落地。

Run/Walk 周期采用现有 English_Militia、English_Spear 的 0.6666667 秒双半步节奏；牧师硬袍片的上弹限制为 Run 0.009、Walk 0.0025 个本地单位，保持袍边与靴筒衔接。施法有准备、举臂、释放和回收阶段，杖方向向外小幅补偿，避免从面前横扫。动画使用有界平滑切线，保证连续运动段不会在每个密集采样键上反复停顿。

`Tools/Bad North/Prepare and Open Preview` 对此资源走专用保留分支，校验现有 7 动作，不套用原 APK 的 AnimationSources、编码身体材质或自动重写控制器。独立预览可使用动作列表分别播放 Cast/Heal；旧预览普通攻击按钮只服务弓箭/长枪预览，牧师真实成功治疗请在游戏战斗中验收。

重建命令需使用带 Pillow 的 Python（本机可用：`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`）：

```powershell
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-create-priest.py --rebuild-parts-overwrite-clips --atlas Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestParts.png
```

此命令生成源角色；随后执行 `production/scripts/badnorth-integrate-prefabs.py --write --only-role 1005` 只同步 6 个牧师战斗 Prefab。首次接入的 `--write --migrate-priest` 已执行并保存 6 个原战斗 Prefab/Meta 的备份，不要重复执行迁移。

`production/scripts/badnorth-priest-rig-qa.py` 从最终 `.anim` 的序列化曲线读取真实切线，做 Hermite 插值及四元数归一化，再通过最终 Prefab 父子矩阵渲染连续 GIF 和每动作 16 帧拼图；每个动作另有 61 个均匀时间采样检查肩/颈实际不透明轮廓相交、原图手掌/杖杆握持、脚底支撑、循环首尾和施法到治疗连续性。加 `--no-render` 只检查，不重写图。常规静态验证为 `badnorth-verify-priest.py` 和 `badnorth-integrate-prefabs.py`。

上述流程均不启动 Unity。离线图只用于骨架与动画资产 QA；Unity 导入编译、最终战场/UI 的尺寸、动作和治疗观感由用户编辑器验收。


## 历史交接：恢复分件基础动作（2026-10-14，肩部连接已由下文修正）

用户已明确选回本目录的赤褐短发/金头带、奶油灰蓝袍、双袖靴和弯头杖的8部件版本。已恢复最后rigVersion2（18节点、8贴片、HandGrip→Staff及已修肩位），七个动作沿用最后参考原生节奏的基础版；不继续自动打磨，后续由用户编辑器微调。

直接编辑源Prefab：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Prefabs/Priest.prefab`。

七个可编辑Transform动画路径：

- Idle：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Idle.anim`
- Run：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Run.anim`
- Walk：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Walk.anim`
- Cast：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Cast.anim`
- Heal：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Heal.anim`
- Hit：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Hit.anim`
- Death：`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Animations/Priest_Death.anim`

动作编辑不会被运行时或Editor Prepare/Open Preview自动重建。**不要在手调后运行覆盖式源生成器**；无参数运行生成器会停止且不写任何资源，只有明确传入`--rebuild-parts-overwrite-clips`才允许重建并覆盖手调动画。此开关只用于明确重新生成全部源动画的场合。

六个战斗Prefab共享本目录controller/clips，直接修改动画后无需重生成六套动画。仅在修改源Prefab层级/外观后需要同步六个视觉包装时，使用`badnorth-integrate-prefabs.py --write --only-role 1005`；该同步不会改写源动画。施法0.8秒、0.5秒释放、成功治疗Heal0.3秒与现有技能接口保持；手调时保留这些动作名/时序及挂点。

本次被替换的native整身/礼帽版本已完整归档至`D:/Nb/production/reports/badnorth-priest-20261014/restore-part-rig/native-archive`，有90文件hash清单，可恢复；不在当前角色里继续启用。原生专用生成模块也已归档，活动入口只保留本分件版且需显式开关。当前分件版没有SpearAim/BowAimer，运行时Priest planarAim分支自然不执行，无需修改C#。

当前基础动作静态检查通过，不代表Unity视觉验收；以用户在编辑器的观感和微调为准。不启动Unity或编译客户端。


## 当前肩部连接与手调入口（2026-10-15）

保留用户选定的8贴片外观。本次不换角色、不改原PNG或切片：把顶部尖角袖根实质嵌进Torso自带圆肩，避免原先在下缘仅靠尖角/手叠袍相交的细桥。

源Prefab仍为`D:/Nb/Client/Assets/BadNorthReusable/Characters/Priest/Prefabs/Priest.prefab`。新增两个静态拼接挂点：

- `Priest/Rig/BodyFeel/Body/ShoulderSocketLeft`：本地位置(-0.078,0.255,0)。
- `Priest/Rig/BodyFeel/Body/ShoulderSocketRight`：本地位置(0.086,0.278,0)。

**拼接位置请调Socket的Local Position**。两个Socket不在任何动画曲线中，进入Idle/Run/Cast不会重置它们；原ShoulderLeft/Right位于Socket下且本地位置为零，继续承担旋转动画。HandGrip→Staff仍和右袖共用同一关节，调整右Socket时手与杖一起跟随。

七个可编辑动画仍在上文列出的Animations目录，动作名和0.8秒Cast/0.5秒释放/0.3秒成功Heal接口不变。当前只是参考原节奏的基础动作，后续可自行调整关节旋转和动作曲线。改clip无需重新生成六套战斗动画；它们共享controller/clips。改源Prefab挂点后需要同步六包装时，运行`badnorth-integrate-prefabs.py --write --only-role 1005`，不会覆盖源动画。

源生成器默认不写；手调后不要运行显式`--rebuild-parts-overwrite-clips`覆盖命令。Editor Prepare/Open Preview保留自制源资源，不重建动画。

肩部修复时静态QA为20节点/8Sprite、2静态Socket、每clip62绑定（下文轻动版本现为21节点/65绑定）、7×121真实序列化Hermite/Quaternion样本；针对白袖根与Torso圆肩的指定贴图区域，要求连续12纹理行的宽面交叠≥0.022本地单位，实际最小左0.02549/右0.02541。该检查排除了手掌、蓝袖口和下摆，替代仅凭整个袖片任意相交的旧充分条件。另保留手杖/脸避让、足底、循环及Cast→Heal连续性检查。

新QA证据在`D:/Nb/production/reports/badnorth-priest-20261015/shoulder-connection`，包括Idle/Run/Cast/Heal局部和全身before-after、七动作GIF/16姿态拼图。使用带Pillow/NumPy的Python运行`badnorth-verify-priest.py`（只读）；运行`badnorth-priest-rig-qa.py`或`badnorth-priest-shoulder-qa.py`只写离线QA报告图，不启动Unity。不用旧2026-10-14报告证明本次接缝已修；Unity最终观感和手调仍由用户验收。


## 当前轻动风格轨道（2026-10-15）

原角色的细微变化来自整身Sprite帧，不是当前角色shader的时间噪声。原Spearman_Idle在0/.16666667/.33333334/.5秒换四个不同帧，并于.65秒回首帧，周期约.6666667秒；Archer还叠加.2→.21→.2的BounceAnim。原SDF解码轮廓约1–2源像素变化。

分件版用单个`Priest/Rig/BodyFeel`共同带动原Body（头、袍、静态肩Socket、双臂和杖），脚仍在Rig下保持落地。这是可编辑的分件姿态近似，不是完全相同的原生换帧或shader效果。四个不同姿态为UniformScale[1,1.008,.995,1.004]、X位移[0,.0007,-.0005,.0002]，Y位移和旋转均0。Constant曲线在上述原Spearman采样时刻换姿态，.65回identity并跨循环保持；四个姿态的hold并非严格等长。

当前21节点/8Sprite、65绑定每clip。原smooth动作曲线保留，BodyFeel额外三轨使用Constant，10个Editor分量与runtime向量/四元数逐值一致。Idle周期改为.6666667秒；其他动作主时长不变。Heal风格相位加.5，保证Cast.5→Heal0完全连续；Hit从.25秒归identity，Death全程identity，无尸体持续漂移。全部效果随Animator时间/速度暂停，不引入独立wall-clock运行脚本。

手调轻动请编辑七个clip中的`Rig/BodyFeel` Position/Rotation/Scale轨道；把它们设identity即可取消风格。拼接位置仍调`Priest/Rig/BodyFeel/Body/ShoulderSocketLeft/Right`，Socket不在任何动画曲线中。源生成器仍需显式--rebuild-parts-overwrite-clips，手调后不要运行覆盖重建。

新证据：`D:/Nb/production/reports/badnorth-priest-20261015/native-idle-feel`，包含同倍率同时间轴2.68秒Idle前后GIF、四相sheet与Cast→Heal GIF。静态7×121几何检查和独立921探针已通过，原图/材质/原角色/共享runtime/111用户材质均保持；仍未运行Unity或编译，最终动感由用户编辑器验收。
