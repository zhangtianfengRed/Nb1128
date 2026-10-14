# 布阵退出生命周期修复验证

日期：2026-10-14。用户截图 11:54:53 同批 15 条错误涉及已销毁的战斗场景、UI 和棋盘。日志中的核心调用为 `TimeManager.Tick → FightViewTop.OnChangeTime → FightMgr.OnStopArrange → FightPanel → 已销毁组件`。本轮只修这条已观察到的回调链，不认定它就是角色不显示的原因。

## 修改与影响范围

四个脚本：`FightViewTop.cs`、`FightPanel.cs`、`FightView.cs`、`FightBgCenter.cs`，修改前文件在本目录 `baseline/`。

- 倒计时、等待表情任务在阶段切换、隐藏、禁用、销毁时清除；清理使用注册时捕获的 TimeManager，不在销毁时创建单例。重复任务一并取消，晚到回调先检查 owner 是否仍存活、显示和启用。
- FightView 销毁通知其托管 FightPanel 解除事件。面板 Hide、Dispose 和视图销毁清除捕获的八项战斗事件、一项 UI 事件和延迟启动任务。正常 Hide 原有统计/音乐保留；销毁通知不再次提交结算或调用已销毁场景。
- 缓存面板再进入时重建已销毁的 scene/view；StopArrange 在面板关闭后不再处理旧调用，对 Unity 对象使用存活判断，同时保留有效战斗缺失依赖的诊断。
- 地图中心还拥有 `FightStartEffect`、`StartNextCard` 两个管理器事件。Show 去重，Hide 与直接销毁解除原 owner 事件；销毁时不调用已经失效的子 UI Hide。晚到事件不再启动已销毁组件的协程。
- 未改变角色资源、材质、技能、数值、计时配置或全局 TimeManager 调度算法。

## 验证与限制

`verify-lifecycle.py` 只读源码检查 PASS：倒计时生命周期、阶段去重、九个面板事件对、视图销毁/Dispose/缓存重建、两个地图事件对及正常计时流程仍保留。该检查是源码契约检查，不执行 Unity，也不能代替真实退出、重进、暂停和广告行为测试。

独立审查：`/root/review_integration`，最终状态见本目录 `REVIEW.md`。复审专门检查了招募眼睛、设置暂停、广告暂停等路径；当前实现中它们没有停用 FightViewTop 组件后依赖 OnEnable 恢复倒计时的既有路径。

- Gate 0 编译 / Gate 1 Unity 测试：NOT RUN。按用户要求未主动启动编辑器或编译客户端。
- Gate 2：PASS（上述源码/独立调用链审查），Unity 回调时序未验证。
- Gate 3：NOT RUN。

## 日志上下文与人工门禁

真实 Editor.log 记录此次 Play 进入时 Reload Domain 和 Reload Scene 均关闭，进入后约六秒出现上述错误；这支持跨 Play/场景生命周期残留，不要求用户通过更改编辑器选项掩盖问题。

请用户编辑器导入/编译后，检查正常倒计时与手动开战、准备中退出重进、重复进入 Play、场景直接销毁、设置/广告/招募暂停恢复，以及没有旧 StopArrange/StartNextCard 错误。角色可见性需与本轮生命周期错误分开验收。

## 已知范围与复盘

BulletCenter、SkillCenter 等其他已有模块仍有仅 Hide 解除事件的模式，本轮没有泛化改造它们，也不宣称所有场景生命周期问题已全部解决。若实际出现新的相关回调证据，再限定修复。

这次采用 owner 取消和事件解绑修复，而不是删除错误日志。现有规范已要求生命周期、独立审查和人工门禁；暂不新增全局标准，局部源码验证和复盘记录保留，实际运行门禁待用户完成。
