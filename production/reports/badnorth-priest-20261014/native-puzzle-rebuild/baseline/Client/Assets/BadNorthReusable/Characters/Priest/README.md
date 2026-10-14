# Priest：新制牧师视觉资源

此目录是依据用户确认的奶油白、灰蓝治疗者造型新制的普通 RGBA 分层角色，**不是 Bad North 原 APK 提取角色**。沿用项目 BadNorthReusable 的动画和战斗视觉适配接口；兵种仍为 1005，现有治疗技能 300001、目标判定、治疗数值及技能规则不变。

- `Texture2D/PriestParts.png`：透明分层原图，8 个部件为 Head、Torso、ArmLeft、ArmRight、FootLeft、FootRight、Staff、HealSigil。原图字节保留；Sprite 切片与关节枢轴只在 `.meta` 定义。上排边界为 0/384/832/1152/1536，防止 Torso 在 x=768 被截断；下排为四个等宽格。切片边界按 alpha≥16 的主体加 2 像素余量裁定，排除极低透明度噪点。
- `Prefabs/Priest.prefab`、`Priest_Preview.controller`：可直接导入的 18 节点、8 SpriteRenderer 角色与控制器，根节点 ID 1001，含 Animator、BadNorthCharacter、BadNorthBattleAnimator。原有 6 个蓝红三档 Priest 战斗 Prefab 保留原 GUID、根层级、碰撞与攻击/受击/血条挂点，替换其视觉子树。
- `Animations`：7 个新编 Transform 动画：`Priest_Idle` 呼吸待机，`Priest_Run` 双脚交替迈步，`Priest_Walk` 慢步，`Priest_Cast` 抬臂举杖施法，`Priest_Heal` 治疗释放与圆环脉冲，`Priest_Hit` 受击后仰，`Priest_Death` 倒地并淡出。每个动作重置部件的位移、旋转、缩放和 alpha，避免复用残留。
- `Material/PriestSprite.shader`：专用普通 RGBA 透明 Shader，保留 SpriteRenderer 的完整顶点 RGBA，支持透明度动画与现有 `_BattleTint` 战斗染色；队列 3000、ZWrite Off，保留正常深度测试。局部分层为双脚 0、袍身 1、杖 2、左袖 3、右袖 4、头 5、治疗圆环 20，使双手可读且手掌位于杖杆之前。无需编码贴片的 palette/parts 查色逻辑。
- `Source`：已确认概念图、生成提示和 `PriestAuthoring.json` 切片/枢轴/动作参数清单。概念大图不被运行 Prefab、材质或动画引用。

施法动作长 0.8 秒，0.5 秒时通过原有战斗攻击入口执行技能；**只有原治疗技能真正执行 ChangeHp 后**才切换 0.3 秒的 `Priest_Heal`，播放圆环后恢复待机。无合法治疗目标时只完成施法收势，不假播放成功治疗。死亡、取消及复用由现有适配器处理。

第二版骨架将关节和贴片尺度分开：`Rig → Body → Neck / ShoulderLeft / ShoulderRight`，肩下挂袖子 Visual；`ShoulderRight → HandGrip → Staff → StaffVisual / StaffTip → HealSigil`。所有骨节点保持单位缩放，只有 Visual 节点携带贴片尺度。手掌定位依据原图实际像素，法杖的真实杆中轴定位在同一握点，避免独立摆动离手；袖根接入原袍身自带圆肩的下半部。双脚骨直属 Rig，与 Body 起伏分开，支撑脚保持落地。

Run/Walk 周期采用现有 English_Militia、English_Spear 的 0.6666667 秒双半步节奏；牧师硬袍片的上弹限制为 Run 0.009、Walk 0.0025 个本地单位，保持袍边与靴筒衔接。施法有准备、举臂、释放和回收阶段，杖方向向外小幅补偿，避免从面前横扫。动画使用有界平滑切线，保证连续运动段不会在每个密集采样键上反复停顿。

`Tools/Bad North/Prepare and Open Preview` 对此资源走专用保留分支，校验现有 7 动作，不套用原 APK 的 AnimationSources、编码身体材质或自动重写控制器。独立预览可使用动作列表分别播放 Cast/Heal；旧预览普通攻击按钮只服务弓箭/长枪预览，牧师真实成功治疗请在游戏战斗中验收。

重建命令需使用带 Pillow 的 Python（本机可用：`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`）：

```powershell
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-create-priest.py --atlas Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestParts.png
```

此命令生成源角色；随后执行 `production/scripts/badnorth-integrate-prefabs.py --write --only-role 1005` 只同步 6 个牧师战斗 Prefab。首次接入的 `--write --migrate-priest` 已执行并保存 6 个原战斗 Prefab/Meta 的备份，不要重复执行迁移。

`production/scripts/badnorth-priest-rig-qa.py` 从最终 `.anim` 的序列化曲线读取真实切线，做 Hermite 插值及四元数归一化，再通过最终 Prefab 父子矩阵渲染连续 GIF 和每动作 16 帧拼图；每个动作另有 61 个均匀时间采样检查肩/颈实际不透明轮廓相交、原图手掌/杖杆握持、脚底支撑、循环首尾和施法到治疗连续性。加 `--no-render` 只检查，不重写图。常规静态验证为 `badnorth-verify-priest.py` 和 `badnorth-integrate-prefabs.py`。

上述流程均不启动 Unity。离线图只用于骨架与动画资产 QA；Unity 导入编译、最终战场/UI 的尺寸、动作和治疗观感由用户编辑器验收。
