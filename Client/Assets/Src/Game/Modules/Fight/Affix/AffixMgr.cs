using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// 词缀系统入口：加载配置、维护运行时、响应战斗事件、驱动条件/目标/效果三段式执行。
/// </summary>
public class AffixMgr : BaseMgr<AffixMgr>, IMgr
{
    public MapData data;

    private Dictionary<int, AffixRef> affixRefs;

    public float GetLivingCampDamageMultiplier(ERoleCamp camp)
    {
        if (this.runtime.currPhase != EAffixPhaseType.Battle || this.data == null)
            return 1f;

        var allies = camp == ERoleCamp.A ? this.data.livingsA : this.data.livingsB;
        float reduction = 0f;
        foreach (AffixRuntimeState entry in this.runtime.states)
        {
            AffixRef reference = entry.Ref;
            if (entry.camp != camp || entry.scopeSoliderType <= 0 || reference == null
                || reference.effectType != (int)EAffixEffectType.LivingCampDamageReductionAura)
                continue;

            foreach (BaseLiving ally in allies)
            {
                if (ally is Solider soldier && soldier.ItemData?.Ref?.soliderType == entry.scopeSoliderType
                    && soldier.State != EFightRoleState.Die && soldier.LifeData.currHP > 0f)
                {
                    reduction = Mathf.Max(reduction, reference.effectPara1 / 1000f);
                    break;
                }
            }
        }
        return 1f - Mathf.Clamp01(reduction);
    }

    public AffixRef GetScopedBattleAffix(BaseLiving owner, EAffixEffectType effect, EAffixTriggerType? trigger = null)
    {
        if (!(owner?.livingData is SoliderData soldier) || owner.State == EFightRoleState.Die)
            return null;

        AffixRef strongest = null;
        foreach (AffixRuntimeState entry in this.runtime.states)
        {
            AffixRef reference = entry.Ref;
            if (entry.camp == owner.Camp && entry.scopeSoliderType == soldier.Ref?.soliderType
                && reference != null && reference.scope == (int)EAffixScope.Battle
                && reference.effectType == (int)effect
                && (!trigger.HasValue || reference.triggerType == (int)trigger.Value)
                && (strongest == null || reference.effectPara1 > strongest.effectPara1))
                strongest = reference;
        }
        return strongest;
    }

    private readonly struct UnitAffixUnlockEntry
    {
        public readonly int MinLevel;
        public readonly int MinQuality;
        public readonly int AffixId;

        public UnitAffixUnlockEntry(int minLevel, int minQuality, int affixId)
        {
            this.MinLevel = minLevel;
            this.MinQuality = minQuality;
            this.AffixId = affixId;
        }
    }

    /// <summary>由 unit 表（<see cref="SoliderRef.unlockAffixId"/>）按兵种类型索引的解锁条目。</summary>
    private readonly Dictionary<int, List<UnitAffixUnlockEntry>> unitAffixUnlockByType = new Dictionary<int, List<UnitAffixUnlockEntry>>();

    private readonly List<int> externalAffixIds = new List<int>(32);
    private readonly List<int> pickedAffixIds = new List<int>(64);
    private readonly List<BaseLiving> targetBuffer = new List<BaseLiving>(64);

    private readonly FightAffixRuntimeData runtime = new FightAffixRuntimeData();
    private readonly FightAffixEventHub eventHub = new FightAffixEventHub();
    private readonly Dictionary<int, int> gainSoliderCountByPhaseKey = new Dictionary<int, int>(64);
    private FightAffixConditionEvaluator conditionEvaluator;
    private FightAffixTargetSelector targetSelector;
    private FightAffixEffectExecutor effectExecutor;

    private bool settlementCached;
    private FightAffixSettlementResult settlementCache = new FightAffixSettlementResult();
    private FightAffixSettlementResult settlementEvalResult;
    private bool isEvaluatingSettlement;

    /// <summary>当前词缀派发帧内，本次 <see cref="FightAffixEffectExecutor.Execute"/> 是否产生可观测效果（用于 maxPerPhase / maxPerMatch 仅在生效时计数）。</summary>
    private int affixConsequentialOutcomeCount;

    /// <summary>嵌套 <see cref="OnAffixEvent"/>（如普攻 → 附伤 → 再次 BeforeAttack）时保存外层计数，避免共享字段被内层 Reset 冲掉。</summary>
    private readonly List<int> affixConsequentialOutcomeStack = new List<int>(8);

    private struct ExecutingAffixFrame
    {
        public AffixRef Ref;
        public ERoleCamp OwnerCamp;
        public int ScopeSoliderType;
    }

    /// <summary>当前正在执行的词缀（用于战斗日志追溯）；与事件嵌套配合 Push/Pop。</summary>
    private readonly List<ExecutingAffixFrame> executingAffixStack = new List<ExecutingAffixFrame>(8);

    private void PushExecutingAffix(AffixRuntimeState state)
    {
        if (state == null || state.Ref == null)
        {
            return;
        }

        this.executingAffixStack.Add(new ExecutingAffixFrame
        {
            Ref = state.Ref,
            OwnerCamp = state.camp,
            ScopeSoliderType = state.scopeSoliderType,
        });
    }

    private void PopExecutingAffix()
    {
        int n = this.executingAffixStack.Count;
        if (n > 0)
        {
            this.executingAffixStack.RemoveAt(n - 1);
        }
    }

    /// <summary>
    /// 当前执行栈顶词缀的归属阵营/兵种是否与本次事件的攻击方一致（进攻向瞬时效果最后防线）。
    /// </summary>
    public bool ExecutingOffensiveAffixMatchesAttacker(BaseLiving attacker)
    {
        if (attacker == null || this.executingAffixStack.Count <= 0)
        {
            return false;
        }
        ExecutingAffixFrame top = this.executingAffixStack[this.executingAffixStack.Count - 1];
        if (attacker.Camp != top.OwnerCamp)
        {
            return false;
        }
        if (top.ScopeSoliderType > 0)
        {
            if (attacker.livingData == null || attacker.livingData.relationType != top.ScopeSoliderType)
            {
                return false;
            }
        }
        // 与 FightMgr.AddLife 一致：实际「我方/敌方」以存活列表为准，避免 Camp 与列表不同步时误放行
        if (this.data != null)
        {
            if (top.OwnerCamp == ERoleCamp.A)
            {
                if (this.data.livingsA == null || !this.data.livingsA.Contains(attacker))
                {
                    return false;
                }
            }
            else
            {
                if (this.data.livingsB == null || !this.data.livingsB.Contains(attacker))
                {
                    return false;
                }
            }
        }
        return true;
    }

    /// <summary>供效果代码生成战斗日志追溯文案（显式传入表行）。</summary>
    public string BuildAffixProcTrace(FightAffixEventContext ctx, AffixRef affix, ERoleCamp ownerCamp, int scopeSoliderType, string effectNote = null)
    {
        if (affix == null)
        {
            return string.Empty;
        }

        EAffixEventType evt = ctx != null ? ctx.eventType : EAffixEventType.None;
        return FightAffixTraceFormatter.FormatProcLine(affix, evt, ownerCamp, scopeSoliderType, effectNote);
    }

    /// <summary>使用当前词缀栈顶（正在执行的 state.Ref）生成追溯。</summary>
    public string BuildAffixProcTraceFromStack(FightAffixEventContext ctx, string effectNote = null)
    {
        int n = this.executingAffixStack.Count;
        if (n <= 0)
        {
            return string.Empty;
        }

        ExecutingAffixFrame f = this.executingAffixStack[n - 1];
        return this.BuildAffixProcTrace(ctx, f.Ref, f.OwnerCamp, f.ScopeSoliderType, effectNote);
    }

    /// <summary>瞬时修改本次普攻 hurtData（暴击率、伤害倍率等）时追加说明。</summary>
    public void AppendInstantAffixNoteToHurt(FightAffixEventContext ctx, AffixRef affix, string shortNote)
    {
        if (ctx?.hurtData == null || affix == null)
        {
            return;
        }

        ERoleCamp oc = ERoleCamp.A;
        int sc = 0;
        if (this.executingAffixStack.Count > 0)
        {
            ExecutingAffixFrame f = this.executingAffixStack[this.executingAffixStack.Count - 1];
            oc = f.OwnerCamp;
            sc = f.ScopeSoliderType;
        }

        string line = this.BuildAffixProcTrace(ctx, affix, oc, sc, shortNote);
        if (string.IsNullOrEmpty(line))
        {
            return;
        }

        if (string.IsNullOrEmpty(ctx.hurtData.battleLogCause))
        {
            ctx.hurtData.battleLogCause = line;
        }
        else
        {
            ctx.hurtData.battleLogCause += "\n" + line;
        }
    }

    private string BuildModifierAttributeChangeByline(int affixId)
    {
        if (this.affixRefs != null && this.affixRefs.TryGetValue(affixId, out AffixRef r) && r != null)
        {
            return FightAffixTraceFormatter.FormatModifierApplyLine(r);
        }

        return this.GetAffixName(affixId);
    }

    private void PushAffixOutcomeIsolation()
    {
        this.affixConsequentialOutcomeStack.Add(this.affixConsequentialOutcomeCount);
        this.affixConsequentialOutcomeCount = 0;
    }

    private void PopAffixOutcomeIsolation()
    {
        int n = this.affixConsequentialOutcomeStack.Count;
        if (n <= 0)
        {
            return;
        }

        this.affixConsequentialOutcomeCount = this.affixConsequentialOutcomeStack[n - 1];
        this.affixConsequentialOutcomeStack.RemoveAt(n - 1);
    }

