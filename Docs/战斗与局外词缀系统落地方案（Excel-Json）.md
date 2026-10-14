# 战斗与局外词缀系统落地方案（Excel-Json）

## 1. 目标与边界

### 1.1 目标

在现有项目架构上新增词缀系统，满足以下要求：

- 词缀分为三类：`仅战斗阶段生效`、`仅准备阶段生效`、`局外生效`。
- 战斗阶段效果统一按“Buff化”实现：Buff存在时生效，Buff消失即失效。
- 配置继续走现有 `Excel -> Json -> RefMgr` 链路，不新增编辑器。
- 词缀来源支持扩展：后续可挂接宝石随机词缀、兵种等级/品质解锁词缀。

### 1.2 非目标（本期不做）

- 不做可视化编辑器。
- 不做表达式/脚本型规则引擎（如 Lua 条件表达式）。
- 不做跨系联动词缀（战斗内逻辑直接改局外奖励的复杂链式联动）。

## 2. 术语与阶段定义

### 2.1 阶段定义

- `准备阶段`：`FightMgr.OnStartArrange()` 到 `FightMgr.OnStartAttack()` 之间。
- `战斗阶段`：`FightMgr.OnStartAttack()` 到 `FightMgr.OnStopAttack()` 之间。
- `整局战斗`：`FightMgr.OnPrepare()` 到 `FightMgr.OnEndFight()`。

### 2.2 首次语义

- `每个战斗阶段内首次`：同一词缀实例在当前战斗阶段仅触发一次，阶段切换后重置。
- `整局首次`：同一词缀实例在整局内仅触发一次。
- `最多生效x次`：跨阶段累计次数上限。

### 2.3 Buff语义（关键约束）

- 词缀效果通过Buff状态驱动，不允许同一攻击链路无限递归触发。
- 例如“额外攻击x次”：每次攻击动作至多触发一次额外攻击结算；触发后进入正常攻击CD，下次攻击动作再重新判定。

## 3. 配置方案（Excel -> Json）

## 3.1 新增Excel表

在 `xls(1)/xls/` 下新增：

1. `Affix.xlsx`（核心词缀定义）
2. `AffixPool.xlsx`（随机池，给宝石系统用）
3. `SoliderAffixUnlock.xlsx`（兵种等级/品质解锁词缀）

同时更新 `tb2xlsx.txt` 映射（示例）：

- `tb_affix_ref.lua <--> Affix.xlsx`
- `tb_affix_pool_ref.lua <--> AffixPool.xlsx`
- `tb_solider_affix_unlock_ref.lua <--> SoliderAffixUnlock.xlsx`

> 命名以最终导表工具实际规则为准，但 `RefMgr.GetRef<T>(...)` 里的字符串必须与生成的 Json 文件名一致。

## 3.2 `tb_affix_ref` 字段建议

| 字段 | 类型 | 说明 |
|---|---|---|
| id | int | 词缀ID |
| name | string | 名称/调试名 |
| scope | int | 生效域：1战斗阶段，2准备阶段，3局外 |
| triggerType | int | 触发条件枚举 |
| triggerPara1~6 | int | 触发参数（按枚举解释，浮点建议/1000） |
| targetType | int | 目标筛选器枚举 |
| targetCamp | int | 目标阵营：1友方，2敌方，3自身 |
| targetPara1~4 | int | 目标筛选参数（兵种/阈值等） |
| effectType | int | 效果枚举 |
| effectPara1~8 | int | 效果参数（按枚举解释，浮点建议/1000） |
| durationMs | int | Buff时长，0=瞬时/常驻 |
| intervalMs | int | 周期效果间隔，0=非周期 |
| maxPerPhase | int | 每阶段最大触发次数（0=不限） |
| maxPerMatch | int | 整局最大触发次数（0=不限） |
| stackMode | int | 叠加模式：1可叠加，2刷新时长，3取最大 |
| maxStack | int | 最大层数 |
| priority | int | 生效优先级 |
| desc | string | 策划备注 |

## 3.3 `tb_affix_pool_ref` 字段建议

