# 首批五角色战斗/UI接入

资源及接入正式冻结。最终在关羽真实握手几何补齐后，执行一次 `--write` 同步，再执行默认只读验证，两次 exit 0。

- 1006法师、1011雅典娜、1012关羽、1013凯撒、1015查理：每ID三品质×双方，共30包装。
- 原15已替换角色90包装及其他未替换36包装，共126包装字节保持；全部156包装meta及配置JSON保持。
- 合计120已映射/36仍保留原视觉；7748既有文件通过保护哈希。
- 329可达资源及对应metadata引用闭包；17个角色材质验证透明queue3000/ZWriteOff（已停用原生shadow的Decal不纳角色材质队列）。
- 目标包装根/body/碰撞/攻击及受击挂点等保留文档hash相等，仅body的可视子树引用及新可视文档更新。
- 每新源root scale有限且正值、Animator/BadNorthCharacter/新marker同root、动作三数组等长且索引对应；法师有Cast且动作列表无Heal。

五个源位置均为 `Client/Assets/BadNorthReusable/GeneratedHeroes/Curated_<ID>_<Name>/Curated_<ID>_<Name>_Animated.prefab`（实际完整路径以 `curated-prefab-manifest.json.mapping` 为准）。关羽使用Spearman独立长柄挂点，查理使用Tank原生武器；技能计数、吸血、范围、跳跃、减速、真实伤害以及数值完全由原配置/技能代码维持。

法师保Priest家族施法释放合同以兼容既有桥接，但新动作列表不暴露Heal；成功治疗通知仍只由原治疗业务发出，法师IceBall不调用该通知。查理原技能调用walk并在角色根DOJump，落地直接结算既有AoE，不叠新Plunge位移、不新增动画伤害事件。

## 有界共享变更

`BadNorthUIPreview` 精确新增五ID门控；仅新root含 `BadNorthCuratedVisual` 才用sourceScale/2.5恢复作者体型，其他角色仍Vector3.one。新包装源scale为作者rootScale×2.5。

`BattleUnitTint` 仅marker后代在effect参数纯白时使用可调teamTintStrength默认0.12；非白受击/冰冻反馈仍用旧Amount1。没有marker的所有旧角色及旧组装器作品始终Amount1。新marker未加入旧Priest/旧作品。

Creator及BadNorthBuild的本轮源保护变更由hero lane所有，单独独立复核。哈希例外只放行这两个确切文件、上述Tint/UI及Preview场景；没有放宽其他共享runtime/素材。5授权hook最终hash及所有可达新旧依赖hash均写入manifest。

## 可重复命令

解释器：`C:/Users/admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe`。

从D:/Nb执行 `production/scripts/badnorth-curated-integrate.py` 为默认只读验证。显式 `--write` 才同步本批30可视子树；必须已有本轮基线，不会因缺基线静默重设。历史 `badnorth-integrate-prefabs.py` 的90/66全量断言属于上一批事实，不能再把其历史retained集合当作本轮未变范围，也不要运行其旧全量写入覆盖新作品。

基线：`integration-before.json`、`integration-wrapper-before.zip`。本轮新manifest：`curated-prefab-manifest.json`。独立review还持有原66包装zip和更广资源/源码保护基线。

## 视觉证据及边界

`contactsheet-first.png` 为最终五源和原PC对照（hero lane刷新）；`motion-reference-contactsheet.png` 为Athena/Caesar/Charlie新/原24代表姿态，读取实际anim向量Hermite与PPtr切帧，使用同一CPU正交相机。后者早于关羽握手修复，未包含关羽，故不作为最终关羽握点证据。

这些检查是离线资源与序列化检查；未启动Unity、未编译、未执行Editor实际保存或运行战斗。最终游戏内动态表现、受击效果及人工美术验收仍需用户检查。没有commit/push。