    /// <summary>标记本次词缀效果已产生实际作用（伤害、修饰器、Buff、暴击强制、结算倍率等）。</summary>
    public void NoteAffixConsequentialOutcome(int n = 1)
    {
        if (n > 0)
        {
            this.affixConsequentialOutcomeCount += n;
        }
    }

    public override void Init()
    {
        base.Init();
        this.conditionEvaluator = new FightAffixConditionEvaluator();
        this.targetSelector = new FightAffixTargetSelector();
        this.effectExecutor = new FightAffixEffectExecutor(this);
        this.eventHub.EventRaised -= this.OnAffixEvent;
        this.eventHub.EventRaised += this.OnAffixEvent;
        this.RefreshRefs();
    }

    public override void InitData()
    {
        base.InitData();
        this.data = FightMgr.Instance != null ? FightMgr.Instance.data : null;
    }

    public void SetExternalAffixIds(List<int> affixIds)
    {
        this.externalAffixIds.Clear();
        if (affixIds == null)
        {
            return;
        }
        for (int i = 0; i < affixIds.Count; i++)
        {
            int id = affixIds[i];
            if (id <= 0 || this.externalAffixIds.Contains(id))
            {
                continue;
            }
            this.externalAffixIds.Add(id);
        }
    }

    /// <summary>
    /// 运行期新增已选词缀（用于三选一确认后生效）。
    /// </summary>
    public void AddPickedAffixIds(ERoleCamp camp, List<int> affixIds)
    {
        if (affixIds == null || affixIds.Count == 0)
        {
            return;
        }

        HashSet<int> newlyAdded = new HashSet<int>();
        for (int i = 0; i < affixIds.Count; i++)
        {
            int id = affixIds[i];
            if (id <= 0 || this.pickedAffixIds.Contains(id) || this.externalAffixIds.Contains(id))
            {
                continue;
            }
            if (this.affixRefs == null || !this.affixRefs.ContainsKey(id))
            {
                continue;
            }
            this.pickedAffixIds.Add(id);
            newlyAdded.Add(id);
        }

        if (newlyAdded.Count == 0)
        {
            return;
        }

        this.settlementCached = false;
        this.BuildRuntimeStates();
        this.TryTriggerCurrentPhaseForNewAffixes(newlyAdded);
    }

    private HashSet<int> CollectRuntimeAffixIdsSnapshot()
    {
        HashSet<int> set = new HashSet<int>();
        for (int i = 0; i < this.runtime.states.Count; i++)
        {
            AffixRuntimeState st = this.runtime.states[i];
            if (st != null && st.Ref != null && st.Ref.id > 0)
            {
                set.Add(st.Ref.id);
            }
        }
        return set;
    }

    /// <summary>
    /// 战斗内兵种升阶等导致解锁条件变化时重建运行态，并对新增词缀补当前阶段触发。
    /// </summary>
    public void RebuildUnlockAffixRuntimeAndTriggerNew()
    {
        HashSet<int> before = this.CollectRuntimeAffixIdsSnapshot();
        this.BuildRuntimeStates();
        this.settlementCached = false;
        HashSet<int> after = this.CollectRuntimeAffixIdsSnapshot();
        if (after.Count == 0)
        {
            return;
        }
        HashSet<int> newlyAdded = new HashSet<int>();
        foreach (int id in after)
        {
            if (!before.Contains(id))
            {
                newlyAdded.Add(id);
            }
        }
        this.TryTriggerCurrentPhaseForNewAffixes(newlyAdded);
    }

    public List<int> BuildUnlockedAffixPool(ERoleCamp camp)
    {
        HashSet<int> ids = new HashSet<int>();
        this.AppendUnlockAffixesByCamp(camp, ids, includePool: true, includeDirect: false);
        return new List<int>(ids);
    }

    public List<int> GetSelectedAffixIdsSnapshot()
    {
        List<int> list = new List<int>(this.externalAffixIds.Count + this.pickedAffixIds.Count);
        for (int i = 0; i < this.externalAffixIds.Count; i++)
        {
            int id = this.externalAffixIds[i];
            if (id > 0 && !list.Contains(id))
            {
                list.Add(id);
            }
        }
        for (int i = 0; i < this.pickedAffixIds.Count; i++)
        {
            int id = this.pickedAffixIds[i];
            if (id > 0 && !list.Contains(id))
            {
                list.Add(id);
            }
        }
        return list;
    }

    public HashSet<int> BuildSelectedAffixGroupIdSet()
    {
        // 原按 AffixRef.groupId 统计，已随三选一字段移除；保留空集供桥接层兼容。
        return new HashSet<int>();
    }

    public Dictionary<int, int> BuildSelectedOwnerTypeCount()
    {
        // 原按 AffixRef.ownerType 统计，已随三选一字段移除；保留空字典供桥接层兼容。
        return new Dictionary<int, int>();
    }

    public bool TryGetAffixRef(int affixId, out AffixRef affix)
    {
        affix = null;
        return this.affixRefs != null && this.affixRefs.TryGetValue(affixId, out affix) && affix != null;
    }

    public Dictionary<int, AffixRef> GetAffixRefMap()
    {
        return this.affixRefs;
    }

    public void OnPrepare()
    {
        this.data = FightMgr.Instance != null ? FightMgr.Instance.data : null;
        this.RefreshRefs();
        this.ClearAllModifiers(true);
        this.runtime.ResetForNewMatch();
        this.pickedAffixIds.Clear();
        this.gainSoliderCountByPhaseKey.Clear();
        this.settlementCached = false;
        this.settlementCache = new FightAffixSettlementResult();
        this.BuildRuntimeStates();
    }

    public void OnStartFight()
    {
        this.runtime.fightStarted = true;
        this.runtime.fightEnded = false;
    }