| 字段 | 类型 | 说明 |
|---|---|---|
| id | int | 行ID |
| poolType | int | 池类型（宝石、活动等） |
| poolKey | int | 子池键（如宝石品质） |
| affixId | int | 对应 `tb_affix_ref.id` |
| weight | int | 权重 |

## 3.4 `tb_solider_affix_unlock_ref` 字段建议

| 字段 | 类型 | 说明 |
|---|---|---|
| id | int | 行ID |
| soliderType | int | 兵种类型 |
| minLevel | int | 最低等级条件 |
| minQuality | int | 最低品质条件 |
| affixId | int | 对应 `tb_affix_ref.id` |
| grantMode | int | 授予模式（达成即永久、仅当前战斗等） |

## 4. 运行时架构

## 4.1 新增模块

建议新增目录：`Client/Assets/Src/Game/Modules/Fight/Affix/`

- `AffixMgr.cs`：加载Ref、构建词缀实例、对外入口。
- `FightAffixRuntimeData.cs`：本局运行态（触发次数、首次标记、Buff实例）。
- `FightAffixEventHub.cs`：统一事件分发（攻击、受击、死亡、击杀、阶段切换等）。
- `FightAffixConditionEvaluator.cs`：条件判定。
- `FightAffixTargetSelector.cs`：目标筛选。
- `FightAffixEffectExecutor.cs`：效果执行。

## 4.2 现有代码接入点

1. `FightMgr`
   - `Init/OnPrepare`：初始化词缀运行态。
   - `OnStartArrange`：发准备阶段开始事件。
   - `OnStartAttack`：发战斗阶段开始事件。
   - `OnStopAttack`：发战斗阶段结束事件。
   - `OnEndFight`：清理运行态。

2. `BaseLiving.DealDamageTo`
   - 攻击前后发事件：用于“攻击时/与某血线敌人战斗时”等条件。

3. `BaseLife.ChangeHp`
   - 处理血线阈值跨越（首次低于x%、高于x%）。
   - 记录本次伤害来源（用于死亡归因）。

4. `BaseCollisionalMgr.OnCheckState`
   - 在 `Die` 分支触发死亡事件并归因击杀。

5. `EnemyMgr.OnAddData` 与/或 `SoliderMgr.OnAddSoliderData`
   - 触发“获得x个y兵”事件（区分准备阶段/战斗阶段）。

6. `FightStatisticsMgr.OnSettlement`
   - 执行局外词缀（奖励倍率、段位积分倍率）。

7. `BaseCollisionalMgr.OnCheckResult`
   - 在胜负确定时快照局外条件（例如“胜利且我方城墙满血”）。

## 4.3 事件模型（最小集合）

- `OnPreparePhaseStart(phaseIndex)`
- `OnBattlePhaseStart(phaseIndex)`
- `OnBattlePhaseEnd(phaseIndex)`
- `OnBeforeAttack(attacker, target, context)`
- `OnAfterAttack(attacker, target, context)`
- `OnHpThresholdCross(unit, fromPct, toPct)`
- `OnUnitDead(dead, killer)`
- `OnUnitKill(killer, dead)`
- `OnGainSolider(camp, soliderType, count, phaseType)`
- `OnSettlementContext(result, fullHpWin, rewardsBase)`

## 5. 词缀能力映射（本期清单）

### 5.1 战斗阶段

本期支持你提供的全部战斗阶段触发/效果，按以下策略落地：

- 属性增益类：转为统一属性Buff（攻击/血量/护甲/攻速/移速/免伤/暴击）。
- 条件伤害类：在 `OnBeforeAttack` 修改 `HurtData`。
- 斩杀类：命中后检测目标当前血线，达阈值直接置死。
- 每秒类：使用运行态定时器（按阶段或整局绑定）。
- 阈值首次类：依赖“跨阈值事件 + 首次门控”。
- 复活概率/次数：作为状态Buff存储剩余次数。
- 阵亡爆炸/阵亡召唤：挂死亡事件处理，带触发门控。

