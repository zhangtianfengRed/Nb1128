using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 词缀条件判定。
/// </summary>
public class FightAffixConditionEvaluator
{
    public bool Match(AffixRuntimeState state, FightAffixEventContext ctx, FightAffixRuntimeData runtime, out string uniqueKey)
    {
        uniqueKey = null;
        if (state == null || state.Ref == null || ctx == null || runtime == null)
        {
            return false;
        }

        AffixRef affix = state.Ref;
        if (!this.IsScopeAllowed((EAffixScope)affix.scope, ctx, runtime))
        {
            return false;
        }
        if (affix.maxPerMatch > 0 && state.triggerCountMatch >= affix.maxPerMatch)
        {
            return false;
        }
        if (affix.maxPerPhase > 0 && state.triggerCountPhase >= affix.maxPerPhase)
        {
            return false;
        }

        EAffixTriggerType triggerType = (EAffixTriggerType)affix.triggerType;
        bool conditionMet = false;
        switch (triggerType)
        {
            case EAffixTriggerType.Continuous:
                conditionMet = this.MatchContinuous(affix, ctx);
                break;
            case EAffixTriggerType.OnPreparePhaseStart:
                conditionMet = ctx.eventType == EAffixEventType.PreparePhaseStart;
                break;
            case EAffixTriggerType.OnBattlePhaseStart:
                conditionMet = ctx.eventType == EAffixEventType.BattlePhaseStart;
                break;
            case EAffixTriggerType.OnBattlePhaseEnd:
                conditionMet = ctx.eventType == EAffixEventType.BattlePhaseEnd;
                break;
            case EAffixTriggerType.OnBeforeAttack:
                conditionMet = this.MatchBeforeAfterAttack(state, ctx, true);
                if (conditionMet && affix.effectType == (int)EAffixEffectType.FirstHitDamagePercent)
                {
                    conditionMet = ctx.hurtData != null && ctx.hurtData.isBasicAttack;
                    if (conditionMet)
                        uniqueKey = $"first_hit_{ctx.attacker.id}_{ctx.target.id}";
                }
                break;
            case EAffixTriggerType.OnAfterAttack:
                conditionMet = this.MatchBeforeAfterAttack(state, ctx, false);
                break;
            case EAffixTriggerType.OnHpCrossBelow:
                conditionMet = this.MatchHpCross(ctx, affix, true);
                break;
            case EAffixTriggerType.OnHpCrossAbove:
                conditionMet = this.MatchHpCross(ctx, affix, false);
                break;
            case EAffixTriggerType.OnUnitDead:
                conditionMet = ctx.eventType == EAffixEventType.UnitDead && ctx.dead != null;
                break;
            case EAffixTriggerType.OnUnitKill:
                conditionMet = ctx.eventType == EAffixEventType.UnitKill && ctx.killer != null && ctx.dead != null;
                if (conditionMet && (EAffixEffectType)affix.effectType == EAffixEffectType.KillReinforcement)
                {
                    conditionMet = ctx.killer is Solider killer
                        && killer.Camp == state.camp && ctx.dead.Camp != killer.Camp
                        && killer.ItemData?.Ref != null && !killer.ItemData.Ref.isHero
                        && !killer.ItemData.IsFinalStar && !killer.ItemData.isKillReinforcement
                        && (state.scopeSoliderType <= 0 || killer.ItemData.Ref.soliderType == state.scopeSoliderType);
                }
                break;
            case EAffixTriggerType.OnGainSolider:
                conditionMet = this.MatchGainSolider(ctx, affix);
                break;
            case EAffixTriggerType.OnInterval:
                conditionMet = this.MatchInterval(state, runtime, ctx, affix);
                break;
            case EAffixTriggerType.OnSettlement:
                conditionMet = this.MatchSettlement(ctx, affix);
                break;
            case EAffixTriggerType.OnAttackedBySoliderType:
                conditionMet = this.MatchAttackedByType(ctx, affix, out uniqueKey);
                break;
            case EAffixTriggerType.OnBattleCountBelow:
                conditionMet = this.MatchBattleCount(ctx, affix, true);
                break;
            case EAffixTriggerType.OnBattleCountAbove:
                conditionMet = this.MatchBattleCount(ctx, affix, false);
                break;
            case EAffixTriggerType.OnBattleTypeCountBelow:
                conditionMet = this.MatchBattleTypeCount(ctx, affix, true);
                break;
            case EAffixTriggerType.OnBattleTypeCountAbove:
                conditionMet = this.MatchBattleTypeCount(ctx, affix, false);
                break;
            case EAffixTriggerType.OnAttackAbnormalTarget:
                conditionMet = this.MatchAttackAbnormal(ctx);
                break;
            case EAffixTriggerType.OnAttackBurningTarget:
                conditionMet = this.MatchBeforeAfterAttack(state, ctx, true)
                    && ctx.hurtData != null && ctx.hurtData.isBasicAttack
                    && (ctx.target.GetComponent<BurnBuff>() != null
                        || FightMgr.Instance?.finalStarSkills.IsBurning(ctx.target) == true);
                break;
            case EAffixTriggerType.OnTargetHpBelowInFight:
                conditionMet = this.MatchTargetHpInFight(ctx, affix, true);
                break;
            case EAffixTriggerType.OnTargetHpAboveInFight:
                conditionMet = this.MatchTargetHpInFight(ctx, affix, false);
                break;
            case EAffixTriggerType.OnSelfUnderSlowOrControl:
                conditionMet = this.MatchSelfUnderControl(ctx);
                break;
            case EAffixTriggerType.OnBattlePhaseIndexLE:
                conditionMet = this.MatchBattlePhaseIndex(runtime, affix, true, ctx);
                break;
            case EAffixTriggerType.OnBattlePhaseIndexGE:
                conditionMet = this.MatchBattlePhaseIndex(runtime, affix, false, ctx);
                break;
            case EAffixTriggerType.OnEveryNAttack:
                conditionMet = this.MatchEveryNAttack(state, ctx, affix);
                break;
            case EAffixTriggerType.OnBeingAttackedByAttType:
                conditionMet = this.MatchBeingAttackedByAttType(state, ctx, affix);
                break;
            case EAffixTriggerType.OnSelfHpBelowInFight:
                conditionMet = this.MatchSelfHpBelowInFight(ctx, affix);
                break;
            case EAffixTriggerType.OnTargetFullHp:
                var targetLife = ctx.target?.LifeData;
                conditionMet = ctx.eventType == EAffixEventType.BeforeAttack
                    && ctx.hurtData != null && ctx.hurtData.isBasicAttack && !ctx.hurtData.isSecondary
                    && targetLife != null && targetLife.maxHP > 0
                    && targetLife.currHP >= targetLife.maxHP;
                break;
            default:
                return false;
        }

        if (!conditionMet)
        {
            return false;
        }

        if (!this.PassAttackScopedOwnership(state, ctx))
        {
            return false;
        }

        // 通用触发概率（triggerChance，千分比；0=必然触发；在具体条件满足后才做概率判定）
        if (affix.triggerChance > 0 && NumberUtils.GetRange(0, 1000) >= affix.triggerChance)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 对 BeforeAttack/AfterAttack：当存在兵种 scope 时，统一约束「谁拥有这条 runtime 词缀」与事件中的 attacker/target 一致。
    /// 覆盖未走 <see cref="MatchBeforeAfterAttack"/> 的触发（如每 N 攻、目标血线、被远程打等），避免敌方攻击链误用我方宝石 scope。
    /// </summary>
    private bool PassAttackScopedOwnership(AffixRuntimeState state, FightAffixEventContext ctx)
    {
        if (state == null || state.Ref == null || ctx == null)
        {
            return true;
        }
        if (ctx.eventType != EAffixEventType.BeforeAttack && ctx.eventType != EAffixEventType.AfterAttack)
        {
            return true;
        }

        EAffixTriggerType trig = (EAffixTriggerType)state.Ref.triggerType;

        // 挑选/外部词缀在 BuildRuntimeStates 里常为 scope=0；MatchBeforeAfterAttack 不会过滤兵种，若不校验阵营，
        // 会出现「己方 runtime 条目」在敌方普攻 BeforeAttack 上仍执行 DealTargetMaxHp 等进攻向效果。
        if (state.scopeSoliderType <= 0)
        {
            if (trig != EAffixTriggerType.OnBeingAttackedByAttType &&
                trig != EAffixTriggerType.OnAttackedBySoliderType &&
                IsOffensiveProcOnAttackChain(state.Ref))
            {
                if (ctx.attacker == null)
                {
                    return false;
                }
                return ctx.attacker.Camp == state.camp;
            }
            return true;
        }

        if (trig == EAffixTriggerType.OnBeingAttackedByAttType)
        {
            if (ctx.target == null || ctx.target.livingData == null)
            {
                return false;
            }
            return ctx.target.Camp == state.camp && ctx.target.livingData.relationType == state.scopeSoliderType;
        }

        if (trig == EAffixTriggerType.OnAttackedBySoliderType)
        {
            if (ctx.target == null || ctx.target.livingData == null)
            {
                return false;
            }
            return ctx.target.Camp == state.camp && ctx.target.livingData.relationType == state.scopeSoliderType;
        }

        if (IsOffensiveProcOnAttackChain(state.Ref))
        {
            if (ctx.attacker == null || ctx.attacker.livingData == null)
            {
                return false;
            }
            return ctx.attacker.Camp == state.camp && ctx.attacker.livingData.relationType == state.scopeSoliderType;
        }

        if (ctx.attacker == null || ctx.target == null)
        {
            return false;
        }
        bool attackerMatch = ctx.attacker.livingData != null
            && ctx.attacker.Camp == state.camp
            && ctx.attacker.livingData.relationType == state.scopeSoliderType;
        bool targetMatch = ctx.target.livingData != null
            && ctx.target.Camp == state.camp
            && ctx.target.livingData.relationType == state.scopeSoliderType;
        return attackerMatch || targetMatch;
    }

    private bool IsScopeAllowed(EAffixScope scope, FightAffixEventContext ctx, FightAffixRuntimeData runtime)
    {
        switch (scope)
        {
            case EAffixScope.Battle:
                if (ctx.eventType == EAffixEventType.BattlePhaseStart || ctx.eventType == EAffixEventType.BattlePhaseEnd)
                {
                    return true;
                }
                if (ctx.eventType == EAffixEventType.Settlement || ctx.eventType == EAffixEventType.PreparePhaseStart)
                {
                    return false;
                }
                return runtime.currPhase == EAffixPhaseType.Battle;
            case EAffixScope.Prepare:
                if (ctx.eventType == EAffixEventType.PreparePhaseStart)
                {
                    return true;
                }
                if (ctx.eventType == EAffixEventType.Settlement || ctx.eventType == EAffixEventType.BattlePhaseStart || ctx.eventType == EAffixEventType.BattlePhaseEnd)
                {
                    return false;
                }
                return runtime.currPhase == EAffixPhaseType.Prepare;
            case EAffixScope.Out:
                return ctx.eventType == EAffixEventType.Settlement;
            case EAffixScope.None:
            default:
                return true;
        }
    }

    private bool MatchContinuous(AffixRef affix, FightAffixEventContext ctx)
    {
        EAffixScope scope = (EAffixScope)affix.scope;
        if (scope == EAffixScope.Prepare)
        {
            return ctx.eventType == EAffixEventType.PreparePhaseStart;
        }
        if (scope == EAffixScope.Battle)
        {
            return ctx.eventType == EAffixEventType.BattlePhaseStart;
        }
        if (scope == EAffixScope.Out)
        {
            return ctx.eventType == EAffixEventType.Settlement;
        }
        return false;
    }

    private bool MatchBeforeAfterAttack(AffixRuntimeState state, FightAffixEventContext ctx, bool before)
    {
        if (before && ctx.eventType != EAffixEventType.BeforeAttack)
        {
            return false;
        }
        if (!before && ctx.eventType != EAffixEventType.AfterAttack)
        {
            return false;
        }
        if (ctx.attacker == null || ctx.target == null)
        {
            return false;
        }
        if (ctx.hurtData != null && ctx.hurtData.isSecondary)
        {
            // 二次伤害/治疗不参与基础攻击触发，避免递归。
            return false;
        }
        // 当词缀绑定了特定兵种（解锁词缀/宝石）：须落在归属阵营 state.camp 上。
        // 进攻类（附伤、加攻、暴击、斩杀、额外普攻、上控制等）仅允许「攻击方」命中 scope，避免敌方攻击我方剑士时，
        // 因受击方 relationType 恰好等于我方宝石兵种而误触发我方镶嵌词缀。
        // 非进攻类仍允许「被击方」命中 scope，以兼容以受击方为归属的防御/反制配置。
        if (state != null && state.scopeSoliderType > 0 && state.Ref != null)
        {
            bool attackerMatch = ctx.attacker.livingData != null
                && ctx.attacker.Camp == state.camp
                && ctx.attacker.livingData.relationType == state.scopeSoliderType;
            bool targetMatch = ctx.target.livingData != null
                && ctx.target.Camp == state.camp
                && ctx.target.livingData.relationType == state.scopeSoliderType;
            if (!attackerMatch && !targetMatch)
            {
                return false;
            }
            if (IsOffensiveProcOnAttackChain(state.Ref))
            {
                return attackerMatch;
            }
            return attackerMatch || targetMatch;
        }
        return true;
    }

    /// <summary>
    /// 攻击链上由「当前攻击发起方」驱动的效果；其 scope 必须对齐 attacker，不能仅靠 target 兵种命中。
    /// </summary>
    private static bool IsOffensiveProcOnAttackChain(AffixRef affix)
    {
        switch ((EAffixEffectType)affix.effectType)
        {
            case EAffixEffectType.AddAttSpeedPercent:
                return affix.triggerType == (int)EAffixTriggerType.OnAfterAttack;
            case EAffixEffectType.AddCritical:
            case EAffixEffectType.AddDamagePercent:
            case EAffixEffectType.FirstHitDamagePercent:
            case EAffixEffectType.AddDamageRandomPercent:
            case EAffixEffectType.DealTargetMaxHpPercent:
            case EAffixEffectType.ExecuteTargetLowHp:
            case EAffixEffectType.ExtraAttack:
            case EAffixEffectType.AddBuffById:
            case EAffixEffectType.AddInvincible:
            case EAffixEffectType.AddStun:
            case EAffixEffectType.AddFreeze:
                return true;
            default:
                return false;
        }
    }

    private bool MatchHpCross(FightAffixEventContext ctx, AffixRef affix, bool isBelow)
    {
        if (ctx.eventType != EAffixEventType.HpThresholdCross)
        {
            return false;
        }
        float threshold = affix.triggerPara1 > 0 ? affix.triggerPara1 / 1000f : 0.3f;
        if (isBelow)
        {
            return ctx.fromHpPct > threshold && ctx.toHpPct <= threshold;
        }
        return ctx.fromHpPct < threshold && ctx.toHpPct >= threshold;
    }

    private bool MatchGainSolider(FightAffixEventContext ctx, AffixRef affix)
    {
        if (ctx.eventType != EAffixEventType.GainSolider)
        {
            return false;
        }
        bool hasTypeFilter = affix.triggerPara1 > 0;
        if (hasTypeFilter && ctx.soliderType != affix.triggerPara1)
        {
            return false;
        }
        int gainCount = hasTypeFilter ? ctx.gainCountType : ctx.gainCountTotal;
        if (gainCount <= 0)
        {
            gainCount = ctx.gainCount;
        }
        if (affix.triggerPara2 > 0 && gainCount < affix.triggerPara2)
        {
            return false;
        }
        if (affix.triggerPara3 == 1 && ctx.phaseType != EAffixPhaseType.Prepare)
        {
            return false;
        }
        if (affix.triggerPara3 == 2 && ctx.phaseType != EAffixPhaseType.Battle)
        {
            return false;
        }
        return true;
    }

    private bool MatchInterval(AffixRuntimeState state, FightAffixRuntimeData runtime, FightAffixEventContext ctx, AffixRef affix)
    {
        if (ctx.eventType != EAffixEventType.Tick)
        {
            return false;
        }
        float intervalSec = affix.intervalMs > 0 ? affix.intervalMs / 1000f : affix.triggerPara1 / 1000f;
        if (intervalSec <= 0f)
        {
            return false;
        }
        if (state.nextIntervalTime <= 0f)
        {
            state.nextIntervalTime = runtime.matchTime + intervalSec;
            return true;
        }
        if (runtime.matchTime + 0.0001f < state.nextIntervalTime)
        {
            return false;
        }
        state.nextIntervalTime = runtime.matchTime + intervalSec;
        return true;
    }

    private bool MatchSettlement(FightAffixEventContext ctx, AffixRef affix)
    {
        if (ctx.eventType != EAffixEventType.Settlement)
        {
            return false;
        }
        // triggerPara1: 0=无条件,1=胜利,2=满血胜利
        switch (affix.triggerPara1)
        {
            case 1:
                return ctx.isWin;
            case 2:
                return ctx.isWin && ctx.isFullHpWin;
            default:
                return true;
        }
    }

    private bool MatchAttackedByType(FightAffixEventContext ctx, AffixRef affix, out string uniqueKey)
    {
        uniqueKey = null;
        if (ctx.eventType != EAffixEventType.AfterAttack || ctx.attacker == null || ctx.target == null)
        {
            return false;
        }
        int type = this.GetSoliderType(ctx.attacker);
        if (affix.triggerPara1 > 0 && type != affix.triggerPara1)
        {
            return false;
        }
        // triggerPara2=1 -> 每阶段按“被攻击者”去重。
        if (affix.triggerPara2 == 1)
        {
            uniqueKey = "attacked_by_type_" + ctx.target.id;
        }
        return true;
    }

    private bool MatchBattleCount(FightAffixEventContext ctx, AffixRef affix, bool isBelow)
    {
        if (!this.IsCountEvent(ctx.eventType))
        {
            return false;
        }
        int threshold = affix.triggerPara1;
        if (threshold <= 0)
        {
            return false;
        }
        ERoleCamp camp = this.ResolveCampForCount(ctx, affix);
        int count = this.GetLivingCount(camp);
        return isBelow ? (count < threshold) : (count > threshold);
    }

    private bool MatchBattleTypeCount(FightAffixEventContext ctx, AffixRef affix, bool isBelow)
    {
        if (!this.IsCountEvent(ctx.eventType))
        {
            return false;
        }
        int threshold = affix.triggerPara1;
        if (threshold <= 0)
        {
            return false;
        }
        ERoleCamp camp = this.ResolveCampForCount(ctx, affix);
        int typeCount = this.GetLivingTypeCount(camp);
        return isBelow ? (typeCount < threshold) : (typeCount > threshold);
    }

    private bool MatchAttackAbnormal(FightAffixEventContext ctx)
    {
        if (ctx.eventType != EAffixEventType.BeforeAttack || ctx.target == null)
        {
            return false;
        }
        return BuffUtil.HasAbnormalState(ctx.target) || FightMgr.Instance?.finalStarSkills.HasAbnormalStatus(ctx.target) == true;
    }

    private bool MatchTargetHpInFight(FightAffixEventContext ctx, AffixRef affix, bool isBelow)
    {
        if (ctx.eventType != EAffixEventType.BeforeAttack || ctx.target == null || ctx.target.LifeData == null)
        {
            return false;
        }
        float maxHp = Mathf.Max(1f, ctx.target.LifeData.maxHP);
        float ratio = ctx.target.LifeData.currHP / maxHp;
        float threshold = affix.triggerPara1 > 0 ? affix.triggerPara1 / 1000f : 0.3f;
        return isBelow ? (ratio < threshold) : (ratio > threshold);
    }

    private bool MatchSelfUnderControl(FightAffixEventContext ctx)
    {
        if (ctx.eventType != EAffixEventType.BeforeAttack || ctx.attacker == null)
        {
            return false;
        }
        if (ctx.attacker.livingData != null && ctx.attacker.livingData.IsControlDisabled())
        {
            return true;
        }
        return BuffUtil.HasMoveOrAttackSpeedDebuff(ctx.attacker);
    }

    private bool MatchBattlePhaseIndex(FightAffixRuntimeData runtime, AffixRef affix, bool isLE, FightAffixEventContext ctx)
    {
        if (ctx.eventType != EAffixEventType.BattlePhaseStart &&
            ctx.eventType != EAffixEventType.BeforeAttack &&
            ctx.eventType != EAffixEventType.AfterAttack &&
            ctx.eventType != EAffixEventType.UnitDead &&
            ctx.eventType != EAffixEventType.UnitKill)
        {
            return false;
        }
        int threshold = affix.triggerPara1;
        if (threshold <= 0)
        {
            return false;
        }
        return isLE ? (runtime.battlePhaseIndex <= threshold) : (runtime.battlePhaseIndex >= threshold);
    }

    private bool MatchEveryNAttack(AffixRuntimeState state, FightAffixEventContext ctx, AffixRef affix)
    {
        if (state == null || ctx == null || affix == null)
        {
            return false;
        }
        if (ctx.eventType != EAffixEventType.BeforeAttack || ctx.attacker == null)
        {
            return false;
        }
        if (ctx.hurtData != null && ctx.hurtData.isSecondary)
        {
            return false;
        }

        int n = affix.triggerPara1 > 0 ? affix.triggerPara1 : 3;
        if (n <= 1)
        {
            return true;
        }

        int attackerId = ctx.attacker.id;
        int count = 0;
        state.attackCountByAttacker.TryGetValue(attackerId, out count);
        count++;
        if (count < n)
        {
            state.attackCountByAttacker[attackerId] = count;
            return false;
        }
        state.attackCountByAttacker[attackerId] = 0;
        return true;
    }

    /// <summary>
    /// 被指定攻击类型单位攻击时触发（BeforeAttack 视角）。
    /// triggerPara1: 攻击类型过滤 0=不限 1=近战 2=远程
    /// triggerPara2: 概率千分比，0=必然触发
    /// state.scopeSoliderType: 限定被攻击方兵种，0=不限
    /// </summary>
    private bool MatchBeingAttackedByAttType(AffixRuntimeState state, FightAffixEventContext ctx, AffixRef affix)
    {
        if (ctx.eventType != EAffixEventType.BeforeAttack)
        {
            return false;
        }
        if (ctx.attacker == null || ctx.attacker.livingData == null)
        {
            return false;
        }
        if (ctx.target == null || ctx.target.livingData == null)
        {
            return false;
        }
        if (ctx.hurtData != null && ctx.hurtData.isSecondary)
        {
            return false;
        }

        // 攻击类型过滤：1=近战，2=远程，0=不限
        if (affix.triggerPara1 == 1 && ctx.attacker.livingData.attType != EAttackType.Combat)
        {
            return false;
        }
        if (affix.triggerPara1 == 2 && ctx.attacker.livingData.attType != EAttackType.Remote)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 攻击时动态检查自身血量是否低于阈值（BeforeAttack，每次攻击都会重新检查）。
    /// triggerPara1: 自身血量阈值（千分比，默认 300=30%）；当前血量低于此值时触发。
    /// 建议配合短 durationMs（如 2000ms）+ stackMode=2 使用：
    ///   触发时刷新 modifier 时长，血量恢复到阈值以上后不再触发，modifier 自然到期消失。
    /// </summary>
    private bool MatchSelfHpBelowInFight(FightAffixEventContext ctx, AffixRef affix)
    {
        if (ctx.eventType != EAffixEventType.BeforeAttack)
        {
            return false;
        }
        if (ctx.attacker == null || ctx.attacker.LifeData == null)
        {
            return false;
        }
        if (ctx.hurtData != null && ctx.hurtData.isSecondary)
        {
            return false;
        }

        float maxHp = Mathf.Max(1f, ctx.attacker.LifeData.maxHP);
        float ratio = ctx.attacker.LifeData.currHP / maxHp;
        float threshold = affix.triggerPara1 > 0 ? affix.triggerPara1 / 1000f : 0.3f;
        if (ratio >= threshold)
        {
            return false;
        }

        return true;
    }

    private bool IsCountEvent(EAffixEventType eventType)
    {
        return eventType == EAffixEventType.BattlePhaseStart ||
               eventType == EAffixEventType.UnitDead ||
               eventType == EAffixEventType.GainSolider;
    }

    private ERoleCamp ResolveCampForCount(FightAffixEventContext ctx, AffixRef affix)
    {
        if (affix.triggerPara2 == 1) return ERoleCamp.A;
        if (affix.triggerPara2 == 2) return ERoleCamp.B;
        if (ctx.source != null) return ctx.source.Camp;
        if (ctx.attacker != null) return ctx.attacker.Camp;
        if (ctx.dead != null) return ctx.dead.Camp;
        return ERoleCamp.A;
    }

    private int GetSoliderType(BaseLiving living)
    {
        if (living == null || living.livingData == null)
        {
            return 0;
        }
        return living.livingData.relationType;
    }

    private int GetLivingCount(ERoleCamp camp)
    {
        MapData mapData = FightMgr.Instance != null ? FightMgr.Instance.data : null;
        if (mapData == null)
        {
            return 0;
        }
        List<BaseLiving> list = camp == ERoleCamp.A ? mapData.livingsA : mapData.livingsB;
        if (list == null)
        {
            return 0;
        }
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            BaseLiving living = list[i];
            if (living == null || living.State == EFightRoleState.Die)
            {
                continue;
            }
            if (living.livingData == null || living.livingData.livingType == ELivingType.Camp)
            {
                continue;
            }
            count++;
        }
        return count;
    }

    private int GetLivingTypeCount(ERoleCamp camp)
    {
        MapData mapData = FightMgr.Instance != null ? FightMgr.Instance.data : null;
        if (mapData == null)
        {
            return 0;
        }
        List<BaseLiving> list = camp == ERoleCamp.A ? mapData.livingsA : mapData.livingsB;
        if (list == null)
        {
            return 0;
        }
        HashSet<int> types = new HashSet<int>();
        for (int i = 0; i < list.Count; i++)
        {
            BaseLiving living = list[i];
            if (living == null || living.State == EFightRoleState.Die || living.livingData == null)
            {
                continue;
            }
            if (living.livingData.livingType == ELivingType.Camp)
            {
                continue;
            }
            int type = living.livingData.relationType;
            if (type > 0)
            {
                types.Add(type);
            }
        }
        return types.Count;
    }
}
