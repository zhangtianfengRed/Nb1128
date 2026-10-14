# 牧师关节与动作重做验证

## 改动与参考

源资产已冻结。保留原 PNG、材质/Shader、GUID、Priest 根 fileID 1001、战斗业务和预览场景。将平铺部件重建为 18 节点、8 Sprite 的骨架：单位缩放肩/颈骨承接贴片；持杖侧为 `ShoulderRight → HandGrip → Staff → StaffVisual / StaffTip → HealSigil`。贴片尺度只在 Visual 上，法杖不再与手各自漂移。右肩移入袍身现有圆肩下半部，左右袖与手掌调整前后排序以保证可读，杖宽回到 0.12，杖头向外避开面部。只同步六个牧师包装。

真实参考记录见 `reference-motion.json`：English_Militia 的 Onehanded_Run、English_Spear 的 Spearman_Run 和 English_SwordShield 的 Swordsman_Run 均为 0.6666667 秒双半步；民兵身体 Y 在 0/.1667/.3333/.5/.6667 秒为 0/.07715/0/.07215/0，shadow 同步 1/.8/1/.8/1；Walk 主要依赖原始 Sprite 换帧，躯干位移较小；Clash/Fall 约 0.35 秒，Spearman_Death 约 0.5833 秒。牧师采用双半步节奏，但将硬袍片重心起伏限制到 Run 0.009、Walk 0.0025，保持袍边与靴筒衔接。支撑脚与 Body 起伏分离。施法保留准备、明显举手、释放和回收，0.8 秒动作在 0.5 秒释放；成功治疗接 0.3 秒收势，世界姿态连续。

## 已执行验证

- 编辑前完整基线：`baseline/` 及 `baseline-hashes.json` 共 55 个源文件、脚本、原清单和六包装/Meta。没有覆盖旧证据。
- `badnorth-integrate-prefabs.py --write --only-role 1005` 只同步六个牧师包装，并要求其他已映射包装与原源保持字节一致。
- `badnorth-verify-priest.py` PASS：8 切片/枢轴/内部 ID，18 节点/8 Sprite，七动作各 62 个原生曲线绑定；原 PNG、材质、资源 GUID 和预览场景不变，六包装根/碰撞/挂点保持，其他 150 个角色 Prefab 和全部 23 个 Ref JSON 哈希不变。
- `badnorth-priest-rig-qa.py` 从最终 `.anim` 读取真实值与切线，使用 Hermite 插值、四元数归一化和最终 Prefab 父子矩阵，七动作各 61 个均匀时间样本全部通过。没有调用生成器 poses() 来代替最终资产检查。
- 全周期检查真实不透明肩袖/颈部相交、真实手掌像素与握点、原图 x=959 的杖杆中轴、脚底不透明轮廓支撑、循环首尾、面部避让及 Cast→Heal 世界矩阵连续性。最大手掌/骨握点偏差约 6.3e-10 本地单位，杖杆中轴到手掌最大约 0.001451；面部杆穿越为 0；Run/Walk 支撑脚 Y 在 -0.063961 至 -0.063298（目标地面 -0.065）；循环端点差约浮点零；Cast→Heal 世界矩阵差为 0。肩/颈实体在全部样本中都有交叠。
- 输出七动作连续 GIF、各 16 帧均匀拼图和 `Priest_CastThenHeal.gif`。GIF 从最终序列化插值生成，帧长按约 20ms 输出；数据检查仍为每动作 61 个样本。曲线采用有界平滑切线，连续段不在每个密集关键帧反复归零速度。主代理目视复核最终 Cast/Idle/Run/Heal 样本，确认双手可读、握杖、杖避脸与举手幅度改善。
- 独立审查对最终序列化资产完成 1159 个样本的接缝/握点/脚底/衔接检查并确认通过；结果与范围见独立审查记录。

详细数值见 `serialized-motion-metrics.json`，离线图示仅为骨架/动画资产 QA。

最终集成只读验证通过：15 个材质、522 个可达资源、147 个 Clip 引用、412 条动画绑定路径、90 个替换/66 个保留包装和 156 个 GUID。旧 13 个材质的历史维修基线验证也通过。独立复审已完成并确认冻结，无未解决具体资产问题，见 `REVIEW.md`；未将自然度主观判断标注为自动通过。

流程门禁：Gate 0 编译 NOT RUN；Gate 1 Unity 测试 NOT RUN；Gate 2 资产/配置/动作静态交叉验证 PASS；Gate 3 运行统计 NOT RUN。本次复盘已补入 `production/retros/badnorth-priest-20261014.md`，不新增公共标准；具体制作参数保留在角色 README/authoring 元数据，Unity 视觉验收仍待用户完成。

## 复现

使用已带 Pillow 的 `C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`。工作目录为 `D:/Nb`。

```powershell
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-create-priest.py --atlas Client/Assets/BadNorthReusable/Characters/Priest/Texture2D/PriestParts.png
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-integrate-prefabs.py --write --only-role 1005
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-verify-priest.py
& 'C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe' production/scripts/badnorth-priest-rig-qa.py
```

QA 加 `--no-render` 可跳过 GIF/拼图重绘。原始一次性 `--migrate-priest` 已完成，不能重复迁移。

## 未执行与人工门禁

遵照用户要求，没有启动 Unity、编译客户端、执行导入/Play Mode 或构建。离线渲染不包含 Unity 导入器、实际 Shader、摄像机和游戏时序，不能替代编辑器验收。需用户在 BadNorthPreview 检查七动作，并在战斗中确认最终尺寸、染色、移动和真实成功治疗的动画观感。
