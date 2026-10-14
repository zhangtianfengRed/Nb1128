# 性能与稳定性独立专项：修复前候选

- 审查者：`/root/inspection_performance_audit`，独立于repair_runtime / repair_content；本通道不改游戏源码或资源，不操作Unity/MCP/UI。
- 范围：2026-09-20修复轮，优先生命周期、异步失效、加载阻塞、热路径分配；S03明确排除。本文件不是优化验收或最终code-review。
- 基线：旧巡检A—E有291个离散点、各段首尾跨度合计4小时22分13.783秒，Editor Private无持续净增长证据；Windows句柄增长后有709个回落，类型未定位。不得归因游戏泄漏。性能目标文档仍无批准设备档位与数值预算。

## 候选与优先级（源码推导，非新实机复现）

### P2：三选一旧异步预览可覆盖新数据

- `Client/Assets/Src/Game/Modules/Fight/RoundRecruit/UI/RoundSkillOptionItem.cs:185—218,244—260`：RefreshIcon先ClearIcon，但iconLoadToken仅在有效召唤分支递增；切换非召唤/空数据/无效预览不失效旧任务。旧召唤任务完成时token仍相等且对象active，即可ClearIcon并实例化旧兵种。OnDisable仅KillAppearTween，也不失效任务。
- 最小建议：每次换数据/清预览生命周期均推进代数，禁用/销毁使旧结果失效；保留ResMgr共享资源所有权，不能随单个UI取消去释放共享全局handle。可并入U07修复，不改变召唤数值。
- 验证：A召唤未完成→非召唤、空数据、无效id；A/B乱序完成；关闭再开；销毁后完成；最新数据图标不被旧结果覆盖。

### P2：预下载大小查询失败被当作0字节成功

- `Client/Assets/Src/Managers/ResMgr.cs:92—111`：bytes初始0；GetDownloadSize抛错、无效handle或异步Failed均不修改bytes；随后bytes<=0令task.state=2并返回成功。`Loading.cs:534`读取该成功标志，跳过等待；后续真实加载或可恢复，但后台预下载不会按其说明重试。
- 最小建议：显式区分查询Succeeded且Result=0与失败；失败复用退避路径，保留结构化原因；持有handle用可验证的清理路径。需要另验证Loading协程宿主销毁/停止时是否留下static state=1与handle，当前只是生命周期风险而非已证实泄漏。
- 验证：查询异常、invalid、Failed、0字节、正数字节、下载失败重试及取消后重启；不把Loading已有maxBlueDefaultUnitsBlockSeconds兜底误报为永久启动卡死。

### P2候选：日志关闭仍为每击构建伤害字符串

- `AffixMgr.cs:460,1680—1835`：OnBeforeDealDamage调用ApplyRuntimeDamageModifiers，无条件new两个StringBuilder(128)；有modifier时Append/格式化/ToString/TrimEnd，均不以BattleLogger.IsEnabled为前置。`BattleLogger.cs:24,40—50`只在日志API内返回，不能回收调用方已发生的分配。
- 最小建议：仅诊断trace惰性创建并受采集开关控制；数值addMul/reduceMul与随机抽样保持完整原顺序，不能将游戏计算整体放进日志条件。
- 验证：日志关时无modifier/多modifier分配比较；日志开时文本内容；固定Random.state验证开关前后伤害及随机序列相同；异步/重入下不复用全局StringBuilder制造互相覆盖。未测到GC/帧时收益，不宣称FPS改善。

### P2候选：S04免伤Clamp后撤销扣多

- `AffixMgr.cs:1585—1590,1652—1656`仍记录原始value1并Clamp到0.95，撤销减原始值；0.90+0.20→0.95→撤销0.75。RemoveExpiredModifiers调用RemoveModifier(true)，不止整局结束清空路径会触发。
- 不建议仅把appliedFloatDelta改为实际增量后就宣布解决：基础0.80，A+0.10、B+0.10被截断，先撤A时剩B应0.90，按实际增量会得0.85；撤销顺序仍改变结果。需明确基础值与仍生效修饰集合，兼容SkillCenterData等外部avoid写入后再选择重算方案。
- 验证：上限内/跨上限、A/B正序逆序撤销、到期、同affix替换/刷新、负值与下限、外部基础免伤变化、死亡/战斗结束。此项暂不实施，须主代理明确范围与业务语义。

## 不应混入本轮修复的扩大项

- 旧Editor句柄斜率、MCP idle timeout及stale缓存不能作为游戏资源泄漏或卡死证据；只在诊断层恢复会话，不改游戏来处理MCP。
- FightUnitAddressablesPreloader已有代数取消、active handle跟踪及20/30秒超时；当前未取得新缺陷复现，不能为了优化重写加载器/释放共享UI资源。保留Addressables owner及PackTogether规则。
- 资源导入压缩、图集、包体、首包与渠道上传：本轮无对应新基线，不做泛化改动。真实渠道/设备内存与体验继续是人工门禁。

## 后续独立审查门禁

等待实现方真实文件清单/基线diff与主代理编译、EditMode、Console证据。重点核对U01修复不得清空预热缓存，U02不得只屏蔽日志，U07不得吞异常隐藏错误资源，U05 tween必须有生命周期owner。内容通道需源配置与运行JSON一致、S03零改动。最终结论另写REVIEW.md；当前没有优化after-state，也没有通过结论。

## 实现后专项结论

冻结实现与68项实际测试已由独立REVIEW.md复核。日志关闭路径的两个builder与字符串构建已静态移除，数值/Random.state开关等价4项通过；分配计数器正对照0导致2项Ignored，量化分配结果为NOT MEASURED，没有FPS/GC收益百分比。图标代数与预下载owner/代数恢复已实施并有隔离测试，U05清理保持owner边界；S04未实施，U02仅本次未复现且未根因修复。限定实际代码改动审查PASS，但上述性能量化、PlayMode生命周期、渠道与听感门禁保留。未修复或宣称修复旧Editor句柄增长。
