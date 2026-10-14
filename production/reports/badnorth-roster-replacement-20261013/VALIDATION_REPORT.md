# Bad North 角色替换验证报告

日期：2026-10-13。当前阶段：实现与独立静态审查完成，等待用户编辑器编译与视觉验收。

2026-10-14 用户实际反馈：新角色在战斗和 UI 中均为空，上一轮静态 PASS 不能解释为显示已验收。已针对共用 SpriteRenderer 换色属性块缺陷修复，当前修复记录与实际验收状态以 `display-regression/VALIDATION_REPORT.md` 为准，画面恢复仍待用户复验。

后续用户确认 UI 恢复、战场仍空白：已修正新角色材质队列早于地图造成的战场排序不兼容，最新记录以 `battle-visibility/VALIDATION_REPORT.md` 为准。该修复已独立静态复审，战场恢复尚待用户确认。

## 验证范围与实现归纳

保留 26 类角色的技能、数值、养成和存档语义。替换 14 类兵种的三档、红蓝资源，共 84 个战斗 Prefab；另外 12 类的 72 个战斗 Prefab 保持原始字节。保留所有原加载地址和 GUID、游戏根节点、body、碰撞体、攻击/受击/血条挂点。新视觉位于 `body/BadNorthVisual`。

| 兵种 ID | 当前角色 | Bad North 素材 |
| --- | --- | --- |
| 1001 | 剑士 | English_SwordShield |
| 1002 | 枪兵 | English_Spear |
| 1003 | 弓兵 | English_Archer |
| 1004 | 盾兵 | Viking_Tank |
| 1009 | 阿壮 | Viking_Twohanded |
| 1010 | 刺客 | Viking_Berserker |
| 1017 | 步兵队 | English_Militia |
| 1018 | 秦步兵 | Viking_SwordShield |
| 1019 | 重戟士 | English_Spear |
| 1020 | 陌刀 | Viking_Twohanded |
| 1021 | 射声士 | Viking_TankArcher |
| 1022 | 草原射手 | Viking_Archer |
| 1023 | 连弩飞军 | English_Archer |
| 1024 | 唐刀队 | Viking_Sword |

保留：1005 牧师、1006 法师、1007 骑兵、1008 投石车、1011–1016 六位英雄、1025 虎豹骑、1026 秦王破阵。

`BadNorthBattleAnimator` 接管已替换角色的待机、跑动、攻击、死亡、方向和攻速；`BaseAnimator` 负责路由既有战斗状态。弓兵分层拉弓/放箭，枪兵突刺时关闭冲突的 Forwardness 层。原资源核对到的 Hit 时点：Onehanded/Swordsman 约 1/3 秒、Spearman 0.3 秒、Twohanded 0.5833333 秒；弓兵按拉弓结束出箭。Twohanded 的 FirstHit 不另造成伤害，避免改变现有每次普攻一次伤害的语义。适配器只回调既有 OnStartAttack，不生成预览飞行箭或另建伤害系统。24 个弓兵 Prefab 在 ArrowAnim 下预嵌入默认隐藏的纯视觉持箭，拉弓显示、放箭/取消/死亡隐藏；既有 BulletMgr 在放箭回调内从原生箭槽快照取得发射点，其他时刻读取当前箭槽，避免移动后沿用旧坐标。持箭不含脚本、物理或伤害组件，也不按每次攻击分配新对象。

`BattleUnitTint` 为新旧战斗角色应用统一亮度基底上的蓝/红阵营色，通过实例 MaterialPropertyBlock 应用；Buff 颜色与阵营色组合，重置恢复阵营色。Shader 的战斗调色开关默认关闭，不改共享材质。卡牌、详情、新解锁、招募使用真实新素材的共享 RenderTexture/RawImage 待机展示，支持 UI Mask；主界面和旧解锁入口接入原生待机。

## 执行过的检查与结果

- PASS：与修改前基线对比，23 份 Ref JSON 哈希全部一致，包含完整单位表；156 个战斗 Prefab `.meta` 哈希一致；72 个未映射 Prefab 哈希一致；84 个映射 Prefab 已变更。证据：`baseline-hashes.json`、`static-baseline-validation.json`。
- PASS：确定性资源验证器检查 84 替换 / 72 保留 / 156 GUID、包装节点哈希、本地 YAML fileID 闭环。
- PASS：最终 480 个可达资源 GUID 闭环、140 个控制器动作引用及 286 个文本动画绑定路径存在；运行时脚本 GUID 对应文件存在。24 个弓兵各有一个默认隐藏纯视觉持箭，其他 60 个映射 Prefab 无此节点。
- UI 静态证据：`UI_IMPLEMENTATION.md`、`UI_DIFF.patch`、`baseline-ui/`。独立复审结论见 `REVIEW.md`：最终 PASS，无遗留 P0–P3。
- 已复审修复：左向瞄准忽略镜像缩放，改用包含缩放的 InverseTransformVector；通用攻速覆盖 Onehanded 静止待机，改由原生适配器独占攻速设置；箭槽快照限定在同步出箭回调内。

