using System.Collections.Generic;
using UnityEngine;

public sealed partial class FinalStarSkillRuntime
{
    private const int UnitStatusSkillType = 1400;

    private sealed class NormalStatusHits
    {
        public LivingData Data;
        public SkillRef Rule;
        public int Count;
        public float Ready;
        public readonly HashSet<int> Serials = new HashSet<int>();
    }

    private readonly Dictionary<BaseLiving, NormalStatusHits> normalStatusHits =
        new Dictionary<BaseLiving, NormalStatusHits>();

    public float BattleTime => this.time;
    public int BattleRoundSerial { get; private set; }

    public void AfterNormalHit(BaseLiving source, BaseLiving target, HurtData hit)
    {
        if (this.map == null || !hit.isBasicAttack || hit.isSecondary || hit.isSplash || hit.attackSerial <= 0 || hit.hurtVal <= 0f
            || !(source.livingData is SoliderData data) || data.Ref == null || data.Ref.skill4 == 0
            || !Alive(source) || !IsEnemy(source, target) || !hit.reducedTargetHp) return;

        SkillRef rule = SkillMgr.Instance.GetRef(data.Ref.skill4);
        if (rule == null || rule.type != UnitStatusSkillType || rule.para1 < 1 || rule.para1 > 6
            || rule.para2 <= 0 || rule.para3 <= 0 || rule.para4 <= 0) return;
        if (!this.normalStatusHits.TryGetValue(source, out NormalStatusHits state) || state.Data != data || state.Rule != rule)
        {
            state = new NormalStatusHits { Data = data, Rule = rule };
            this.normalStatusHits[source] = state;
        }
        if (!state.Serials.Add(hit.attackSerial)) return;
        state.Count++;
        if (state.Count % rule.para4 != 0 || this.time < state.Ready) return;

        StatusKind kind = (StatusKind)rule.para1;
        float strength = kind == StatusKind.ArmorBreak ? rule.para2 : Mathf.Clamp01(rule.para2 / 1000f);
        if (kind == StatusKind.Poison || kind == StatusKind.Burn) strength *= Mathf.Max(0f, source.GetAtt());
        if (this.ApplyStatus(source, target, rule.chineseName, kind, strength, rule.para3 / 1000f, rule.para6 / 1000f))
            state.Ready = this.time + rule.para5 / 1000f;
    }

    public bool HandleAttackBasedBuff(BaseBuffData buff)
    {
        if (buff?.Ref == null || buff.Ref.para4 != 2 || buff.Ref.id < 1201001 || buff.Ref.id > 1203003) return false;
        BaseLiving source = buff.sourceLiving;
        BaseLiving target = buff.target;
        string name = buff.Ref.name;
        float strength = buff.Ref.para2 / 1000f;
        if (buff is BurnBuffData burn)
        {
            this.ApplyStatus(source, target, name, StatusKind.Burn, strength * (source != null ? source.GetAtt() : 0f),
                buff.buffTime, burn.oneInterval);
        }
        else if (buff is PoisonBuffData poison)
        {
            this.ApplyStatus(source, target, name, StatusKind.Poison, strength * (source != null ? source.GetAtt() : 0f),
                buff.buffTime, poison.oneInterval);
            this.ApplyStatus(source, target, name, StatusKind.ArmorBreak, poison.armorReduce, buff.buffTime);
            this.ApplyStatus(source, target, name, StatusKind.Wound, 1f - poison.healTakenMul, buff.buffTime);
        }
        else if (buff.type == EBuffType.MoveAndAttSpeed)
        {
            this.ApplyStatus(source, target, name, StatusKind.Slow, strength, buff.buffTime);
            this.ApplyStatus(source, target, name, StatusKind.AttackSlow, strength, buff.buffTime);
        }
        else
        {
            return false;
        }
        return true;
    }

    public bool IsBurning(BaseLiving target) => this.GetStatusStrength(target, StatusKind.Burn) > 0f;

    public bool HasAbnormalStatus(BaseLiving target)
    {
        if (target?.livingData == null || target.livingData.debuffImmune > 0) return false;
        foreach (Status status in this.statuses)
            if (status.Target == target && this.IsCurrentStatus(status)) return true;
        return false;
    }

    public float HealingMultiplier(BaseLiving target) => 1f - this.GetStatusStrength(target, StatusKind.Wound);

    private float GetStatusStrength(BaseLiving target, StatusKind kind)
    {
        if (target?.livingData == null || target.livingData.debuffImmune > 0) return 0f;
        foreach (Status status in this.statuses)
            if (status.Target == target && status.Kind == kind && this.IsCurrentStatus(status)) return status.Strength;
        return 0f;
    }

    private bool IsCurrentStatus(Status status) => status.Target != null && status.Target.livingData == status.Data
        && Alive(status.Source) && status.Source.livingData == status.SourceData && status.Until > this.time;
}
