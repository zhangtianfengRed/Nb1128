# 停止布阵访问已销毁场景

日期：2026-10-14。用户提供 Console 截图：11:54:53 同批出现 FightPanel scene/view 为 null、EnemyCenter 子中心为 null、FightBgItem/FightBgCenter/MyButton 已销毁等错误。

日志事实：`C:\Users\admin\AppData\Local\Unity\Editor\Editor.log` 对应调用栈为 `TimeManager.Tick → FightViewTop.OnChangeTime → FightMgr.OnStopArrange → FightPanel.OnStopArrange → 已销毁的场景/UI`。同类错误在更早日志中出现过，不能仅凭此次截图归因于新角色素材或宣称它就是角色不显示的原因。

目标：修复战斗倒计时和面板事件在隐藏、销毁、场景切换后残留的问题；正常布阵结束仍触发既有流程，不只删除报错或跳过真实战斗初始化错误。

分工：`/root/implement_battle` 为实现 owner，`/root/review_integration` 独立诊断/复审，主代理负责协调和记录。范围先限定到倒计时 owner 与战斗面板生命周期；不泛化改造整个 TimeManager，不改技能、数值、广告、经济或角色资源。

验证：静态生命周期调用链、取消重复/销毁/面板 Dispose/正常倒计时完成/重复进入，独立复审；保留用户不主动编译客户端的要求，真实退出/重进和编译由用户编辑器验证。