复核命令：

```powershell
& 'C:/Users/admin/AppData/Local/Programs/Python/Python312/python.exe' production/scripts/badnorth-integrate-prefabs.py
```

默认只验证；`--write` 会重新生成 84 个资源，不能用于替代用户最终视觉调整。详细映射和包装节点哈希见 `production/reports/badnorth-character-integration/prefab-manifest.json`。

## 流程门禁与项目专用结论

- Gate 0 编译：NOT RUN。用户明确要求由其打开编辑器编译，本轮没有启动 Unity 或执行客户端 C# 编译。
- Gate 1 Unity 测试：NOT RUN。同上；静态资源检查不能代替运行时测试。
- Gate 2 交叉验证：PASS（仅静态资源/配置/入口调用链）；Unity 实际对战与 UI 检查 NOT RUN。
- Gate 3 运行统计与性能：NOT RUN。
- 独立代码审查：PASS，审查人 `/root/review_integration`，与三条实现通道独立。含弓箭挂点补充接入的最终复审。

## 未覆盖项、已知风险和人工门禁

1. 用户打开 `D:\Nb\Client` 等待导入与编译，检查 Console；本报告不声称编译通过或错误为零。
2. 实际对战分别检查剑士、枪兵、弓兵、盾兵、双手兵、刺客和未替换法师/骑兵；红蓝双方均检查待机、移动、攻击、朝向、受影响换色和恢复。
3. 检查每次普攻一次出手、原技能和投射物正常、攻速变化、暂停恢复、死亡回收/再次生成无残留回调；弓箭在左右朝向下均应与持箭和新箭槽对齐。
4. 检查卡牌复用与滚动裁切、己方/敌方详情、解锁连续展示、招募暂停待机和主界面阵容。UI 预览按资源地址共享、256² ARGB32、12 fps，仍需目标设备评估渲染成本。
5. 原素材 Onehanded 系无 Idle/Death，采用 Walk 首帧静止待机及 Fall 死亡表现；未声称恢复完整 Bad North 原版游戏逻辑。角色统一 scale=2.5 是接入初始归一化，最终体型、武器层次和视觉布局需用户验收。
6. 没有修改/运行构建工具、生成 Addressables Player Content 或上传资源。本次只准备本地编辑器接入结果。

## 人工交接

当前结论：本地资源和代码已接入，静态引用与配置不变检查通过；实际编译和可见效果等待用户按要求在编辑器执行。打开现有项目即可检查正式战斗与界面，无需执行 Bad North 的 Prepare 菜单来启用本次替换。

人工确认后下一步：针对 Console 或具体角色表现修复剩余问题，再完成实际对战/设备验收；未经这一步不宣称完整运行验收通过。

后续完成审计：再次执行静态资源验证仍 PASS（480 / 140 / 286，84 替换 / 72 保留 / 156 GUID）。只读检查未发现运行中的 Unity 进程，也没有可读取的本机 Unity Editor.log，因此没有新增的编辑器编译或运行结果可供确认。当前剩余验证依赖用户打开编辑器；本轮未启动任何编译或编辑器进程。等待外部验证的阻塞审计从本次确认开始计数，不将重复静态检查视为运行验收进展。

阻塞交接：实现交付轮及随后两轮目标续行均停在同一人工编辑器验证门禁；最新只读检查结果为 UnityProcessCount=0、EditorLogExists=false。代码/资源实现与独立静态审查已完成，整体运行验收尚未证明完成。目标转为 blocked 等待用户编辑器结果，不自行编译，不再重复无变化的静态验证。用户提供编译/对战结果后继续针对性处理。

## 收尾与标准沉淀

范围、静态门禁、独立审查和复盘已完成，复盘见 `production/retros/badnorth-roster-replacement-20261013.md`。无需新增标准：当前标准已覆盖资源闭环和人工视觉门禁，素材适配参数及预览方案尚待实际运行验收。任务保留为待用户编辑器验证，不将未执行的编译和运行门禁视为通过。
