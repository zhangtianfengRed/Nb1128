# 显示为空回归：修复与验证

日期：2026-10-14。范围：用户反馈替换后战斗和 UI 的角色为空。前一轮资源闭环与独立静态审查没有覆盖 SpriteRenderer 属性块的渲染优先级，不代表实际可见验收通过。

## 已确认的实现缺陷

`BattleUnitTint.ApplyEffect` 原先对所有 Renderer 都安装材质槽级 MaterialPropertyBlock，只写入阵营色和强度。Unity 2022.3 的 Renderer.SetPropertyBlock 文档明确：renderer 级和材质槽级属性块同时存在时，只使用材质槽级属性块，并不合并。

Bad North 的身体 Shader 把 `_MainTex` 标记为 PerRendererData；13 个源角色身体材质都没有固定 `_MainTex`，依赖 SpriteRenderer 随切帧提供编码纹理。原换色代码覆盖了这一动态绑定路径。独立审查读取贴图验证：以 English 系偏移为例，白色回落采样使部件查找落在透明边缘，SDF 覆盖为 0，身体片元被 clip 丢弃；其他部件偏移可能导致消失或错误解码，并非所有角色都能用同一个透明像素值解释。战斗和所有新角色 UI 预览都执行同一换色代码，因此这一缺陷可以同时影响两种显示入口。该机制有代码与资源证据，但尚未证明它是所有空白反馈的唯一原因，修复后的可见效果仍需用户重新运行确认。

官方依据：[Unity 2022.3 Renderer.SetPropertyBlock](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Renderer.SetPropertyBlock.html)。

## 修改

仅修改 `Client/Assets/BadNorthReusable/Runtime/BattleUnitTint.cs`：

- SpriteRenderer 改用 renderer 级 GetPropertyBlock/SetPropertyBlock，保留动态贴图绑定。
- 清除上一版留在材质槽 0 的旧覆盖，避免脚本热重载或对象复用后仍被旧路径遮住。
- 其他 MeshRenderer/Spine 的多材质处理保持原路径，仍按阵营色和 Buff 调色。
- 未改角色配置、Prefab、攻击/技能/数值、UI 相机或统一配色设计。

用户怀疑 Spine 入口不兼容的方向已专门核对：已替换角色的卡牌、详情、解锁、招募与阵容展示在进入原 Spine 分支前走新路径；战斗找不到 Spine 时会初始化 Animator，并由 BadNorthBattleAnimator 接管动作。未发现这些入口还要求替换角色必须包含 Spine 组件。详见上一层 `UI_BLANK_AUDIT_20261014.md`。

## 验证结果

- PASS（静态）：新 SpriteRenderer 分支使用无材质索引的 Get/Set，显式清除旧槽 0 覆盖；Mesh/Spine 分支保持材质索引方式。
- PASS：资源验证器最终 480 可达资源 / 140 动作引用 / 286 绑定路径，84 替换 / 72 保留 / 156 GUID；含 24 个持箭视觉。
- PASS：重新对比修改前的 23 份 Ref JSON，变化数为 0。
- 独立复审：`/root/review_integration`，最终结论和范围见本目录 `REVIEW.md`。
- Gate 0 编译、Gate 1 Unity 测试、运行渲染验证：NOT RUN。继续遵守用户要求，不主动启动 Unity 或编译客户端。
- Gate 2：PASS（仅上述静态资源、属性块和入口审查），不代表渲染验收。
- Gate 3 设备性能：NOT RUN。

## 日志证据更正

真实编辑器日志在 `C:\Users\admin\AppData\Local\Unity\Editor\Editor.log`，可读且记录项目 `D:\Nb\Client`；最新记录包含本次角色脚本和 Shader 导入，没有对应的 Bad North 加载异常或 Shader error。此前通过沙箱 LOCALAPPDATA 变量找不到日志的结论只适用于沙箱路径，不能据此断言真实编辑器日志不存在。读取已有日志不等于执行了新编译，也不能证明本次修复后的实际显示。

## 人工交接与剩余风险

请用户退出 Play，让其编辑器完成本次脚本导入/编译后重新进入游戏，先检查剑士/枪兵/弓兵在主界面、角色卡牌、详情和战斗的显示，以及红蓝阵营色。若仍为空，应结合具体入口、角色和新 Console 结果继续定位；目前没有声称整个空白问题已获得视觉确认。技能与数值保持不变。

## 复盘与标准沉淀

本次问题说明资源 GUID/路径闭环不足以验证可见性，必须区分 SpriteRenderer 的动态属性与 Mesh/Spine 的材质属性。修复局限于共用调色代码，未新增渲染体系或退回旧素材。暂不新增标准，先保留这次具体缺陷证据并完成用户视觉复验；现有流程的人工视觉门禁继续有效。
