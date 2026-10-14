# 战场显示修复验证记录

日期：2026-10-14。用户确认上一轮贴图修复后 UI 已正常显示，但战场仍空白。本轮修复战场渲染规则不兼容，实际恢复仍待用户重新运行确认。

## 证据与修改归纳

- 原新角色身体材质自定义队列 2040，装备 Billboard 为 2050、Palette 为 2061，身体 Shader 写深度；原项目 Spine 使用透明队列 3000 且不写深度。
- 当前激活的 `FightScenes/Map/bg` 引用 `Resources/Material/2to3.mat`，队列 3000、ZWrite 0、sortingOrder -10。此处不是停用的另一张默认 Sprite 背景。棋盘落点与新角色身体有正 Z 偏移；相机位于 Z=-10。新角色先绘、随后更靠近相机的地图可通过深度测试覆盖它，角色 SortingGroup 无法跨不透明/透明绘制阶段纠正该顺序。
- 主相机 mask=8147 已包含新角色的 Default 层；原 Spine 同样位于该层。未找到应修改相机剔除的证据。
- 修改 `Unlit_ColoredCharacter.shader` 为 Transparent、ZWrite Off，保留 SDF clip、透明混合和默认深度测试。
- 仅将 84 个替换 Prefab 实际引用的 13 个材质（11 个身体、Billboard、Palette）的自定义队列标量改为 3000。记录变更前后哈希与 GUID，详见 `material-render-queue-repair.json`。
- 原队列还承载身体与装备的内部顺序，因此生成器将旧队列差异转为新视觉内部的 sortingOrder 0/10/21，包括持箭节点；仍由现有 body SortingGroup 管理单位整体排序。角色根、body、碰撞体、挂点、原阴影不参与这次内部排序重写。
- 没有改角色位置、地图、相机、技能或数值；没有强制 ZTest Always。

## 执行过的验证

1. PASS：`production/scripts/badnorth-align-material-queues.py` 默认只读验证，13 个材质均符合清单；只还原队列标量即可匹配修改前哈希，meta 哈希不变。
2. PASS：`production/scripts/badnorth-integrate-prefabs.py` 默认只读验证，13 个实际引用材质队列 3000、Shader ZWrite Off、内部顺序 0/10/21；480 个依赖、140 个动作引用、286 个绑定路径闭环；84 个替换、72 个保留、156 个 GUID、包装节点和单位配置保持。
3. PASS：再次对比任务开始前的 23 份 Ref JSON，变化数为 0。
4. PASS：独立复审 `/root/review_integration`，无遗留 P0–P3，详见本目录 `REVIEW.md`。

## 门禁与未覆盖项

- Gate 0 编译 / Gate 1 Unity 测试：NOT RUN，用户明确要求自行打开编辑器编译，代理未启动 Unity 或调用编译。
- Gate 2：PASS（仅上述静态配置/资源/独立审查），实际可见性未验证。
- Gate 3 设备性能：NOT RUN。
- 用户已确认的 UI 恢复属于上一轮纹理修复结果，不是本轮战场修复的视觉证明。
- Billboard/Palette 为共享素材，其在独立 BadNorthPreview/环境资源与其他几何的相对排序可能受影响；纹理和颜色未改，预览与装备重叠需人工验收。

## 人工交接

请退出 Play，让用户编辑器完成文件导入后重新进入准备阶段和正式战斗。优先检查红蓝剑士/枪兵/弓兵是否出现，身体与装备、地图、基地的遮挡关系是否合理；再检查移动、攻击、死亡和复用，以及已恢复的 UI 是否仍正常。若仍有空白，应以新一轮具体入口、角色与 Console 为证据继续定位，不把本次静态通过当作画面已恢复。

## 复盘与标准沉淀

接入资源不只要检查 Shader Queue 标签，也必须检查材质的显式自定义队列覆盖和项目原有 SortingGroup 管线。此次将这项约束加入实际资源验证器，同时记录内部装备排序迁移，避免只改 Shader 而材质仍按旧队列绘制。无需新增全局标准，局部渲染契约已有生成器断言且实际视觉仍待用户验收。
