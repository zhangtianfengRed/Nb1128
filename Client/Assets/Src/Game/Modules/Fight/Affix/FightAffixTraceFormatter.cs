using System.Text;

/// <summary>
/// 战斗日志用词缀来源可读化（触发/效果/归属阵营等）。
/// </summary>
public static class FightAffixTraceFormatter
{
    public static string CampLabel(ERoleCamp camp)
    {
        return camp == ERoleCamp.A ? "己方词缀配置" : "敌方词缀配置";
    }

    public static string FormatProcLine(AffixRef r, EAffixEventType evt, ERoleCamp ownerCamp, int scopeSoliderType, string effectNote = null)
    {
        if (r == null)
        {
            return string.Empty;
        }

        string name = string.IsNullOrEmpty(r.name) ? $"词缀#{r.id}" : r.name;
        string scope = scopeSoliderType > 0 ? $"限定兵种type={scopeSoliderType}" : "不限定兵种(或走表内目标)";
        string trig = TriggerLabel(r.triggerType);
        string eff = EffectLabel(r.effectType);
        string ev = EventLabel(evt);
        string desc = string.IsNullOrEmpty(r.desc) ? string.Empty : r.desc.Trim();
        if (desc.Length > 80)
        {
            desc = desc.Substring(0, 77) + "...";
        }

        var sb = new StringBuilder(256);
        sb.Append("[词缀追溯] ").Append(name).Append("(id=").Append(r.id).Append(") · ").Append(CampLabel(ownerCamp));
        sb.Append(" · ").Append(scope);
        sb.Append("\n  触发:").Append(trig).Append("  效果类型:").Append(eff).Append("  当前事件:").Append(ev);
        if (!string.IsNullOrEmpty(effectNote))
        {
            sb.Append("\n  本次说明:").Append(effectNote);
        }

        if (!string.IsNullOrEmpty(desc))
        {
            sb.Append("\n  配置描述:「").Append(desc).Append("」");
        }

        return sb.ToString();
    }

    public static string FormatModifierApplyLine(AffixRef r)
    {
        if (r == null)
        {
            return string.Empty;
        }

        string name = string.IsNullOrEmpty(r.name) ? $"词缀#{r.id}" : r.name;
        return $"[词缀修饰·属性] {name}(id={r.id}) · 触发:{TriggerLabel(r.triggerType)} · 效果:{EffectLabel(r.effectType)}";
    }

    private static string EventLabel(EAffixEventType t)
    {
        switch (t)
        {
            case EAffixEventType.BeforeAttack: return "攻击前";
            case EAffixEventType.AfterAttack: return "攻击后";
            case EAffixEventType.BattlePhaseStart: return "战斗阶段开始";
            case EAffixEventType.BattlePhaseEnd: return "战斗阶段结束";
            case EAffixEventType.PreparePhaseStart: return "准备阶段开始";
            case EAffixEventType.HpThresholdCross: return "血量阈值跨越";
            case EAffixEventType.UnitDead: return "单位死亡";
            case EAffixEventType.UnitKill: return "击杀";
            case EAffixEventType.GainSolider: return "获得士兵";
            case EAffixEventType.Tick: return "周期Tick";
            case EAffixEventType.Settlement: return "结算";
            default: return t.ToString();
        }
    }

    private static string TriggerLabel(int triggerType)
    {
        switch ((EAffixTriggerType)triggerType)
        {
            case EAffixTriggerType.Continuous: return "持续(阶段挂载)";
            case EAffixTriggerType.OnPreparePhaseStart: return "准备阶段开始";
            case EAffixTriggerType.OnBattlePhaseStart: return "战斗阶段开始";
            case EAffixTriggerType.OnBattlePhaseEnd: return "战斗阶段结束";
            case EAffixTriggerType.OnBeforeAttack: return "攻击前";
            case EAffixTriggerType.OnAfterAttack: return "攻击后";
            case EAffixTriggerType.OnHpCrossBelow: return "血量降至阈值下";
            case EAffixTriggerType.OnHpCrossAbove: return "血量升至阈值上";
            case EAffixTriggerType.OnUnitDead: return "单位死亡";
            case EAffixTriggerType.OnUnitKill: return "击杀";
            case EAffixTriggerType.OnGainSolider: return "获得士兵";
            case EAffixTriggerType.OnInterval: return "周期";
            case EAffixTriggerType.OnSettlement: return "结算";
            case EAffixTriggerType.OnEveryNAttack: return "每N次攻击";
            default: return $"trigger#{triggerType}";
        }
    }

    private static string EffectLabel(int effectType)
    {
        switch ((EAffixEffectType)effectType)
        {
            case EAffixEffectType.AddAttPercent: return "攻击%";
            case EAffixEffectType.AddHpPercent: return "生命%";
            case EAffixEffectType.AddDefFlat: return "护甲";
            case EAffixEffectType.AddAvoidPercent: return "免伤%";
            case EAffixEffectType.AddDamagePercent: return "造成伤害%";
            case EAffixEffectType.AddDamageRandomPercent: return "随机造成伤害%";
            case EAffixEffectType.DealTargetMaxHpPercent: return "目标最大生命%附伤";
            case EAffixEffectType.ExecuteTargetLowHp: return "低血斩杀";
            case EAffixEffectType.ExtraAttack: return "额外普攻";
            case EAffixEffectType.DeathExplosion: return "死亡爆炸";
            case EAffixEffectType.DeathSummon: return "死亡召唤";
            case EAffixEffectType.KillReinforcement: return "击杀召唤";
            case EAffixEffectType.ReduceRemoteDamageTakenPercent: return "远程承伤减免%";
            case EAffixEffectType.ReduceMeleeDamageTakenPercent: return "近战承伤减免%";
            case EAffixEffectType.AddCritical: return "暴击相关";
            default: return $"effect#{effectType}";
        }
    }
}
