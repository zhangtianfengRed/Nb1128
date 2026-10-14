# 性能基线：巡检阶段记录，非优化验收

## 目标环境与范围

- 实际环境：Windows Unity Editor 2022.3.62f3c1，Client工程，PID35428。
- 当前构建目标：Standalone Windows；代码包含DOUYIN_MINIGAME符号，不等于实际运行在抖音手机宿主。
- 场景：Main主界面、英雄卡池、普通战斗与失败结算。当前连续段为英雄卡池。
- 不进行代码、资源、构建设置优化；不构建、不上传。
- 正式性能门槛：Docs/Standards/project/performance-targets.md为空白模板，未确认设备档位或数值预算，不自行宣称达标。

## 已得基线

- Editor Stats截图：主界面约60FPS、40batches/14SetPass；英雄卡池约60FPS、90batches/47SetPass；失败结算约60FPS、33batches/16SetPass。不同场景不同时间单帧数据，不能当作分位帧时或稳定最低帧率。
- 结算停留18:40:44—19:00:54：23点PID相同、均响应；工作集2134335488—2222891008 bytes，Private3454906368—3457425408 bytes；句柄4044→4120。
- 英雄页19:06:54—19:37:09完成30分15秒采样，34点均响应；Private首尾减少4096 bytes，句柄5460→5575。独立核算见PERFORMANCE_AUDIT.md。
- 19:37—19:38开启内置CPU Profiler后停止录制，未开启Deep Profile；原始记录1938-hero-profiler.data（40,490,884 bytes，19:39保存）。抽查2867帧：CPU16.70ms，EditorLoop15.62ms，PlayerLoop0.92ms / GC Alloc0.5KB，分配位于GUI.Repaint。属于单帧，非平均/P95或手机数据。
- 没有强制GC、清缓存、卸载资源以制造更低内存。
- Profiler关闭后的第三段英雄页19:43:58—20:44:29完成67点/60分30.856秒采样，均响应；工作集净降17.621MiB、Private净降0.527MiB，句柄+270，约4.37个/分钟；来源待归因。

## 未测与解释边界

- 进程工作集/Private包含Unity Editor及插件，不能当作小游戏总内存、Mono堆或WebGL堆。
- 已保存CPU Profiler逐帧记录和单帧GC列截图；尚未形成GC逐帧分布、P95/P99帧时、手机温度/耗电、真实高负载战斗峰值。
- 句柄增加不是已定位游戏泄漏；存在Editor和MCP插件干扰，需保持阶段、PID、操作清单一致再分析。
- 包体/首包、渠道限制、真机内存预算未进行本轮构建验证。

## 后续只读诊断

23:51收尾更新：E段90分46.258秒/100点已完成，五段累计291点全部响应，首尾跨度合计4小时22分13.783秒。E工作集-92.773MiB、Private-1.973MiB、句柄+426（拟合4.594/分钟），末10间隔进程CPU高于首10间隔需归因。独立复核已完成；无优化实施，不签手机性能通过，不再启动新Profiler或新驻留段。

22:17更新：D段20:53:28—21:53:58已完成67点，均响应，WS+1.094MiB、Private+0.949MiB、句柄5001→4538，中间明显回落后有缓慢增长，独立详算见PERFORMANCE_AUDIT.md。A/B/C/D合计191点，不是六小时连续帧采样。22:17开始E段90分钟主界面驻留，Profiler保持关闭，不再新增捕获干扰基线。

1. 完成当前固定场景采样，保存截图和控制台快照。
2. 打开内置Profiler获取可用的CPU/GC视图，不打开Deep Profile，不触发构建或修改导入设置。
3. 单独标注Profiler打开后的测量，不能与无Profiler段直接判优化收益。
4. 专项审查由inspection_performance_audit独立核算既有证据；未实施优化，无“优化后收益”与发布通过结论。

## 证据

- process-samples-20260919-184044.json
- process-samples-20260919-190654.json（完成）
- 1938-hero-profiler.data、1944-profiler-hero-hierarchy.png
- process-samples-20260919-194358.json、2044-hero-soak-complete.png、PERFORMANCE_AUDIT.md（C段独立复核）
- process-samples-20260919-205328.json、2154-settlement-soak-complete.png（D段完成并独立复核）
- process-samples-20260919-221722.json、2348-main-soak-complete.png（E段完成并独立复核）
- 2048-battle-session-profiler.data（40,922,212 bytes，20:49保存；第三局短时记录，未形成分位帧时/精确阶段标注，不作为高负载通过证明）
- 1855-settlement-soak.png、1904-startup-1080x1920.png、1914-hero-soak.png
- SESSION.md / COVERAGE.md
