# 牧师关节与动作重做：独立复审

审查人：`/root/review_integration`，非实现 owner。日期：2026-10-14。

## 结论与 finding

本次已检查的资产连接、序列化运动、握持、接续及保留契约通过。无尚未解决的具体资产 finding。此结论不是用户对自然度的验收，也不是 Unity 导入、播放或战斗验证通过；本次没有启动 Unity、编译客户端或运行游戏。

- **已修复 P2：抬杖时右袖与身体脱接。** 独立实际曲线采样在第二版 Cast/Heal 发现右肩 joint 周围袖/身体 opaque overlap 降到 0，joint 到身体距离 0.0208336。实现随后只把右肩从 `(0.112,0.205)` 调至 `(0.093,0.222)`，保留已接受的手臂幅度与杖宽。重测 Cast 最小 overlap 7 cells、Heal 15，joint 到身体距离最大 0.00016832。没有把“joint 接近袖图”误作为双侧接缝证明。
- **首轮离线造型 finding 已整改。** 主代理拒绝了左臂完全藏于身体后、右掌不可读、杖过大且曲柄靠脸、施法举手幅度过小的第一稿。第二稿恢复可见手臂与握掌，杖宽 0.12、施法右臂明确抬起，最后肩位微调继续保持这些可读性。独立目视最终 Cast/Run/Death 多帧图与量化证据相符；主代理另看了 Idle/Cast/Run/Heal 多帧及连续 GIF。没有使用隐藏接缝的方法代替修复。

## 参考与结构

独立读取了现有 Onehanded、Spearman、Archer 的真实原始 clip，而非只参照动作名字。原 Onehanded_Run 长 0.6666667 秒，身体在约 0.1667/0.5 两次上弹，在 0/0.3333/0.6667 回落；Walk 同长但身体高度保持，以 sprite 帧变化为主。Spearman_Run 同时配合 BounceAnim 与纵向伸缩；Archer_Run 两次较小上弹。Spearman_Attack 的 0.2833 蓄势到 0.3 突进再回收、Archer Draw/Release 的独立蓄力与释放，为新动作节奏提供参考。具体参考摘要见 `reference-motion.json`。新牧师没有这些原角色的逐帧腿图，不能声称完全复刻其动作。

最终 rig 为 18 节点、8 sprite。Body、Neck、ShoulderLeft/Right 是独立关节；sprite 尺寸在关节下的视觉节点处理。右掌所属手臂、HandGrip、Staff、StaffVisual、StaffTip 共用父子链，避免手与杖分别动画产生漂移；脚在 Rig 下独立于 Body 的上弹。左臂 flip 和局部 sorting 使袖口/手掌可读。PNG 未修改，切片/pivot 与对应 GUID 延续；普通 RGBA 材质保持 vertex alpha、renderer 级 MPB、Transparent/3000 与 ZWrite Off。

## 实际序列化连续采样

审查脚本 `serialized-motion-check.py` 读取最终 `.prefab` 与七个 `.anim`，不调用 authoring `poses()`。按文件中的无权重 in/outSlope 做 cubic Hermite，插值 quaternion 后归一化，组合实际父子矩阵；采样密度为约 240 Hz、短动作至少 81 点，共 **1,159 点**。几何取实际 atlas alpha≥128 的 opaque pixel cloud，处理实际 sprite rect、pivot、scale、flip。结果见 `independent-serialized-samples.json`。

| 检查 | 最终独立结果 |
|---|---|
| 右掌实际像素点至法杖 opaque 距离 | 全动作最大 0.00018635（源局部单位） |
| 左肩、右肩、颈附近两片 opaque 接触 | 全样本交叠均大于 0；最低分别 415、7、3258 个 0.001 网格 cells |
| joint 至身体 opaque | 左肩≤0.00036084，右肩≤0.00016832，颈≤0.00037594 |
| face 与杖避让 | 近似肤色 face opaque mask 与杖零网格交叠；另目视多帧核对曲柄位置 |
| Idle/Cast/Heal/Hit 支撑脚最低点 | 全周期固定，数值误差约浮点精度 |
| Run/Walk 支撑脚最低点 | 最大高差 0.00068712；未把 Body 上弹直接施加给支撑脚 |
| Idle/Run/Walk 首尾世界矩阵 | 差≤2.6e-18 |
| Cast 0.5 → Heal 0 | 所有节点世界矩阵差 0 |
| 两朝向 | 另取七动作各 61 点，共 427 点；镜像世界矩阵与整身 X 反射之差 0 |

双侧接触同时检查袖/头到 joint、joint 到身体，以及 joint ROI 内两片 opaque 交集；不是仅检查单边骨点。手掌位置使用已测 atlas 像素 `(1463,292)`，不是人为指定一个与 HandGrip 相同的空节点。face mask 为近似像素分类，contact cells 为离散几何证据，不能独立证明主观自然度或 Unity 实际光栅结果。Death 倒地时脚随整身离地是该动作的设计，未误要求死亡全程站立。

七动作每个 62 个 native bindings；Cast 仍为 0.8 秒、0.5 秒释放，Heal 为 0.3 秒收势，glow 非治疗状态归零，Death 使用真实 vertex alpha 淡出。已有 battle adapter 的 once-only impact 标记、HealPerformed 后视觉恢复、Cancel/OnDisable 清理、换动作 Rebind/初始帧恢复保持；本次未改治疗 HP、冷却、伤害/投射物业务。回收/中断路径仅为源码审查，未做 Unity 池化执行验证。

## 保留契约与验证

`independent-contract-check.py` 使用本轮编辑前保存的 manifest 作为比较源，直接验证旧 **84** replacement prefab 完整字节未变、**66** retained 完整字节未变、全部 **156** prefab meta 未变；另外对最初 2026-10-13 的 baseline 校验 **23** Ref JSON hash 不变。本轮 source **22** meta GUID 保持。六个牧师 wrapper 是本轮允许同步的视觉范围，业务包装检查由 integration 与 Priest verifier 执行；不是拿新 manifest 自证旧 84。结果见 `independent-contract-results.json`。

独立运行最新 `badnorth-verify-priest.py` PASS：18-node/8-sprite、62 bindings、七动作实际 Hermite 采样、六 wrapper、其余 150 prefab、23 配置、原 PNG/material/GUID/preview 保留。独立集成 verifier PASS：**522 reachable resources / 147 controller clip references / 412 animation binding paths / 15 materials / 90 mapped / 66 retained / 156 GUIDs**，24 个弓手持箭视觉保留；新增关节使 binding paths 从上一版 349 增至 412。独立历史材质 verifier exit 0、13 个旧材质与原修复基线一致。保存的 BadNorthPreview 仍为 Priest 首位、18 个唯一引用，现有七动作 GUI 可以播放；本次未增加旧 attack-preview 按钮支持的宣称。Editor authored Priest 分支仍避开提取素材 PrepareMaterials/控制器重建，不覆盖自制 rig。

## 门禁与冻结

离线多帧/GIF、实际曲线采样和 hash PASS 仅覆盖上述资产与静态契约。仍需用户在 Unity BadNorthPreview 与真实战斗中确认自然度、帧更新时序、导入结果、镜像显示与回收/复活；此前用户可见缺陷不能由旧一轮静态 PASS 抵消。实现 owner 已正式确认 freeze：最终右肩 `(0.093,0.222)`、杖宽 0.12、明确抬杖、有限差分平滑切线、源/六包装/离线图同步，无进一步源调整计划。上述独立连续采样针对这份最终源；后续只是文档收尾，未重复同样采样来扩充证据。
