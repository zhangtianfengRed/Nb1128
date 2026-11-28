using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 词缀效果执行。
/// </summary>
public class FightAffixEffectExecutor
{
    private readonly AffixMgr mgr;

    public FightAffixEffectExecutor(AffixMgr mgr)
    {
        this.mgr = mgr;
    }

    private bool AllowOffensiveBeforeAttackInstant(FightAffixEventContext ctx)
    {
        return ctx != null
            && ctx.eventType == EAffixEventType.BeforeAttack
            && this.mgr != null
            && this.mgr.ExecutingOffensiveAffixMatchesAttacker(ctx.attacker);
    }

    public void Execute(AffixRuntimeState state, FightAffixEventContext ctx, List<BaseLiving> targets, FightAffixSettlementResult settlementResult)
    {
        if (state == null || state.Ref == null)
        {
            return;
        }
        AffixRef affix = state.Ref;
        EAffixEffectType effectType = (EAffixEffectType)affix.effectType;
        float durationSec = affix.durationMs > 0 ? affix.durationMs / 1000f : 0f;

        switch (effectType)
        {
            case EAffixEffectType.AddAttPercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddHpPercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddDefFlat:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1, durationSec);
                break;
            case EAffixEffectType.AddAvoidPercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddAttSpeedPercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddMoveSpeedPercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddCritical:
                if (ctx.eventType == EAffixEventType.BeforeAttack && durationSec <= 0f && ctx.hurtData != null)
                {
                    if (this.AllowOffensiveBeforeAttackInstant(ctx))
                    {
                        int critical = affix.effectPara1;
                        if (ctx.attacker != null && ctx.attacker.livingData != null && (critical >= 1000 || NumberUtils.GetRange(0, 1000) < critical))
                        {
                            FightValMgr.ForceCritical(ctx.attacker.livingData, ctx.hurtData);
                            this.mgr.AppendInstantAffixNoteToHurt(ctx, affix, "本次攻击强制/触发暴击判定");
                            this.mgr.NoteAffixConsequentialOutcome(1);
                        }
                    }
                }
                else
                {
                    this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1, durationSec);
                }
                break;
            case EAffixEffectType.AddAcquirePercent:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.HealMissingHpOnKill:
            case EAffixEffectType.HealMaxHpOnKill:
                var killer = ctx.killer;
                if (ctx.eventType != EAffixEventType.UnitKill || killer == null || ctx.dead == null
                    || killer.State == EFightRoleState.Die || killer.LifeData == null
                    || killer.Camp != state.camp || ctx.dead.Camp == killer.Camp
                    || (effectType == EAffixEffectType.HealMissingHpOnKill && !(ctx.dead is Solider))
                    || (state.scopeSoliderType > 0 && killer.livingData?.relationType != state.scopeSoliderType))
                    break;
                float missingHp = killer.LifeData.maxHP - killer.LifeData.currHP;
                float baseHp = effectType == EAffixEffectType.HealMissingHpOnKill
                    ? missingHp : killer.LifeData.maxHP;
                float heal = Mathf.Min(missingHp, baseHp * affix.effectPara1 / 1000f);
                if (heal > 0f)
                {
                    HurtData healData = HurtData.Create(-heal, killer, EFloatType.JiaXue);
                    healData.isSecondary = true;
                    killer.ChangeHp(healData);
                    this.mgr.NoteAffixConsequentialOutcome(1);
                }
                break;
            case EAffixEffectType.HealPercentPerSec:
                this.mgr.ApplyRegenModifier(affix, targets, affix.effectPara1 / 1000f, durationSec);
                break;
            case EAffixEffectType.AddDamagePercent:
            case EAffixEffectType.FirstHitDamagePercent:
                if (affix.triggerType == (int)EAffixTriggerType.OnAttackBurningTarget
                    && this.mgr.GetScopedBattleAffix(ctx.attacker, effectType, EAffixTriggerType.OnAttackBurningTarget)?.id != affix.id)
                    break;
                if (ctx.eventType == EAffixEventType.BeforeAttack && durationSec <= 0f && ctx.hurtData != null)
                {
                    if (this.AllowOffensiveBeforeAttackInstant(ctx))
                    {
                        ctx.hurtData.hurtVal *= 1f + affix.effectPara1 / 1000f;
                        this.mgr.AppendInstantAffixNoteToHurt(ctx, affix, $"本次普攻伤害 × (1 + {(affix.effectPara1 / 1000f):F3})（造成伤害%+）");
                        this.mgr.NoteAffixConsequentialOutcome(1);
                    }
                }
                else
                {
                    this.mgr.ApplyDamageModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec, affix.effectPara2, 0, 0);
                }
                break;
            case EAffixEffectType.AddDamageRandomPercent:
                if (ctx.eventType == EAffixEventType.BeforeAttack && ctx.hurtData != null)
                {
                    if (this.AllowOffensiveBeforeAttackInstant(ctx))
                    {
                        float minVal = affix.effectPara1 / 1000f;
                        float maxVal = affix.effectPara2 / 1000f;
                        if (maxVal < minVal)
                        {
                            float tmp = maxVal;
                            maxVal = minVal;
                            minVal = tmp;
                        }
                        float randomVal = Random.Range(minVal, maxVal);
                        ctx.hurtData.hurtVal *= 1f + randomVal;
                        this.mgr.AppendInstantAffixNoteToHurt(ctx, affix, $"本次普攻伤害 × (1 + {randomVal:F3})（随机造成伤害%，区间{minVal:F3}~{maxVal:F3}）");
                        this.mgr.NoteAffixConsequentialOutcome(1);
                    }
                }
                else
                {
                    this.mgr.ApplyDamageModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec, affix.effectPara2, 0, 0);
                }
                break;
            case EAffixEffectType.AddDamageToTypePercent:
            {
                int p1 = affix.effectPara2 > 0 ? affix.effectPara2 : affix.targetPara1;
                this.mgr.ApplyDamageModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec, p1, affix.targetPara2, affix.targetPara3);
                break;
            }
            case EAffixEffectType.ReduceRemoteDamageTakenPercent:
            case EAffixEffectType.ReduceMeleeDamageTakenPercent:
                if (affix.triggerType == (int)EAffixTriggerType.OnBeingAttackedByAttType
                    && ctx.eventType == EAffixEventType.BeforeAttack && ctx.hurtData != null)
                {
                    ctx.hurtData.hurtVal *= 1f - Mathf.Clamp01(affix.effectPara1 / 1000f);
                    this.mgr.AppendInstantAffixNoteToHurt(ctx, affix, "本次受击减伤");
                    this.mgr.NoteAffixConsequentialOutcome(1);
                    break;
                }
                this.mgr.ApplyDamageModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec, 0, 0, 0);
                break;
            case EAffixEffectType.AddDamageToHeroPercent:
            case EAffixEffectType.AddDamageToNonHeroPercent:
            case EAffixEffectType.ReduceHeroDamageTakenPercent:
            case EAffixEffectType.ReduceNonHeroDamageTakenPercent:
            case EAffixEffectType.AddDamageToRemotePercent:
            case EAffixEffectType.AddDamageToMeleePercent:
                this.mgr.ApplyDamageModifier(affix, targets, effectType, affix.effectPara1 / 1000f, durationSec, 0, 0, 0);
                break;
            case EAffixEffectType.AddCriticalMultiple:
                this.mgr.ApplyStatModifier(affix, targets, effectType, affix.effectPara1, durationSec);
                break;
            case EAffixEffectType.DealTargetMaxHpPercent:
                this.mgr.DealTargetMaxHpPercent(ctx, targets, affix.effectPara1 / 1000f);
                break;
            case EAffixEffectType.ExecuteTargetLowHp:
                this.mgr.ExecuteTargetLowHp(ctx, targets, affix.effectPara1 / 1000f);
                break;
            case EAffixEffectType.AddBuffById:
                this.mgr.AddBuffById(targets, affix.effectPara1, affix.effectPara2);
                break;
            case EAffixEffectType.AddInvincible:
                this.mgr.AddRuntimeBuff(targets, EBuffType.Invincible, affix.effectPara1 / 1000f);
                break;
            case EAffixEffectType.AddStun:
                this.mgr.AddRuntimeBuff(targets, EBuffType.Stun, affix.effectPara1 / 1000f);
                break;
            case EAffixEffectType.AddFreeze:
                this.mgr.AddRuntimeBuff(targets, EBuffType.Freeze, affix.effectPara1 / 1000f);
                break;
            case EAffixEffectType.ExtraAttack:
                this.mgr.TryExtraAttack(state, ctx, Mathf.Max(1, affix.effectPara1));
                break;
            case EAffixEffectType.DeathExplosion:
                this.mgr.TriggerDeathExplosion(ctx.dead, affix);
                break;
            case EAffixEffectType.DeathSummon:
                this.mgr.TriggerDeathSummon(ctx.dead, affix);
                break;
            case EAffixEffectType.SettlementRewardMul:
                if (settlementResult != null)
                {
                    settlementResult.rewardMul *= Mathf.Max(0f, affix.effectPara1 / 1000f);
                    this.mgr.NoteAffixConsequentialOutcome(1);
                }
                break;
            case EAffixEffectType.SettlementScoreMul:
                if (settlementResult != null)
                {
                    settlementResult.scoreMul *= Mathf.Max(0f, affix.effectPara1 / 1000f);
                    this.mgr.NoteAffixConsequentialOutcome(1);
                }
                break;
            case EAffixEffectType.ReviveChance:
                this.mgr.ApplyReviveModifier(affix, targets, affix.effectPara1, affix.effectPara2, durationSec);
                break;
            case EAffixEffectType.GrantSoliderGroup:
                this.mgr.GrantSoliderGroup(ctx, affix.effectPara1, affix.effectPara2);
                break;
            case EAffixEffectType.KillReinforcement:
                if (RoundSkillExecutor.TryApplyKillReinforcement(FightMgr.Instance?.data, ctx.killer as Solider))
                    this.mgr.NoteAffixConsequentialOutcome(1);
                break;
            case EAffixEffectType.GrantGroundBuffCard:
                this.mgr.GrantGroundBuffCard(ctx, affix.effectPara1, affix.effectPara2);
                break;
            default:
                break;
        }
    }
}