    public void OnStartArrange()
    {
        this.runtime.currPhase = EAffixPhaseType.Prepare;
        this.runtime.preparePhaseIndex++;
        this.ResetPhaseStates();

        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.PreparePhaseStart);
        this.eventHub.Raise(ctx);
    }

    public void OnStartAttack()
    {
        this.runtime.currPhase = EAffixPhaseType.Battle;
        this.runtime.battlePhaseIndex++;
        this.ResetPhaseStates();

        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.BattlePhaseStart);
        this.eventHub.Raise(ctx);
    }

    public void OnStopAttack()
    {
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.BattlePhaseEnd);
        this.eventHub.Raise(ctx);
        this.runtime.currPhase = EAffixPhaseType.None;
        for (int i = this.runtime.activeModifiers.Count - 1; i >= 0; i--)
        {
            AffixAppliedModifier modifier = this.runtime.activeModifiers[i];
            if (modifier.effectType == EAffixEffectType.LostHpAttPercent
                || modifier.effectType == EAffixEffectType.LostHpAttSpeedPercent)
                this.RemoveModifier(modifier, true);
        }
    }

    public void OnEndFight()
    {
        this.runtime.currPhase = EAffixPhaseType.None;
        this.runtime.fightEnded = true;
        // 战斗结束后立即回滚战斗内词缀修饰，避免跨界面污染。
        this.ClearAllModifiers(true);
    }

    public void OnUpdate(float deltaTime)
    {
        if (!this.runtime.fightStarted || this.runtime.fightEnded)
        {
            return;
        }
        this.runtime.matchTime += deltaTime;

        this.RemoveExpiredModifiers();
        this.TickPeriodicModifiers();

        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.Tick);
        this.eventHub.Raise(ctx);
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
        if (!this.runtime.fightStarted || this.runtime.fightEnded || attacker == null || target == null || hurtData == null)
        {
            return;
        }
        this.ApplyRuntimeDamageModifiers(attacker, target, ref hurtData);
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.BeforeAttack);
        ctx.source = attacker;
        ctx.attacker = attacker;
        ctx.target = target;
        ctx.hurtData = hurtData;
        this.eventHub.Raise(ctx);
        if (hurtData.hurtVal < 0)
        {
            hurtData.hurtVal = 0;
        }
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
        if (!this.runtime.fightStarted || this.runtime.fightEnded || attacker == null || target == null || hurtData == null)
        {
            return;
        }
        if (hurtData.pendingFirstHitAffix != null)
        {
            if (hurtData.hurtVal > 0f)
                hurtData.pendingFirstHitAffix.phaseMarks.Add(hurtData.pendingFirstHitKey);
            hurtData.pendingFirstHitAffix = null;
            hurtData.pendingFirstHitKey = null;
        }
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.AfterAttack);
        ctx.source = attacker;
        ctx.attacker = attacker;
        ctx.target = target;
        ctx.hurtData = hurtData;
        this.eventHub.Raise(ctx);
    }

    public void OnHpChanged(BaseLiving unit, float fromHpPct, float toHpPct, HurtData hurtData)
    {
        if (!this.runtime.fightStarted || unit == null)
        {
            return;
        }
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.HpThresholdCross);
        ctx.source = unit;
        ctx.target = unit;
        ctx.hurtData = hurtData;
        ctx.fromHpPct = fromHpPct;
        ctx.toHpPct = toHpPct;
        this.eventHub.Raise(ctx);
        if (this.runtime.currPhase == EAffixPhaseType.Battle && unit.LifeData.maxHP > 0f)
        {
            float lost = 1f - Mathf.Clamp01(unit.LifeData.currHP / unit.LifeData.maxHP);
            this.UpdateLostHpModifier(unit, EAffixEffectType.LostHpAttPercent, lost);
            this.UpdateLostHpModifier(unit, EAffixEffectType.LostHpAttSpeedPercent, lost);
        }
    }

    private void UpdateLostHpModifier(BaseLiving unit, EAffixEffectType effect, float lost)
    {
        AffixRef affix = this.GetScopedBattleAffix(unit, effect);
        if (affix == null)
            return;

        float value = lost * affix.effectPara1 / 1000f;
        var modifiers = this.GetModifiersForUnit(unit.id);
        var previous = modifiers?.Find(modifier => modifier.effectType == effect);
        if (previous != null)
        {
            if (Mathf.Approximately(previous.value1, value))
                return;
            this.RemoveModifier(previous, true);
        }

        if (value <= 0f || unit.LifeData.currHP <= 0f)
            return;
        var updated = new AffixAppliedModifier
        {
            affixId = affix.id,
            effectType = effect,
            target = unit,
            value1 = value,
            expireAt = -1f
        };
        this.ApplyModifierNow(updated);
        this.AddModifier(updated);
    }

    public void OnUnitDead(BaseLiving dead, BaseLiving killer)
    {
        if (!this.runtime.fightStarted || dead == null)
        {
            return;
        }

        FightAffixEventContext deadCtx = this.BuildContext(EAffixEventType.UnitDead);
        deadCtx.source = dead;
        deadCtx.dead = dead;
        deadCtx.killer = killer;
        this.eventHub.Raise(deadCtx);

        if (killer != null)
        {
            FightAffixEventContext killCtx = this.BuildContext(EAffixEventType.UnitKill);
            killCtx.source = killer;
            killCtx.dead = dead;
            killCtx.killer = killer;
            this.eventHub.Raise(killCtx);
        }
    }

    public void OnGainSolider(ERoleCamp camp, int soliderType, int count)
    {
        if (!this.runtime.fightStarted || count <= 0)
        {
            return;
        }

        int totalCount = this.AddGainSoliderCount(camp, 0, count);
        int typeCount = this.AddGainSoliderCount(camp, soliderType, count);
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.GainSolider);
        ctx.camp = camp;
        ctx.soliderType = soliderType;
        ctx.gainCount = typeCount;
        ctx.gainCountType = typeCount;
        ctx.gainCountTotal = totalCount;
        this.eventHub.Raise(ctx);
    }

    /// <summary>
    /// 死亡前拦截：用于“复活概率+次数限制”。
    /// </summary>
    public bool TryPreventDeath(BaseLiving dead, HurtData hurtData)
    {
        if (dead == null || dead.LifeData == null)
        {
            return false;
        }
        List<AffixAppliedModifier> list = this.GetModifiersForUnit(dead.id);
        if (list == null || list.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < list.Count; i++)
        {
            AffixAppliedModifier mod = list[i];
            if (mod == null || mod.effectType != EAffixEffectType.ReviveChance)
            {
                continue;
            }
            if (mod.remainingCount == 0)
            {
                continue;
            }
            int chance = mod.intValue1;
            if (chance <= 0)
            {
                continue;
            }
            if (NumberUtils.GetRange(0, 1000) >= chance)
            {
                continue;
            }

            if (mod.remainingCount > 0)
            {
                mod.remainingCount--;
            }

            float hpPercent = mod.value1 > 0 ? mod.value1 : 0.3f;
            hpPercent = Mathf.Clamp01(hpPercent);
            dead.LifeData.currHP = Mathf.Max(1f, dead.LifeData.maxHP * hpPercent);
            dead.Target = null;
            dead.SetState(EFightRoleState.Wait);
            return true;
        }
        return false;
    }

    public FightAffixSettlementResult BuildSettlementResult(bool isWin)
    {
        if (this.settlementCached)
        {
            return this.CloneSettlement(this.settlementCache);
        }

        this.settlementEvalResult = new FightAffixSettlementResult();
        this.settlementEvalResult.fullHpWin = this.IsFullHpWin();

        this.isEvaluatingSettlement = true;
        FightAffixEventContext ctx = this.BuildContext(EAffixEventType.Settlement);
        ctx.isWin = isWin;
        ctx.isFullHpWin = this.settlementEvalResult.fullHpWin;
        this.eventHub.Raise(ctx);
        this.isEvaluatingSettlement = false;

        if (this.settlementEvalResult.rewardMul < 0f) this.settlementEvalResult.rewardMul = 0f;
        if (this.settlementEvalResult.scoreMul < 0f) this.settlementEvalResult.scoreMul = 0f;

        this.settlementCache = this.CloneSettlement(this.settlementEvalResult);
        this.settlementCached = true;
        return this.CloneSettlement(this.settlementCache);
    }

    private FightAffixSettlementResult CloneSettlement(FightAffixSettlementResult src)
    {
        return new FightAffixSettlementResult()
        {
            rewardMul = src != null ? src.rewardMul : 1f,
            scoreMul = src != null ? src.scoreMul : 1f,
            fullHpWin = src != null && src.fullHpWin
        };
    }

    private bool IsFullHpWin()
    {
        if (this.data == null || this.data.homeA == null || this.data.homeA.LifeData == null)
        {
            return false;
        }
        float maxHp = this.data.homeA.LifeData.maxHP;
        if (maxHp <= 0f)
        {
            return false;
        }
        return this.data.homeA.LifeData.currHP >= maxHp - 0.001f;
    }

    private FightAffixEventContext BuildContext(EAffixEventType eventType)
    {
        return new FightAffixEventContext()
        {
            eventType = eventType,
            phaseType = this.runtime.currPhase,
            preparePhaseIndex = this.runtime.preparePhaseIndex,
            battlePhaseIndex = this.runtime.battlePhaseIndex
        };
    }

    private void OnAffixEvent(FightAffixEventContext ctx)
    {
        if (ctx == null || this.runtime.states.Count == 0)
        {
            return;
        }

        this.PushAffixOutcomeIsolation();
        try
        {
            for (int i = 0; i < this.runtime.states.Count; i++)
            {
                AffixRuntimeState state = this.runtime.states[i];
                if (state == null || state.Ref == null)
                {
                    continue;
                }
                if (!this.conditionEvaluator.Match(state, ctx, this.runtime, out string uniqueKey))
                {
                    continue;
                }
                bool firstHit = state.Ref.effectType == (int)EAffixEffectType.FirstHitDamagePercent
                    && !string.IsNullOrEmpty(uniqueKey);
                if (firstHit ? state.phaseMarks.Contains(uniqueKey) : !this.TryConsumeUniqueMark(state, uniqueKey))
                {
                    continue;
                }

                this.targetSelector.SelectTargets(state.Ref, ctx, this.targetBuffer, state.scopeSoliderType, state.camp);
                if (this.targetBuffer.Count == 0 && !this.CanExecuteWithoutTarget((EAffixEffectType)state.Ref.effectType))
                {
                    continue;
                }

                this.PushExecutingAffix(state);
                try
                {
                    this.affixConsequentialOutcomeCount = 0;
                    this.effectExecutor.Execute(state, ctx, this.targetBuffer, this.isEvaluatingSettlement ? this.settlementEvalResult : null);
                    if (this.affixConsequentialOutcomeCount == 0)
                    {
                        continue;
                    }

                    if (firstHit)
                    {
                        ctx.hurtData.pendingFirstHitAffix = state;
                        ctx.hurtData.pendingFirstHitKey = uniqueKey;
                    }
                    state.triggerCountMatch++;
                    state.triggerCountPhase++;
                }
                finally
                {
                    this.PopExecutingAffix();
                }
            }
        }
        finally
        {
            this.PopAffixOutcomeIsolation();
        }
    }

    private bool CanExecuteWithoutTarget(EAffixEffectType effectType)
    {
        return effectType == EAffixEffectType.SettlementRewardMul ||
               effectType == EAffixEffectType.SettlementScoreMul ||
               effectType == EAffixEffectType.ExtraAttack ||
               effectType == EAffixEffectType.DeathExplosion ||
               effectType == EAffixEffectType.DeathSummon ||
               effectType == EAffixEffectType.GrantSoliderGroup ||
               effectType == EAffixEffectType.GrantGroundBuffCard;
    }

    private bool TryConsumeUniqueMark(AffixRuntimeState state, string uniqueKey)
    {
        if (string.IsNullOrEmpty(uniqueKey))
        {
            return true;
        }
        if (uniqueKey.StartsWith("M:"))
        {
            if (state.matchMarks.Contains(uniqueKey))
            {
                return false;
            }
            state.matchMarks.Add(uniqueKey);
            return true;
        }
        if (state.phaseMarks.Contains(uniqueKey))
        {
            return false;
        }
        state.phaseMarks.Add(uniqueKey);
        return true;
    }

    private void ResetPhaseStates()
    {
        this.gainSoliderCountByPhaseKey.Clear();
        for (int i = 0; i < this.runtime.states.Count; i++)
        {
            AffixRuntimeState state = this.runtime.states[i];
            if (state == null)
            {
                continue;
            }
            state.triggerCountPhase = 0;
            state.phaseMarks.Clear();
            state.lastAttackSerialByAttacker.Clear();
        }
    }

    private int AddGainSoliderCount(ERoleCamp camp, int soliderType, int count)
    {
        int key = this.BuildGainSoliderCountKey(camp, soliderType);
        int current = 0;
        this.gainSoliderCountByPhaseKey.TryGetValue(key, out current);
        current += Mathf.Max(0, count);
        this.gainSoliderCountByPhaseKey[key] = current;
        return current;
    }

    private int BuildGainSoliderCountKey(ERoleCamp camp, int soliderType)
    {
        int campKey = ((int)camp) & 0xFF;
        int typeKey = soliderType & 0x00FFFFFF;
        return (campKey << 24) | typeKey;
    }

    /// <summary>
    /// 兵种已镶嵌宝石对应的词缀，按兵种类型限定目标（scopeSoliderType）。
    /// </summary>
    private void AppendGemSocketAffixStates()
    {
        if (this.affixRefs == null || GemMgr.Instance == null || SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
        {
            return;
        }

        foreach (MainSoliderItemData itemData in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (itemData == null || itemData.currRef == null)
            {
                continue;
            }

            int st = itemData.currRef.soliderType;
            List<int> gems = GemMgr.Instance.GetSocketedGems(st);
            if (gems == null || gems.Count == 0)
            {
                continue;
            }

            for (int i = 0; i < gems.Count; i++)
            {
                int gemItemId = gems[i];
                if (gemItemId <= 0)
                {
                    continue;
                }

                int affixId = GemMgr.Instance.GetGemAffixId(gemItemId);
                if (affixId <= 0 || !this.affixRefs.ContainsKey(affixId))
                {
                    continue;
                }

                AffixRuntimeState gemState = new AffixRuntimeState();
                gemState.Ref = this.affixRefs[affixId];
                gemState.scopeSoliderType = st;
                gemState.camp = ERoleCamp.A;
                this.runtime.states.Add(gemState);
            }
        }

        if (this.data == null
            || this.data.enemyData == null
            || this.data.enemyData.playerDataB == null
            || this.data.enemyData.playerDataB.typeAndLvDic == null)
        {
            return;
        }

        foreach (KeyValuePair<int, int> kv in this.data.enemyData.playerDataB.typeAndLvDic)
        {
            int st = kv.Key;
            int lv = kv.Value;
            if (st <= 0 || lv <= 0 || !this.data.enemyData.TryGetEnemySocketGemSlots(st, out int[] slots) || slots == null || slots.Length == 0)
            {
                continue;
            }

            SoliderRef enemyRef = null;
            try
            {
                enemyRef = SoliderMgr.Instance.GetSoliderRefByTypeLv(st, lv);
            }
            catch
            {
                enemyRef = null;
            }

            int unlocked = Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlotCountForRef(st, enemyRef), 0, slots.Length);
            for (int i = 0; i < unlocked; i++)
            {
                int gemItemId = slots[i];
                if (gemItemId <= 0)
                {
                    continue;
                }

                int affixId = GemMgr.Instance.GetGemAffixId(gemItemId);
                if (affixId <= 0 || !this.affixRefs.ContainsKey(affixId))
                {
                    continue;
                }

                AffixRuntimeState gemStateB = new AffixRuntimeState();
                gemStateB.Ref = this.affixRefs[affixId];
                gemStateB.scopeSoliderType = st;
                gemStateB.camp = ERoleCamp.B;
                this.runtime.states.Add(gemStateB);
            }
        }
    }

    private void BuildRuntimeStates()
    {
        this.runtime.states.Clear();
        HashSet<int> affixIds = new HashSet<int>();

        for (int i = 0; i < this.externalAffixIds.Count; i++)
        {
            affixIds.Add(this.externalAffixIds[i]);
        }
        for (int i = 0; i < this.pickedAffixIds.Count; i++)
        {
            affixIds.Add(this.pickedAffixIds[i]);
        }

        HashSet<(int affixId, int soliderType)> unlockByUnitType = new HashSet<(int, int)>();
        this.AppendUnlockAffixPairsInternal(ERoleCamp.A, unlockByUnitType, includePool: false, includeDirect: true);

        foreach (int affixId in affixIds)
        {
            if (!this.affixRefs.ContainsKey(affixId))
            {
                continue;
            }
            AffixRuntimeState state = new AffixRuntimeState();
            state.Ref = this.affixRefs[affixId];
            state.scopeSoliderType = 0;
            state.camp = ERoleCamp.A;
            this.runtime.states.Add(state);
        }

        foreach ((int unlockAffixId, int unlockSoliderType) in unlockByUnitType)
        {
            if (affixIds.Contains(unlockAffixId) || !this.affixRefs.ContainsKey(unlockAffixId))
            {
                continue;
            }
            AffixRuntimeState unlockState = new AffixRuntimeState();
            unlockState.Ref = this.affixRefs[unlockAffixId];
            unlockState.scopeSoliderType = unlockSoliderType;
            unlockState.camp = ERoleCamp.A;
            this.runtime.states.Add(unlockState);
        }

        // 敌方阵营（Camp B）单位解锁词缀
        HashSet<(int affixId, int soliderType)> unlockByUnitTypeB = new HashSet<(int, int)>();
        this.AppendUnlockAffixPairsInternal(ERoleCamp.B, unlockByUnitTypeB, includePool: false, includeDirect: true);
        foreach ((int unlockAffixId, int unlockSoliderType) in unlockByUnitTypeB)
        {
            if (!this.affixRefs.ContainsKey(unlockAffixId))
            {
                continue;
            }
            AffixRuntimeState unlockStateB = new AffixRuntimeState();
            unlockStateB.Ref = this.affixRefs[unlockAffixId];
            unlockStateB.scopeSoliderType = unlockSoliderType;
            unlockStateB.camp = ERoleCamp.B;
            this.runtime.states.Add(unlockStateB);
        }

        this.AppendGemSocketAffixStates();

        this.runtime.states.Sort(
            (a, b) =>
            {
                int pa = a != null && a.Ref != null ? a.Ref.priority : 0;
                int pb = b != null && b.Ref != null ? b.Ref.priority : 0;
                return pb.CompareTo(pa);
            }
        );
    }

    private void AppendUnlockAffixesByCamp(ERoleCamp camp, HashSet<int> affixIds, bool includePool, bool includeDirect)
    {
        this.AppendUnlockAffixInternal(camp, affixIds, null, includePool, includeDirect);
    }

    private void AppendUnlockAffixPairsInternal(ERoleCamp camp, HashSet<(int affixId, int soliderType)> unlockPairs, bool includePool, bool includeDirect)
    {
        this.AppendUnlockAffixInternal(camp, null, unlockPairs, includePool, includeDirect);
    }

    private void AppendUnlockAffixInternal(ERoleCamp camp, HashSet<int> affixIds, HashSet<(int affixId, int soliderType)> unlockPairs, bool includePool, bool includeDirect)
    {
        if (this.unitAffixUnlockByType == null || this.unitAffixUnlockByType.Count == 0)
        {
            return;
        }
        if (affixIds == null && unlockPairs == null)
        {
            return;
        }

        if (camp == ERoleCamp.A && SoliderMgr.Instance != null && SoliderMgr.Instance.data != null && SoliderMgr.Instance.data.itemDatas != null)
        {
            foreach (MainSoliderItemData itemData in SoliderMgr.Instance.data.itemDatas.Values)
            {
                if (itemData == null || itemData.currRef == null)
                {
                    continue;
                }
                this.AppendUnlockByUnitRef(itemData.currRef, affixIds, unlockPairs, includePool, includeDirect);
            }
            return;
        }

        FightPlayerData playerData = null;
        if (this.data != null && this.data.enemyData != null)
        {
            playerData = camp == ERoleCamp.A ? this.data.enemyData.playerDataA : this.data.enemyData.playerDataB;
        }
        if (playerData == null || playerData.typeAndLvDic == null)
        {
            return;
        }
        foreach (KeyValuePair<int, int> kv in playerData.typeAndLvDic)
        {
            int type = kv.Key;
            int lv = kv.Value;
            if (!this.unitAffixUnlockByType.TryGetValue(type, out List<UnitAffixUnlockEntry> list) || list == null)
            {
                continue;
            }
            int quality = 1;
            try
            {
                SoliderRef byLv = SoliderMgr.Instance.GetSoliderRefByTypeLv(type, lv);
                if (byLv != null)
                {
                    quality = Mathf.Max(1, byLv.quality);
                }
            }
            catch
            {
                quality = 1;
            }

            for (int i = 0; i < list.Count; i++)
            {
                UnitAffixUnlockEntry entry = list[i];
                if (!AffixMgr.IsUnitAffixUnlockActiveForMode(includePool, includeDirect))
                {
                    continue;
                }
                if (!AffixMgr.IsUnitAffixUnlockSatisfied(entry, lv, quality))
                {
                    continue;
                }
                if (affixIds != null)
                {
                    affixIds.Add(entry.AffixId);
                }
                if (unlockPairs != null)
                {
                    unlockPairs.Add((entry.AffixId, type));
                }
            }
        }
    }

    private void AppendUnlockByUnitRef(SoliderRef unitRef, HashSet<int> affixIds, HashSet<(int affixId, int soliderType)> unlockPairs, bool includePool, bool includeDirect)
    {
        if (unitRef == null || (affixIds == null && unlockPairs == null))
        {
            return;
        }
        if (!this.unitAffixUnlockByType.TryGetValue(unitRef.soliderType, out List<UnitAffixUnlockEntry> list) || list == null)
        {
            return;
        }
        for (int i = 0; i < list.Count; i++)
        {
            UnitAffixUnlockEntry entry = list[i];
            if (!AffixMgr.IsUnitAffixUnlockActiveForMode(includePool, includeDirect))
            {
                continue;
            }
            if (!AffixMgr.IsUnitAffixUnlockSatisfied(entry, unitRef.level, unitRef.quality))
            {
                continue;
            }
            if (affixIds != null)
            {
                affixIds.Add(entry.AffixId);
            }
            if (unlockPairs != null)
            {
                unlockPairs.Add((entry.AffixId, unitRef.soliderType));
            }
        }
    }

    private static bool IsUnitAffixUnlockSatisfied(UnitAffixUnlockEntry entry, int lv, int quality)
    {
        if (entry.AffixId <= 0)
        {
            return false;
        }
        if (lv < entry.MinLevel)
        {
            return false;
        }
        if (quality < entry.MinQuality)
        {
            return false;
        }
        return true;
    }

    /// <summary>与旧表 unlockToPool=0 一致：池构建与战斗直接生效均参与。</summary>
    private static bool IsUnitAffixUnlockActiveForMode(bool includePool, bool includeDirect)
    {
        return includePool || includeDirect;
    }

    private void TryTriggerCurrentPhaseForNewAffixes(HashSet<int> newlyAdded)
    {
        if (newlyAdded == null || newlyAdded.Count == 0 || !this.runtime.fightStarted || this.runtime.fightEnded)
        {
            return;
        }

        EAffixEventType eventType = EAffixEventType.None;
        if (this.runtime.currPhase == EAffixPhaseType.Prepare)
        {
            eventType = EAffixEventType.PreparePhaseStart;
        }
        else if (this.runtime.currPhase == EAffixPhaseType.Battle)
        {
            eventType = EAffixEventType.BattlePhaseStart;
        }
        if (eventType == EAffixEventType.None)
        {
            return;
        }

        FightAffixEventContext ctx = this.BuildContext(eventType);
        this.PushAffixOutcomeIsolation();
        try
        {
            for (int i = 0; i < this.runtime.states.Count; i++)
            {
                AffixRuntimeState state = this.runtime.states[i];
                if (state == null || state.Ref == null)
                {
                    continue;
                }
                if (!newlyAdded.Contains(state.Ref.id))
                {
                    continue;
                }
                if (!this.conditionEvaluator.Match(state, ctx, this.runtime, out string uniqueKey))
                {
                    continue;
                }
                if (!this.TryConsumeUniqueMark(state, uniqueKey))
                {
                    continue;
                }
                this.targetSelector.SelectTargets(state.Ref, ctx, this.targetBuffer, state.scopeSoliderType, state.camp);
                if (this.targetBuffer.Count == 0 && !this.CanExecuteWithoutTarget((EAffixEffectType)state.Ref.effectType))
                {
                    continue;
                }
                this.PushExecutingAffix(state);
                try
                {
                    this.affixConsequentialOutcomeCount = 0;
                    this.effectExecutor.Execute(state, ctx, this.targetBuffer, null);
                    if (this.affixConsequentialOutcomeCount == 0)
                    {
                        continue;
                    }

                    state.triggerCountMatch++;
                    state.triggerCountPhase++;
                }
                finally
                {
                    this.PopExecutingAffix();
                }
            }
        }
        finally
        {
            this.PopAffixOutcomeIsolation();
        }
    }

    private void RefreshRefs()
    {
        this.affixRefs = RefMgr.Instance.GetAffixRefs();
        this.RebuildUnitAffixUnlockIndex();
    }

    private void RebuildUnitAffixUnlockIndex()
    {
        this.unitAffixUnlockByType.Clear();
        Dictionary<int, SoliderRef> units = RefMgr.Instance.GetSoliderRefs();
        if (units == null)
        {
            return;
        }

        foreach (SoliderRef sr in units.Values)
        {
            if (sr == null || sr.soliderType <= 0 || sr.unlockAffixId <= 0)
            {
                continue;
            }

            if (!this.unitAffixUnlockByType.TryGetValue(sr.soliderType, out List<UnitAffixUnlockEntry> list) || list == null)
            {
                list = new List<UnitAffixUnlockEntry>(8);
                this.unitAffixUnlockByType[sr.soliderType] = list;
            }

            list.Add(new UnitAffixUnlockEntry(sr.level, sr.quality, sr.unlockAffixId));
        }

        foreach (List<UnitAffixUnlockEntry> list in this.unitAffixUnlockByType.Values)
        {
            if (list == null || list.Count <= 1)
            {
                continue;
            }

            list.Sort(
                (a, b) =>
                {
                    int c = a.MinLevel.CompareTo(b.MinLevel);
                    return c != 0 ? c : a.AffixId.CompareTo(b.AffixId);
                });
        }
    }

    private List<AffixAppliedModifier> GetModifiersForUnit(int unitId)
    {
        if (unitId <= 0)
        {
            return null;
        }
        if (!this.runtime.modifiersByUnitId.TryGetValue(unitId, out List<AffixAppliedModifier> list))
        {
            return null;
        }
        return list;
    }

    private void AddModifier(AffixAppliedModifier mod)
    {
        if (mod == null || mod.target == null)
        {
            return;
        }
        this.runtime.activeModifiers.Add(mod);
        if (!this.runtime.modifiersByUnitId.TryGetValue(mod.target.id, out List<AffixAppliedModifier> list) || list == null)
        {
            list = new List<AffixAppliedModifier>(8);
            this.runtime.modifiersByUnitId[mod.target.id] = list;
        }
        list.Add(mod);
    }

    private void RemoveModifier(AffixAppliedModifier mod, bool revert)
    {
        if (mod == null)
        {
            return;
        }
        if (revert)
        {
            this.RevertModifier(mod);
        }
        this.runtime.activeModifiers.Remove(mod);
        if (mod.target != null && this.runtime.modifiersByUnitId.TryGetValue(mod.target.id, out List<AffixAppliedModifier> list) && list != null)
        {
            list.Remove(mod);
            if (list.Count == 0)
            {
                this.runtime.modifiersByUnitId.Remove(mod.target.id);
            }
        }
    }

    private void ClearAllModifiers(bool revert)
    {
        for (int i = this.runtime.activeModifiers.Count - 1; i >= 0; i--)
        {
            this.RemoveModifier(this.runtime.activeModifiers[i], revert);
        }
        this.runtime.activeModifiers.Clear();
        this.runtime.modifiersByUnitId.Clear();
    }

    private void RemoveExpiredModifiers()
    {
        float now = this.runtime.matchTime;
        for (int i = this.runtime.activeModifiers.Count - 1; i >= 0; i--)
        {
            AffixAppliedModifier mod = this.runtime.activeModifiers[i];
            if (mod == null)
            {
                this.runtime.activeModifiers.RemoveAt(i);
                continue;
            }
            if (mod.target == null || mod.target.State == EFightRoleState.Die)
            {
                this.RemoveModifier(mod, true);
                continue;
            }
            if (mod.IsExpired(now))
            {
                this.RemoveModifier(mod, true);
            }
        }
    }

    private void TickPeriodicModifiers()
    {
        float now = this.runtime.matchTime;
        for (int i = 0; i < this.runtime.activeModifiers.Count; i++)
        {
            AffixAppliedModifier mod = this.runtime.activeModifiers[i];
            if (mod == null || mod.target == null || mod.target.State == EFightRoleState.Die)
            {
                continue;
            }
            if (mod.effectType == EAffixEffectType.HealPercentPerSec && mod.tickInterval > 0f && now >= mod.nextTickAt)
            {
                mod.nextTickAt = now + mod.tickInterval;
                float heal = -mod.target.LifeData.maxHP * mod.value1;
                if (heal != 0f)
                {
                    HurtData healData = HurtData.Create(heal, mod.target, EFloatType.JiaXue);
                    healData.isSecondary = true;
                    mod.target.ChangeHp(healData);
                }
            }
        }
    }

    public void ApplyStatModifier(AffixRef affix, List<BaseLiving> targets, EAffixEffectType effectType, float value, float durationSec)
    {
        if (targets == null || targets.Count == 0)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.livingData == null || target.State == EFightRoleState.Die)
            {
                continue;
            }

            if (this.TryHandleStackMode(affix, target, effectType, value, durationSec, out bool stackMug))
            {
                if (stackMug)
                {
                    this.NoteAffixConsequentialOutcome(1);
                }
                continue;
            }

            AffixAppliedModifier mod = new AffixAppliedModifier();
            mod.affixId = affix.id;
            mod.effectType = effectType;
            mod.target = target;
            mod.value1 = value;
            mod.expireAt = durationSec > 0 ? this.runtime.matchTime + durationSec : -1f;
            this.ApplyModifierNow(mod);
            this.AddModifier(mod);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    public void ApplyRegenModifier(AffixRef affix, List<BaseLiving> targets, float hpPercentPerSec, float durationSec)
    {
        if (targets == null || targets.Count == 0 || hpPercentPerSec == 0)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die || target.LifeData == null)
            {
                continue;
            }

            if (this.TryHandleStackMode(affix, target, EAffixEffectType.HealPercentPerSec, hpPercentPerSec, durationSec, out bool regenMug))
            {
                if (regenMug)
                {
                    this.NoteAffixConsequentialOutcome(1);
                }
                continue;
            }

            AffixAppliedModifier mod = new AffixAppliedModifier();
            mod.affixId = affix.id;
            mod.effectType = EAffixEffectType.HealPercentPerSec;
            mod.target = target;
            mod.value1 = hpPercentPerSec;
            mod.tickInterval = 1f;
            mod.nextTickAt = this.runtime.matchTime + 1f;
            mod.expireAt = durationSec > 0 ? this.runtime.matchTime + durationSec : -1f;
            this.AddModifier(mod);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    public void ApplyDamageModifier(AffixRef affix, List<BaseLiving> targets, EAffixEffectType effectType, float value, float durationSec, int typePara1, int typePara2, int typePara3)
    {
        if (targets == null || targets.Count == 0)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die)
            {
                continue;
            }

            if (this.TryHandleStackMode(affix, target, effectType, value, durationSec, out bool dmgModMug))
            {
                if (dmgModMug)
                {
                    this.NoteAffixConsequentialOutcome(1);
                }
                continue;
            }

            AffixAppliedModifier mod = new AffixAppliedModifier();
            mod.affixId = affix.id;
            mod.effectType = effectType;
            mod.target = target;
            mod.value1 = value;
            mod.value2 = affix.effectPara2 / 1000f;
            mod.intValue1 = typePara1;
            mod.intValue2 = typePara2;
            mod.intValue3 = typePara3;
            mod.expireAt = durationSec > 0 ? this.runtime.matchTime + durationSec : -1f;
            this.AddModifier(mod);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    /// <summary>AddDamageToTypePercent：三兵种 OR；全为 0 表示不过滤。</summary>
    private static bool MatchDamageTypeRelationOr(int relationType, int t1, int t2, int t3)
    {
        if (t1 <= 0 && t2 <= 0 && t3 <= 0)
        {
            return true;
        }
        return (t1 > 0 && relationType == t1) || (t2 > 0 && relationType == t2) || (t3 > 0 && relationType == t3);
    }

    public void ApplyReviveModifier(AffixRef affix, List<BaseLiving> targets, int chancePermille, int maxTimes, float durationSec)
    {
        if (targets == null || targets.Count == 0 || chancePermille <= 0)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die)
            {
                continue;
            }

            if (this.TryHandleStackMode(affix, target, EAffixEffectType.ReviveChance, chancePermille, durationSec, out bool revMug))
            {
                if (revMug)
                {
                    this.NoteAffixConsequentialOutcome(1);
                }
                continue;
            }

            AffixAppliedModifier mod = new AffixAppliedModifier();
            mod.affixId = affix.id;
            mod.effectType = EAffixEffectType.ReviveChance;
            mod.target = target;
            mod.intValue1 = chancePermille;
            mod.value1 = affix.effectPara3 > 0 ? affix.effectPara3 / 1000f : 0.3f;
            mod.remainingCount = maxTimes > 0 ? maxTimes : -1;
            mod.expireAt = durationSec > 0 ? this.runtime.matchTime + durationSec : -1f;
            this.AddModifier(mod);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    /// <summary>
    /// 栈叠逻辑：返回 true 表示已由栈处理、调用方勿再 Add 新修饰器。
    /// <paramref name="meaningfulUpdate"/> 为 true 表示发生了时长刷新或更强数值替换等可观测变化（满层挡刀为 false）。
    /// </summary>
    private bool TryHandleStackMode(AffixRef affix, BaseLiving target, EAffixEffectType effectType, float newValue, float durationSec, out bool meaningfulUpdate)
    {
        meaningfulUpdate = false;
        if (affix == null || target == null)
        {
            return false;
        }
        List<AffixAppliedModifier> list = this.GetModifiersForUnit(target.id);
        if (list == null || list.Count == 0)
        {
            return false;
        }

        int stackCount = 0;
        AffixAppliedModifier exist = null;
        for (int i = 0; i < list.Count; i++)
        {
            AffixAppliedModifier mod = list[i];
            if (mod == null) continue;
            if (mod.affixId == affix.id && mod.effectType == effectType)
            {
                stackCount++;
                if (exist == null) exist = mod;
            }
        }

        // maxStack 硬上限：无论 stackMode 为何值，层数达到上限即阻止新增
        if (affix.maxStack > 0 && stackCount >= affix.maxStack)
        {
            return true;
        }

        if (exist == null)
        {
            return false;
        }

        int stackMode = affix.stackMode;
        if (stackMode == 2)
        {
            if (durationSec > 0f)
            {
                exist.expireAt = this.runtime.matchTime + durationSec;
                meaningfulUpdate = true;
            }
            return true;
        }
        if (stackMode == 3)
        {
            if (Mathf.Abs(newValue) <= Mathf.Abs(exist.value1))
            {
                if (durationSec > 0f)
                {
                    exist.expireAt = this.runtime.matchTime + durationSec;
                    meaningfulUpdate = true;
                }
                return true;
            }
            this.RemoveModifier(exist, true);
            return false;
        }
        return false;
    }

    /// <summary>
    /// 根据词缀 ID 查找名称，用于战斗日志的 changedBy 描述。
    /// </summary>
    private string GetAffixName(int affixId)
    {
        if (this.affixRefs != null && this.affixRefs.TryGetValue(affixId, out var r) && !string.IsNullOrEmpty(r.name))
            return $"词缀:{r.name}";
        return $"词缀[{affixId}]";
    }

    private void ApplyModifierNow(AffixAppliedModifier mod)
    {
        if (mod == null || mod.target == null || mod.target.livingData == null)
        {
            return;
        }
        BaseLiving target = mod.target;
        switch (mod.effectType)
        {
            case EAffixEffectType.AddAttPercent:
            case EAffixEffectType.LostHpAttPercent:
                {
                    int baseAttForCalc = target.livingData.baseAtt > 0 ? target.livingData.baseAtt : target.livingData.att;
                    mod.appliedIntDelta = Mathf.RoundToInt(baseAttForCalc * mod.value1);
                    float oldVal = target.livingData.att;
                    target.livingData.att += mod.appliedIntDelta;
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "att", oldVal, target.livingData.att, this.BuildModifierAttributeChangeByline(mod.affixId));
                }
                break;
            case EAffixEffectType.AddHpPercent:
                {
                    float baseHp = target.livingData.hp;
                    mod.appliedHpDelta = baseHp * mod.value1;
                    float oldMaxHp = target.LifeData.maxHP;
                    target.LifeData.maxHP = Mathf.Max(1f, oldMaxHp + mod.appliedHpDelta);
                    target.LifeData.currHP = Mathf.Clamp(target.LifeData.currHP + mod.appliedHpDelta, 0f, target.LifeData.maxHP);
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "maxHP", oldMaxHp, target.LifeData.maxHP, this.BuildModifierAttributeChangeByline(mod.affixId));
                }
                break;
            case EAffixEffectType.AddDefFlat:
                mod.appliedIntDelta = Mathf.RoundToInt(mod.value1);
                {
                    float oldVal = target.livingData.def;
                    target.livingData.def += mod.appliedIntDelta;
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "def", oldVal, target.livingData.def, this.BuildModifierAttributeChangeByline(mod.affixId));
                }
                break;
            case EAffixEffectType.AddAvoidPercent:
                mod.appliedFloatDelta = mod.value1;
                {
                    float oldVal = target.livingData.avoid;
                    target.livingData.avoid = Mathf.Clamp(target.livingData.avoid + mod.appliedFloatDelta, 0f, 0.95f);
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "avoid", oldVal, target.livingData.avoid, this.BuildModifierAttributeChangeByline(mod.affixId));
                }
                break;
            case EAffixEffectType.AddAttSpeedPercent:
            case EAffixEffectType.LostHpAttSpeedPercent:
                mod.appliedFloatDelta = mod.value1;
                target.livingData.OnChangeAttSpeedPer(mod.appliedFloatDelta);
                target.OnChangeAttSpeed();
                break;
            case EAffixEffectType.AddMoveSpeedPercent:
                mod.appliedFloatDelta = mod.value1;
                target.livingData.OnChangeMoveSpeedPer(mod.appliedFloatDelta);
                break;
            case EAffixEffectType.AddCritical:
                mod.appliedIntDelta = Mathf.RoundToInt(mod.value1);
                target.livingData.OnChangeCritical(mod.appliedIntDelta);
                break;
            case EAffixEffectType.AddCriticalMultiple:
                mod.appliedIntDelta = Mathf.RoundToInt(mod.value1);
                target.livingData.OnChangeCriticalMultiple(mod.appliedIntDelta);
                break;
            case EAffixEffectType.AddAcquirePercent:
                mod.appliedFloatDelta = mod.value1;
                target.livingData.OnChangeAcquirePer(mod.appliedFloatDelta);
                break;
            default:
                break;
        }
    }

    private void RevertModifier(AffixAppliedModifier mod)
    {
        if (mod == null || mod.target == null || mod.target.livingData == null)
        {
            return;
        }
        BaseLiving target = mod.target;
        switch (mod.effectType)
        {
            case EAffixEffectType.AddAttPercent:
            case EAffixEffectType.LostHpAttPercent:
                {
                    float oldVal = target.livingData.att;
                    target.livingData.att -= mod.appliedIntDelta;
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "att", oldVal, target.livingData.att, this.BuildModifierAttributeChangeByline(mod.affixId) + "(撤销)");
                }
                break;
            case EAffixEffectType.AddHpPercent:
                {
                    float ratio = target.LifeData.maxHP > 0f ? (target.LifeData.currHP / target.LifeData.maxHP) : 1f;
                    float oldMaxHp = target.LifeData.maxHP;
                    target.LifeData.maxHP = Mathf.Max(1f, target.LifeData.maxHP - mod.appliedHpDelta);
                    target.LifeData.currHP = Mathf.Clamp(target.LifeData.maxHP * ratio, 0f, target.LifeData.maxHP);
                    target.livingData.hp = Mathf.RoundToInt(target.LifeData.maxHP);
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "maxHP", oldMaxHp, target.LifeData.maxHP, this.BuildModifierAttributeChangeByline(mod.affixId) + "(撤销)");
                }
                break;
            case EAffixEffectType.AddDefFlat:
                {
                    float oldVal = target.livingData.def;
                    target.livingData.def -= mod.appliedIntDelta;
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "def", oldVal, target.livingData.def, this.BuildModifierAttributeChangeByline(mod.affixId) + "(撤销)");
                }
                break;
            case EAffixEffectType.AddAvoidPercent:
                {
                    float oldVal = target.livingData.avoid;
                    target.livingData.avoid = Mathf.Clamp(target.livingData.avoid - mod.appliedFloatDelta, 0f, 0.95f);
                    BattleLogger.LogAttributeChange(target.livingData.DisplayName, "avoid", oldVal, target.livingData.avoid, this.BuildModifierAttributeChangeByline(mod.affixId) + "(撤销)");
                }
                break;
            case EAffixEffectType.AddAttSpeedPercent:
            case EAffixEffectType.LostHpAttSpeedPercent:
                target.livingData.OnChangeAttSpeedPer(-mod.appliedFloatDelta);
                target.OnChangeAttSpeed();
                break;
            case EAffixEffectType.AddMoveSpeedPercent:
                target.livingData.OnChangeMoveSpeedPer(-mod.appliedFloatDelta);
                break;
            case EAffixEffectType.AddCritical:
                target.livingData.OnChangeCritical(-mod.appliedIntDelta);
                break;
            case EAffixEffectType.AddCriticalMultiple:
                target.livingData.OnChangeCriticalMultiple(-mod.appliedIntDelta);
                break;
            case EAffixEffectType.AddAcquirePercent:
                target.livingData.OnChangeAcquirePer(-mod.appliedFloatDelta);
                break;
            default:
                break;
        }
    }

    private void ApplyRuntimeDamageModifiers(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
        float addMul = 0f;
        float reduceMul = 0f;
        // Diagnostics must not allocate in the normal, logging-disabled damage path.
        bool captureTrace = BattleLogger.IsEnabled;
        StringBuilder addTrace = captureTrace ? new StringBuilder(128) : null;
        StringBuilder redTrace = captureTrace ? new StringBuilder(128) : null;

        List<AffixAppliedModifier> atkMods = this.GetModifiersForUnit(attacker.id);
        if (atkMods != null)
        {
            for (int i = 0; i < atkMods.Count; i++)
            {
                AffixAppliedModifier mod = atkMods[i];
                if (mod == null) continue;
                switch (mod.effectType)
                {
                    case EAffixEffectType.AddDamagePercent:
                        addMul += mod.value1;
                        if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 造成伤害%+").Append(mod.value1.ToString("F3")).Append('\n');
                        break;
                    case EAffixEffectType.AddDamageRandomPercent:
                        float minVal = mod.value1;
                        float maxVal = mod.value2;
                        if (maxVal < minVal)
                        {
                            float t = maxVal;
                            maxVal = minVal;
                            minVal = t;
                        }
                        float rolled = Random.Range(minVal, maxVal);
                        addMul += rolled;
                        if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 随机造成伤害% 本次+").Append(rolled.ToString("F3")).Append(" (区间").Append(minVal.ToString("F3")).Append("~").Append(maxVal.ToString("F3")).Append(")\n");
                        break;
                    case EAffixEffectType.AddDamageToTypePercent:
                        if (target != null && target.livingData != null && MatchDamageTypeRelationOr(target.livingData.relationType, mod.intValue1, mod.intValue2, mod.intValue3))
                        {
                            addMul += mod.value1;
                            if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 对兵种增伤%+").Append(mod.value1.ToString("F3")).Append('\n');
                        }
                        break;
                    case EAffixEffectType.AddDamageToHeroPercent:
                        if (target != null && target.livingData != null && target.livingData.isHero)
                        {
                            addMul += mod.value1;
                            if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 对英雄增伤%+").Append(mod.value1.ToString("F3")).Append('\n');
                        }
                        break;
                    case EAffixEffectType.AddDamageToNonHeroPercent:
                        if (target != null && target.livingData != null && !target.livingData.isHero)
                        {
                            addMul += mod.value1;
                            if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 对非英雄增伤%+").Append(mod.value1.ToString("F3")).Append('\n');
                        }
                        break;
                    case EAffixEffectType.AddDamageToRemotePercent:
                        if (target != null && target.livingData != null && target.livingData.attType == EAttackType.Remote)
                        {
                            addMul += mod.value1;
                            if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 对远程增伤%+").Append(mod.value1.ToString("F3")).Append('\n');
                        }
                        break;
                    case EAffixEffectType.AddDamageToMeleePercent:
                        if (target != null && target.livingData != null && target.livingData.attType == EAttackType.Combat)
                        {
                            addMul += mod.value1;
                            if (captureTrace) addTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 对近战增伤%+").Append(mod.value1.ToString("F3")).Append('\n');
                        }
                        break;
                }
            }
        }

        List<AffixAppliedModifier> defMods = this.GetModifiersForUnit(target.id);
        if (defMods != null)
        {
            for (int i = 0; i < defMods.Count; i++)
            {
                AffixAppliedModifier mod = defMods[i];
                if (mod == null) continue;
                if (mod.effectType == EAffixEffectType.ReduceRemoteDamageTakenPercent)
                {
                    if (attacker != null && attacker.livingData != null && attacker.livingData.attType == EAttackType.Remote)
                    {
                        reduceMul += mod.value1;
                        if (captureTrace) redTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 远程承伤减免%+").Append(mod.value1.ToString("F3")).Append('\n');
                    }
                }
                else if (mod.effectType == EAffixEffectType.ReduceMeleeDamageTakenPercent)
                {
                    if (attacker != null && attacker.livingData != null && attacker.livingData.attType == EAttackType.Combat)
                    {
                        reduceMul += mod.value1;
                        if (captureTrace) redTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 近战承伤减免%+").Append(mod.value1.ToString("F3")).Append('\n');
                    }
                }
                else if (mod.effectType == EAffixEffectType.ReduceHeroDamageTakenPercent)
                {
                    if (attacker != null && attacker.livingData != null && attacker.livingData.isHero)
                    {
                        reduceMul += mod.value1;
                        if (captureTrace) redTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 英雄攻击减免%+").Append(mod.value1.ToString("F3")).Append('\n');
                    }
                }
                else if (mod.effectType == EAffixEffectType.ReduceNonHeroDamageTakenPercent)
                {
                    if (attacker != null && attacker.livingData != null && !attacker.livingData.isHero)
                    {
                        reduceMul += mod.value1;
                        if (captureTrace) redTrace.Append("  · ").Append(this.GetAffixName(mod.affixId)).Append("(id=").Append(mod.affixId).Append(") 非英雄攻击减免%+").Append(mod.value1.ToString("F3")).Append('\n');
                    }
                }
            }
        }

        if (addMul != 0f)
        {
            hurtData.hurtVal *= 1f + addMul;
        }
        if (reduceMul != 0f)
        {
            hurtData.hurtVal *= Mathf.Max(0f, 1f - reduceMul);
        }
        // 将词缀伤害倍率记录到公式参数，供战斗日志展示
        if ((addMul != 0f || reduceMul != 0f) && hurtData.formulaParams != null)
        {
            hurtData.formulaParams.addMul = addMul;
            hurtData.formulaParams.reduceMul = reduceMul;
        }

        if (captureTrace && (addTrace.Length > 0 || redTrace.Length > 0))
        {
            StringBuilder full = new StringBuilder(256);
            if (addTrace.Length > 0)
            {
                full.Append("攻击方·持久词缀增伤参与项:\n").Append(addTrace);
            }

            if (redTrace.Length > 0)
            {
                if (full.Length > 0)
                {
                    full.Append('\n');
                }

                full.Append("防守方·持久词缀减伤参与项:\n").Append(redTrace);
            }

            string traceText = full.ToString().TrimEnd();
            if (hurtData.formulaParams != null)
            {
                hurtData.formulaParams.persistentAffixMulTrace = traceText;
            }
            else if (!string.IsNullOrEmpty(traceText))
            {
                hurtData.battleLogCause = string.IsNullOrEmpty(hurtData.battleLogCause)
                    ? traceText
                    : hurtData.battleLogCause + "\n" + traceText;
            }
        }
    }

    public void DealTargetMaxHpPercent(FightAffixEventContext ctx, List<BaseLiving> targets, float percent)
    {
        if (ctx == null || ctx.attacker == null || targets == null || percent <= 0f)
        {
            return;
        }
        if (!this.ExecutingOffensiveAffixMatchesAttacker(ctx.attacker))
        {
            return;
        }
        int dealt = 0;
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die || target.LifeData == null)
            {
                continue;
            }
            float dmg = target.LifeData.maxHP * percent;
            if (dmg <= 0f)
            {
                continue;
            }
            HurtData hd = HurtData.Create(dmg, ctx.attacker, EFloatType.Default);
            hd.isSecondary = true;
            hd.battleLogCause = this.BuildAffixProcTraceFromStack(ctx, $"按目标最大生命 × {(percent * 100f):F2}% 的附伤");
            ctx.attacker.DealDamageTo(target, hd);
            dealt++;
        }

        if (dealt > 0)
        {
            this.NoteAffixConsequentialOutcome(dealt);
        }
    }

    public void ExecuteTargetLowHp(FightAffixEventContext ctx, List<BaseLiving> targets, float hpThreshold)
    {
        if (targets == null || hpThreshold <= 0f)
        {
            return;
        }
        BaseLiving source = ctx != null ? ctx.attacker : null;
        if (source != null && !this.ExecutingOffensiveAffixMatchesAttacker(source))
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die || target.LifeData == null)
            {
                continue;
            }
            float ratio = target.LifeData.maxHP > 0 ? target.LifeData.currHP / target.LifeData.maxHP : 0f;
            if (ratio > hpThreshold)
            {
                continue;
            }
            float dmg = target.LifeData.currHP + 99999f;
            HurtData killData = HurtData.Create(dmg, source != null ? source : target, EFloatType.Default);
            killData.isSecondary = true;
            killData.battleLogCause = this.BuildAffixProcTraceFromStack(ctx, $"斩杀（当前生命比例≤阈值 {(hpThreshold * 100f):F2}%）");
            this.NoteAffixConsequentialOutcome(1);
            if (source != null)
            {
                source.DealDamageTo(target, killData);
            }
            else
            {
                target.ChangeHp(killData);
            }
        }
    }

    public void AddBuffById(List<BaseLiving> targets, int buffId, int overrideDurationMs)
    {
        if (targets == null || targets.Count == 0 || buffId <= 0)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die)
            {
                continue;
            }
            BaseBuffData buffData = BuffMgr.Instance.GetBuffData(buffId, target);
            if (buffData == null)
            {
                continue;
            }
            if (overrideDurationMs > 0)
            {
                buffData.buffTime = overrideDurationMs / 1000f;
            }
            BuffMgr.Instance.OnAddBuff(buffData);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    public void AddRuntimeBuff(List<BaseLiving> targets, EBuffType buffType, float durationSec)
    {
        if (targets == null || targets.Count == 0 || durationSec <= 0f)
        {
            return;
        }
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving target = targets[i];
            if (target == null || target.State == EFightRoleState.Die)
            {
                continue;
            }
            BaseBuffData buffData = new BaseBuffData();
            buffData.type = buffType;
            buffData.target = target;
            buffData.buffTime = durationSec;
            buffData.buffVal = 0;
            BuffMgr.Instance.OnAddBuff(buffData);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    public void TryExtraAttack(AffixRuntimeState state, FightAffixEventContext ctx, int times)
    {
        if (state == null || ctx == null || ctx.attacker == null || ctx.target == null || ctx.hurtData == null)
        {
            return;
        }
        if (ctx.eventType != EAffixEventType.AfterAttack || ctx.hurtData.isSecondary)
        {
            return;
        }
        if (ctx.attacker.State == EFightRoleState.Die || ctx.target.State == EFightRoleState.Die)
        {
            return;
        }
        if (!this.ExecutingOffensiveAffixMatchesAttacker(ctx.attacker))
        {
            return;
        }

        int attackSerial = ctx.hurtData.attackSerial;
        if (attackSerial == 0)
        {
            attackSerial = ctx.attacker.AttackSerial;
        }
        if (state.lastAttackSerialByAttacker.TryGetValue(ctx.attacker.id, out int lastSerial) && lastSerial == attackSerial)
        {
            return;
        }
        state.lastAttackSerialByAttacker[ctx.attacker.id] = attackSerial;

        if (state.Ref.effectPara2 == 1)
        {
            if (ctx.attacker.livingData is SoliderData soldier && soldier.Ref != null
                && soldier.Ref.bulletType == (int)EBulletType.ParabolaPao)
            {
                BulletData projectile = BulletMgr.Instance.GetBulletData(soldier.Ref, ctx.attacker, ctx.target);
                projectile.attackSerial = attackSerial;
                projectile.isSecondary = true;
                BulletMgr.Instance.OnAddBullet(projectile);
                this.NoteAffixConsequentialOutcome(1);
            }
            return;
        }

        int hitTimes = Mathf.Max(1, times);
        for (int i = 0; i < hitTimes; i++)
        {
            if (ctx.attacker == null || ctx.target == null || ctx.attacker.State == EFightRoleState.Die || ctx.target.State == EFightRoleState.Die)
            {
                break;
            }

            HurtData val;
            if (ctx.attacker.livingData != null && ctx.attacker.livingData.basicAttackTrueDamage)
            {
                EHurtType ht = ctx.attacker.livingData.basicAttackTrueIgnoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
                val = FightValMgr.GetHurt(ctx.attacker.livingData, ctx.target.livingData, ht);
            }
            else
            {
                val = FightValMgr.GetHurt(ctx.attacker.livingData, ctx.target.livingData);
            }
            val.sourceLiving = ctx.attacker;
            val.isSecondary = true;
            val.isBasicAttack = true;
            val.attackSerial = attackSerial;
            val.battleLogCause = this.BuildAffixProcTrace(ctx, state.Ref, state.camp, state.scopeSoliderType, $"额外普攻（共{hitTimes}段，本段{i + 1}）");
            ctx.attacker.DealDamageTo(ctx.target, val);
            this.NoteAffixConsequentialOutcome(1);
        }
    }

    public void TriggerDeathExplosion(BaseLiving dead, AffixRef affix)
    {
        if (dead == null || dead.transform == null || dead.State != EFightRoleState.Die)
        {
            return;
        }
        float radius = affix.effectPara1 > 0 ? affix.effectPara1 / 1000f : 0.8f;
        float hpPercent = affix.effectPara2 > 0 ? affix.effectPara2 / 1000f : 0f;
        float flatDamage = affix.effectPara3;

        ERoleCamp targetCamp = dead.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        List<BaseLiving> list = EnemyFindTarget.Instance.GetAreaTarget(targetCamp, dead.transform.position, radius);
        if (list == null || list.Count == 0)
        {
            return;
        }
        int boomHits = 0;
        for (int i = 0; i < list.Count; i++)
        {
            BaseLiving target = list[i];
            if (target == null || target.State == EFightRoleState.Die || target.LifeData == null)
            {
                continue;
            }
            float dmg = flatDamage > 0 ? flatDamage : target.LifeData.maxHP * hpPercent;
            if (dmg <= 0f)
            {
                continue;
            }
            HurtData hd = HurtData.Create(dmg, dead, EFloatType.Default);
            hd.isSecondary = true;
            hd.battleLogCause = this.BuildAffixProcTrace(null, affix, dead.Camp, 0, "死亡爆炸范围伤害");
            target.ChangeHp(hd);
            boomHits++;
        }

        if (boomHits > 0)
        {
            this.NoteAffixConsequentialOutcome(boomHits);
        }
    }

    public void TriggerDeathSummon(BaseLiving dead, AffixRef affix)
    {
        if (dead == null || dead.transform == null)
        {
            return;
        }
        int unitRefId = affix.effectPara1;
        int count = affix.effectPara2;
        if (unitRefId <= 0 || count <= 0)
        {
            return;
        }
        SkillRef fakeSkill = new SkillRef();
        fakeSkill.type = (int)ESkillType.RoundSummonSolider;
        fakeSkill.para1 = unitRefId;
        fakeSkill.para2 = count;
        RoundSkillExecutor.TryApply(FightMgr.Instance.data, fakeSkill, dead.Camp, dead.transform.position, true);
        this.NoteAffixConsequentialOutcome(1);
    }

    public void GrantSoliderGroup(FightAffixEventContext ctx, int unitRefId, int count)
    {
        if (unitRefId <= 0 || count <= 0 || FightMgr.Instance == null || FightMgr.Instance.data == null)
        {
            return;
        }
        ERoleCamp camp = ERoleCamp.A;
        Vector3 fromPos = Vector3.zero;
        if (ctx != null)
        {
            if (ctx.source != null)
            {
                camp = ctx.source.Camp;
                fromPos = ctx.source.transform.position;
            }
            else
            {
                camp = ctx.camp;
            }
        }
        SkillRef fakeSkill = new SkillRef();
        fakeSkill.type = (int)ESkillType.RoundSummonSolider;
        fakeSkill.para1 = unitRefId;
        fakeSkill.para2 = count;
        RoundSkillExecutor.TryApply(FightMgr.Instance.data, fakeSkill, camp, fromPos, true);
        this.NoteAffixConsequentialOutcome(1);
    }

    public void GrantGroundBuffCard(FightAffixEventContext ctx, int cardRefId, int count)
    {
        if (cardRefId <= 0 || count <= 0 || this.data == null || this.data.fightBgData == null)
        {
            return;
        }
        ERoleCamp camp = ERoleCamp.A;
        if (ctx != null)
        {
            if (ctx.source != null) camp = ctx.source.Camp;
            else if (ctx.camp == ERoleCamp.B) camp = ERoleCamp.B;
        }

        List<FightBgItemData> cells = camp == ERoleCamp.A ? this.data.fightBgData.itemDatasA : this.data.fightBgData.itemDatasB;
        if (cells == null || cells.Count == 0)
        {
            return;
        }

        CardRef cardRef = TouchBallMgr.Instance.GetBuildingRef(cardRefId);
        if (cardRef == null)
        {
            return;
        }

        int remain = count;
        int placed = 0;
        for (int i = 0; i < cells.Count && remain > 0; i++)
        {
            FightBgItemData cell = cells[i];
            if (cell == null || cell.HasCard())
            {
                continue;
            }
            cell.SetCardRef(cardRef);
            remain--;
            placed++;
        }

        if (placed > 0)
        {
            this.NoteAffixConsequentialOutcome(placed);
        }
    }
}
