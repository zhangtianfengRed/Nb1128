# Priest：原生整身拼图牧师

兵种1005继续使用原治疗技能300001；不改数值、目标规则和技能逻辑。当前第三版替代已被用户拒绝的18节点分层肩袖骨架。身体/头/手/脚使用English_Spear原整身编码Sprite帧与原动画层级，不再独立拼装肢体。

- `Prefabs/Priest.prefab`：原生 `BodyAnim/BodySprite/BodySprite` 单身体，`BounceAnim/SpearAim/SpearAnim/Spear_0` 法杖，身体下挂一件 `PriestMitre` 识别头饰，另有仅成功治疗显示的 `HealSigil` 效果。根GameObject仍1001，原资源GUID保留。
- `Texture2D/PriestNativeColor.png`：新制完整128×128逻辑域的RGB查色图，实际可为任意正方形分辨率，UV直接取encoded.rg。其alpha完全不参与身体形状。原Archer PartTex SDF offset(256,128)、原编码RGBA帧保持字节不变。
- `Texture2D/PriestNativeStaff.png`：新制透明单杖，原PNG不裁改；metadata定义杆中轴pivot和物理长度，子旋转将PNG竖轴对齐原Spear武器轴。
- `Texture2D/PriestNativeMitre.png`：新制白金礼帽/金十字单配件，不含脸或肩。帽挂实际整身SpriteRenderer，最终body PPtr换帧时同步step位置/旋转/缩放；从原编码headUV点云拟合上方向，按实际不透明头顶下嵌14%头高定位帽沿。Death继承原身体真实3D动画；Cast/Heal显式重置默认帧帽姿态，不恢复独立头/肩骨架。
- `Material/PriestNative.shader`：两纹理原生解码，原MainTex/PartTex双SDF与encoded.B亮度保留，新增ColorTex只读RGB，支持顶点RGBA和战斗染色；透明队列3000、ZWrite Off、正常深度测试。`PriestSprite.shader`供普通RGBA礼帽/法杖/光环；body/hat/staff/effect局部order为0/5/10/20。
- `Source/PriestAuthoring.json`：实际来源hash、UV合同、素材hash、时间重映射及材质策略。Source概念图不进入运行时；旧PriestParts atlas只有已批准的治疗光环切片继续使用，其余旧肢体切片没有运行引用。

七个动作均参考原生实际动画：Idle/Run/Walk/Death复制原Spearman曲线及整身PPtr帧，只追加帽/光环轨；Run/Walk周期约0.6667秒，保留原双半步。Cast由原Spearman_Attack重映射为0.8秒，原0.3秒释放点映射到0.5秒；Heal只取同一原动作释放后的恢复段重映射为0.3秒，起始姿态与Cast的0.5秒完全一致。Hit取Archer_Fall前1/6秒再反向恢复，首尾明确回默认待机帧，避免完整倒地或停留轻蹲。SpearAim由运行时朝目标控制，动画只控制SpearAnim，避免双重覆盖。

只有原治疗技能真正ChangeHp后才进入Heal并显示短光环；无治疗目标继续Cast收势。预览动作列表可分别播放七动作，独立播放Heal只是效果检查，不代表实际治疗发生。Preview场景仍18个角色，Priest首位。Editor Prepare/Open Preview对Priest走保留分支，不把自制色图或动作重写成原APK资源。

使用带Pillow和NumPy的Python（当前本机路径如下），从仓库根目录执行：

```powershell
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-create-priest.py
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-integrate-prefabs.py --write --only-role 1005
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-verify-priest.py
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-priest-native-qa.py
```

重建入口只生成第三版native结构，不再调用旧motion脚本。第一次迁移已保存六个原战斗Prefab备份，不重复运行migrate-priest。只读总资源检查为`badnorth-integrate-prefabs.py`（无write）。`badnorth-priest-native-qa.py --no-render`只采样不写图；旧rig-qa入口转发新native QA。

离线QA读取最终.anim的PPtr帧及Hermite曲线、实际Quaternion/层级矩阵，按运行时LateAim覆盖检查10方向及左右镜像，每动作61样本；另外按最终序列化帽矩阵检查全部引用帧的实际alpha帽沿/头相交。预览先双线性插值编码RGBA，再查原SDF和ColorTex；固定SDF抗锯齿近似不能代替Unity导入/实际shader和游戏视觉验收。所有脚本不启动Unity、不编译客户端。最终游戏辨识度、动作与治疗体验由用户验收。
