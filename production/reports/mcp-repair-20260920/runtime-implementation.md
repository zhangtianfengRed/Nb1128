# 运行时实现通道（进行中）

负责人：/root/repair_runtime。Unity/MCP操作及执行验证由主代理负责；本通道不启动Unity、不修改存档。

## 编辑前基线

原始文件副本见runtime-baseline，未还原/覆盖其他通道文件：

| 文件 | 原SHA256 |
|---|---|
| ResMgr.cs | 020CF5E326B604573CE7BC767EEFC268A399604F146A100BD196FE19A29A4282 |
| RoundSkillOptionItem.cs | 0329709F2E7717F49C71BEDA89BCF08185816256C3B14CC91990A71A59C77E91 |
| MainRewardEffectView.cs | B46544F67067FF7F96ACE33C126B63873CFC60B552A3FE3CF440802CF4397398 |
| BaseHome.cs | 2D4ECB0176668FF446174C2D67CA4E14E8BC9A6D8EFAF321C40D6135BDD8C913 |
| Loading.cs | 2F0FD7C0C3CE118DC2A1A738C3E97158180F11F74E640C5E5D9C75A067FA2BAC |

## 已实施

- U01：GetAssetCache允许缓存尚未初始化时走Resources加载；Init不再丢弃Loading/ExecuteAlways提前写入的缓存与来源。避免空引用和提前预热引用被无主丢弃。不吞原异常日志，不改全局加载策略。
- U07：确认Blue_Spear01 prefab内SpineAnima激活，但旧maoe子模型m_IsActive=0且保留Animator。原TryPlayIdleAnim缺少Spine分支却includeInactive选择旧Animator。新逻辑优先对可见Spine播放idle且使用UnscaledTime；fallback仅查询激活、初始化的Animator，不打开旧模型。
- 图标稳定性：每次RefreshIcon（包括非召唤/无效数据）、OnDisable和OnDestroy使旧token失效；Sprite也经过同一token校验。眼睛隐藏/恢复时重新刷新，慢加载不会覆写后来卡片。
- U05：MainRewardEffectView原目标Punch没有放入activeTweens，Hide只复位比例，未终止该目标Punch；已补专属ID终止、目标KillOnDisable链接、Owner隐藏/销毁清理、清除目标引用缓存与重入保护。BaseHome伤害组Punch和延迟隐藏增加目标/owner链接。旧日志无精确owner，不能把源码缺陷定位写成原操作路径已稳定复现。
- 后台恢复：StartCdnPredownloadLabelOnce区分查询失败(-1)与真实0大小成功；失败保留异常文本并按2到60秒退避，单操作60秒超时；finally回收句柄，Loading.OnDisable停止本owner协程并显式取消其任务，generation避免旧迭代器污染新任务。未改变付费/广告/奖励/战斗数值。

## U02 尚待定位

新增只读菜单Tools/MCP Repair/Scan Addressable Missing Scripts，扫描Addressables条目递归依赖的Prefab/asset/psb/fbx，记录精确资产和对象缺失组件数量、加载时MissingScript日志。不移除、不保存、不脏标记资源，不全工程清理。输出addressable-missing-scripts.txt。主代理执行扫描后按证据限定实际修复。

## 验证

新增McpRepairRuntimeTests（当前11项），隔离测试覆盖：缓存先于Init、图标token替换/隐藏、无效Animator、真实枪兵Spine idle与旧模型保持隐藏、奖励Punch隐藏清理、owner取消任务恢复可重试，以及大小查询失败/invalid不假成功、0/10大小成功路径。另按独立审查补pending handle交错：非owner取消无效、A取消、B同label启动、旧迭代器恢复不释放B、旧provider迟到完成正确释放、B成功回收。下载测试使用独立ResourceManager，不触网、不下载、不清当前缓存。测试不发奖励、不使用GM、不保存场景。

主代理首轮6项中4通过、2失败：测试错误假定非ExecuteAlways组件在EditMode会自动收到OnDisable。已改显式调用真实生命周期hook，不弱化token/tween/比例断言；PlayMode自动派发仍单独验证。第二轮runtime9/10通过，failed-query测试对IsValid的时机假定不正确：Addressables 1.22.3失败完成会保留deferred callback引用，Release后需Update清理。测试现使用专属manager.Update(0)等待该内部引用释放，不泵全局manager；生产实现已在退避前释放owner句柄。待最终重跑。

第三轮发现测试调用ResourceManager.Update不可访问（CS1061），该轮运行旧assembly，不能计当前版本验证。已依据本地包源码ResourceManager.cs:1195的internal void Update(float)，改成精确签名反射，仅作用于测试自有manager；当前源码已冻结，待主代理compile4及11项结果。此编译错误为本轮测试代码引入并修正，未隐瞒。

主代理已执行前两轮编译/测试，最新测试修正待复跑。静态检查确认更改仅上述5个生产脚本及新增Editor测试/诊断；视觉动画和目标小游戏真机仍需人工门禁。U02两轮依赖扫描无缺失结果，但旧版本诊断未明确包含settings，v2增加settings递归依赖和逐root旧栈native API查询；未得到v2和fresh启动证据前U02不能标已修复。
