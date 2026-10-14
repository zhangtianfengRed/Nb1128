# 伤害诊断分配最小修复

- 实施：/root/repair_damage_allocations；独立审查交 /root/inspection_performance_audit。
- 平台/范围：现有 Unity Editor 验证与小游戏共用运行时代码；仅 AffixMgr.ApplyRuntimeDamageModifiers 的日志构建。未制定未经批准的 FPS/设备预算。
- 基线：performance-baseline/AffixMgr.cs.before，SHA256 `1DB63F8D6429B3430DA7D84DFA5469DB909E8272CA7CECF6AC2B4868D02D2AFD`。正常日志关闭时每击仍创建两份 StringBuilder(128)，命中修饰项时继续格式化与拼接。
- 修改：捕获一次 BattleLogger.IsEnabled；仅启用时创建局部 builder；11 处 Append 与最终 ToString/TrimEnd 同一开关门控。没有复用共享 builder，不产生重入串日志风险。开启时仍保留原始逐项顺序、换行、公式 trace 或 battleLogCause 目标。
- 数值不变：addMul/reduceMul 累加、所有条件、Random.Range 位置与次数、伤害乘法与 formulaParams 数值写入均原位保留。没有修改 S03、S04 或其他模块。

## 修改清单

1. Client/Assets/Src/Game/Modules/Fight/Affix/AffixMgr.cs（仅1680附近方法）
2. Client/Assets/Editor/AffixDamageDiagnosticTests.cs（新增隔离 EditMode 测试）
3. 同名 .meta
4. 本报告与 baseline 原始副本

## 验证与待执行项

- 已执行静态等价检查：移除本次诊断门控和局部开关声明后，整个 AffixMgr.cs 与基线（换行标准化后）逐字符相等，结果 True；11 个 Append 门控。无其他战斗语义差异。
- 测试共6例：英雄/非英雄固定随机种子、两次随机修饰（含反向上下界）日志开关伤害/倍率/完整 Random.state 等价；开启日志两种目标的精确文本对照；无修饰/多修饰1000次关闭日志分配计数与旧路径两 builder 最低分配对照。
- 分配测量先预热100次并缓存私有方法 delegate，测量区间不含反射/构造/断言，GC计数器不支持时明确 Ignore 而非假通过。只测该方法，不声称整击零分配。测试保留/恢复 Random.state、日志开关，仅临时不可见对象及独立 manager，不初始化存档或发战斗事件。
- 主代理统一执行 Unity 编译、6项 EditMode 与 Console，子任务未操作 Unity/MCP/UI，不声称测试已通过或已有帧时收益。
- 修复后源码 SHA256：`981D20798412097FAF95C6B62798E2F419747284C669B149C54CEEF81EF2CFAA`。
- 未测：真实手机帧时间、全战斗GC、P95/P99；不把旧巡检的Editor句柄趋势认定为已修复泄漏。真实渠道/设备体验仍人工门禁。

## 首轮失败与测试修正

- 20260920-115616-426-targeted-results.json 中本类首轮6项有4失败：两项伤害期望为单一乘法表达式、与生产连续float字段写回相差约1ULP；两项分配正对照与被测路径都返回0。保留原失败证据，不视作生产数值回归或分配优化通过。
- 修正期望为两次 HurtData.hurtVal 字段乘法写回，理论值允许2e-5绝对浮点舍入差、倍率2e-7；另将日志关闭与开启实际伤害/两个倍率精确互比，完整Random.state仍精确检查，未放宽开关等价要求。
- 分配正对照先构造2000个StringBuilder并保留到数组，逐项读取容量并验证总256000，计数器仅在观测到正分配后才测伤害路径。若API存在但计数仍0，则明确Ignore并提示 NOT MEASURED / Unity Profiler GC.Alloc 门禁；绝不把两侧0当作零分配证据。
- 只修改专属测试，本轮生产 AffixMgr.cs 无新增改动。主代理须重新编译/运行并记录Pass/Ignore；此补充不是已通过结论。