### 5.2 准备阶段

- 进入前X个准备阶段：发放额外Y兵种。
- 每准备阶段：发放额外地上buff。

### 5.3 局外

- 触发：`城墙血量100%获胜`（快照条件）。
- 效果：`奖励x5`、`段位积分x3`（可同触发多效果）。

## 6. 与现有系统耦合策略

### 6.1 与Buff系统

- 优先复用现有 `BuffMgr/BuffCenter` 能力（定时、无敌、燃烧等）。
- 词缀特有状态（如“额外攻击次数”“首次标记”）放在 `FightAffixRuntimeData`，不污染通用Buff类。

### 6.2 与结算系统

- `FightStatisticsMgr.OnSettlement()` 里先计算基础奖励，再应用局外词缀倍率，保证结算展示与实际发放一致。
- `FightBalanceView` 维持现有发奖流程，不改UI链路。

### 6.3 与后续宝石系统

- 宝石系统只需提供“本局生效词缀ID列表”给 `AffixMgr`。
- 随机逻辑由 `tb_affix_pool_ref` 配置，不写死在客户端逻辑。

### 6.4 与兵种拓展

- 兵种等级/品质达到条件时，从 `tb_solider_affix_unlock_ref` 注入词缀。
- 只改“词缀来源解析”层，不改事件/执行层。

## 7. 实施计划（无编辑器版）

### M1（5~8人天）：配置与骨架

- 新增 Ref 结构体与 `RefMgr` 读取接口。
- 新建 Affix 运行态模块骨架与基础事件总线。
- 打通 Excel->Json->Ref 加载链路（含 `tb2xlsx.txt` 映射）。

### M2（8~12人天）：战斗阶段核心能力

- 接入攻击/受击/死亡/击杀/血线/阶段事件。
- 实现属性Buff、阈值首次、每秒触发、复活次数、斩杀、百分比伤害。
- 完成“额外攻击x次”的非连锁实现（单动作最多额外一次）。

### M3（4~7人天）：准备阶段与局外

- 准备阶段发兵/地上buff。
- 局外满血获胜奖励倍率与段位积分倍率。
- 结算链路一致性校验。

### M4（4~7人天）：联调与验收

- 配置容错、日志、断言。
- 回归测试与性能压测。

## 8. 验收标准

## 8.1 功能验收

- 清单内每条词缀可通过配置独立生效。
- 同一触发多效果可同时生效。
- “每阶段首次/整局首次/最多X次”语义准确。
- “额外攻击”无递归链式触发。

## 8.2 一致性验收

- 结算面板展示值 = 实际发放值。
- 退出战斗（`levelResult=3`）不触发局外词缀奖励。

## 8.3 性能验收

- 60+单位场景下，词缀系统每帧分配趋近0（避免GC尖峰）。
- 阈值检测与目标筛选有缓存/短路逻辑，不出现明显帧抖动。

## 9. 风险与规避

- `死亡归因不准确`：在 `ChangeHp` 记录最后伤害来源并在死亡时读取。
- `阈值抖动重复触发`：使用跨阈值判定（from/to）而不是“当前值满足就触发”。
- `配置错误导致异常`：对枚举越界、目标为空、参数非法做降级与告警日志。
- `表名不一致导不出`：导表映射与 `RefMgr` 字符串统一管理并入检查清单。

## 10. 交付物

1. 代码：
   - Affix模块（事件、条件、目标、效果、运行态）
   - Ref扩展（`RefEnum.cs`、`RefMgr.cs`）
   - 战斗/结算关键接入点改造

2. 配置：
   - `Affix.xlsx`
   - `AffixPool.xlsx`
   - `SoliderAffixUnlock.xlsx`
   - `tb2xlsx.txt` 映射更新

3. 测试：
   - 词缀功能用例表（按触发类型覆盖）
   - 局外结算对账用例

---

该方案为“无编辑器、走现有Excel-Json路径”的最终落地版本，优先保障可配、可测、可扩展，并与现有 `FightMgr / BuffMgr / FightStatisticsMgr` 兼容。
