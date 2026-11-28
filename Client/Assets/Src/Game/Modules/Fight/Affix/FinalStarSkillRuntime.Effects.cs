using System.Collections.Generic;
using UnityEngine;

public sealed partial class FinalStarSkillRuntime
{
    private sealed class Shield
    {
        public LivingData Data;
        public float Amount, Until;
    }

    private enum StatusKind { Slow = 1, Wound, ArmorBreak, Weakness, Poison, Burn, Bleed, Stun, AttackSlow }

    private sealed class Status
    {
        public BaseLiving Source;
        public LivingData SourceData;
        public string Label;
        public BaseLiving Target;
        public LivingData Data;
        public StatusKind Kind;
        public float Strength, Until, Next, Interval;
    }

    private sealed class Mark
    {
        public Cast Cast;
        public BaseLiving Target;
        public LivingData Data;
        public int Petals;
        public float Until;
        public readonly HashSet<int> Attacks = new HashSet<int>();
    }

    private readonly Dictionary<BaseLiving, Shield> shields = new Dictionary<BaseLiving, Shield>();
    private readonly List<BaseLiving> expiredShields = new List<BaseLiving>();
    private readonly List<Status> statuses = new List<Status>();
    private readonly List<Mark> marks = new List<Mark>();
    private readonly Dictionary<LivingData, float> stunProtection = new Dictionary<LivingData, float>();

    public void ApplyShield(BaseLiving target, float amount, float durationSeconds)
    {
        if (this.map == null || !Alive(target) || target is BaseHome || amount <= 0f || durationSeconds <= 0f) return;
        if (this.shields.TryGetValue(target, out Shield existing) && existing.Data == target.livingData
            && existing.Until > this.time && existing.Amount > amount) return;
        this.shields[target] = new Shield { Data = target.livingData, Amount = amount, Until = this.time + durationSeconds };
        target.SetFinalSkillShieldBar(amount);
    }

    public float GetShield(BaseLiving target)
    {
        return target != null && this.shields.TryGetValue(target, out Shield shield)
            && shield.Data == target.livingData && shield.Until > this.time ? shield.Amount : 0f;
    }

    public float LimitDamage(BaseLiving target, HurtData hit, float amount)
    {
        if (this.map == null || amount <= 0f || target is BaseHome) return amount;
        BaseLiving source = hit.sourceLiving;
        float reduction = 0f;
        if (hit.hurtType != EHurtType.TrueIgnoreAvoid)
        {
            foreach (Cast cast in this.casts.Values)
            {
                if (!IsBound(cast)) continue;
                if (cast.Unit == target && cast.Spec.Shape == FinalStarSkillShape.Charge && cast.Started >= 0f)
                    reduction = Mathf.Max(reduction, .2f);
                if (cast.GuardUntil <= this.time) continue;
                if (cast.Spec.Shape == FinalStarSkillShape.Bulwark && cast.Unit == target)
                    reduction = Mathf.Max(reduction, .2f);
                if (cast.Spec.Shape == FinalStarSkillShape.Guard && this.ProtectedByGuard(cast, target))
                    reduction = Mathf.Max(reduction, .15f);
            }
            amount *= 1f - reduction;
        }
        if (source != null && source != target)
        {
            amount *= 1f - this.GetStatusStrength(source, StatusKind.Weakness);

            foreach (Mark mark in this.marks)
            {
                if (!this.ValidMark(mark)) continue;
                if (mark.Target == source && mark.Cast.Unit == target && hit.hurtType != EHurtType.TrueIgnoreAvoid)
                    amount *= .88f;
                if (mark.Cast.Unit != source || mark.Target != target || !hit.isBasicAttack || hit.isSecondary) continue;
                int serial = hit.attackSerial > 0 ? hit.attackSerial : source.AttackSerial;
                if (serial <= 0 || !mark.Attacks.Add(serial)) continue;
                mark.Petals--;
                amount *= 1.2f;
            }
        }
        float absorbed = Mathf.Min(amount, this.GetShield(target));
        if (absorbed > 0f)
        {
            Shield shield = this.shields[target];
            shield.Amount -= absorbed;
            target.SetFinalSkillShieldBar(shield.Amount);
            if (shield.Amount <= 0f) this.shields.Remove(target);
        }
        return Mathf.Max(0f, amount - absorbed);
    }

    private bool ProtectedByGuard(Cast cast, BaseLiving target)
    {
        if (target.Camp != cast.Unit.Camp) return false;
        if (target == cast.Unit) return true;
        Vector3 center = cast.Unit.transform.position;
        float range = cast.Spec.Range * cast.Spec.Range;
        float distance = Flat(target.transform.position - center).sqrMagnitude;
        if (distance > range) return false;
        int closer = 0;
        foreach (BaseLiving other in this.Allies(cast.Unit))
        {
            if (other == cast.Unit || other == target || other is BaseHome || !Alive(other)) continue;
            float otherDistance = Flat(other.transform.position - center).sqrMagnitude;
            if (otherDistance < distance || (Mathf.Approximately(otherDistance, distance)
                && other.GetInstanceID() < target.GetInstanceID())) closer++;
            if (closer >= cast.Spec.Cap - 1) return false;
        }
        return true;
    }

    private void ApplySakura(Cast cast)
    {
        this.Gather(cast, cast.Unit.transform.position, cast.Forward, FinalStarSkillShape.Circle, cast.Spec.Range, 0f, cast.Spec.Cap);
        foreach (BaseLiving enemy in this.targets)
        {
            Mark mark = null;
            foreach (Mark previous in this.marks)
                if (previous.Cast == cast && previous.Target == enemy)
                {
                    mark = previous;
                    break;
                }
            if (mark == null)
            {
                mark = new Mark { Cast = cast, Target = enemy };
                this.marks.Add(mark);
            }
            mark.Data = enemy.livingData;
            mark.Until = this.time + cast.Spec.Duration;
            mark.Petals = 4;
            mark.Attacks.Clear();
        }
    }

    private bool ValidMark(Mark mark) => mark.Until > this.time && mark.Petals > 0 && IsBound(mark.Cast)
        && Alive(mark.Target) && mark.Target.livingData == mark.Data;

    private bool ApplyStatus(Cast cast, BaseLiving target, StatusKind kind, float strength,
        float duration, float interval = 0f, float immunity = 0f) =>
        this.ApplyStatus(cast.Unit, target, cast.Spec.Name, kind, strength, duration, interval, immunity);

    private bool ApplyStatus(BaseLiving source, BaseLiving target, string label, StatusKind kind, float strength,
        float duration, float interval = 0f, float immunity = 0f)
    {
        if (this.map == null || strength <= 0f || duration <= 0f || !Alive(source)
            || !IsEnemy(source, target) || target.livingData.debuffImmune > 0) return false;
        LivingData data = target.livingData;
        if (immunity > 0f)
        {
            if (this.stunProtection.TryGetValue(data, out float protectedUntil) && protectedUntil > this.time) return false;
            this.stunProtection[data] = this.time + immunity;
        }
        foreach (Status status in this.statuses)
        {
            if (status.Data != data || status.Kind != kind) continue;
            if (this.IsCurrentStatus(status) && strength < status.Strength) return false;
            status.Until = this.time + duration;
            if (Mathf.Approximately(strength, status.Strength) && status.Source == source) return true;
            ChangeStatus(status, -1f);
            status.Strength = strength;
            status.Source = source;
            status.SourceData = source.livingData;
            status.Label = label;
            status.Interval = interval;
            ChangeStatus(status, 1f);
            return true;
        }
        Status added = new Status
        {
            Source = source, SourceData = source.livingData, Label = label, Target = target,
            Data = data, Kind = kind, Strength = strength,
            Until = this.time + duration, Next = this.time + interval, Interval = interval
        };
        this.statuses.Add(added);
        ChangeStatus(added, 1f);
        return true;
    }

    private static void ChangeStatus(Status status, float direction)
    {
        if (status.Target == null || status.Target.livingData != status.Data) return;
        switch (status.Kind)
        {
            case StatusKind.Slow:
                status.Data.OnChangeMoveSpeedPer(-status.Strength * direction);
                break;
            case StatusKind.AttackSlow:
                status.Data.OnChangeAttSpeedPer(-status.Strength * direction);
                status.Target.OnChangeAttSpeed();
                break;
            case StatusKind.ArmorBreak:
                status.Data.def -= Mathf.RoundToInt(status.Strength * direction);
                break;
            case StatusKind.Stun:
                status.Data.stunControl = Mathf.Max(0, status.Data.stunControl + (int)direction);
                break;
        }
    }

    private void AdvanceEffects()
    {
        this.expiredShields.Clear();
        foreach (var pair in this.shields)
            if (!Alive(pair.Key) || pair.Key.livingData != pair.Value.Data || pair.Value.Until <= this.time)
                this.expiredShields.Add(pair.Key);
        foreach (BaseLiving target in this.expiredShields)
        {
            if (target != null) target.SetFinalSkillShieldBar(0f);
            this.shields.Remove(target);
        }

        for (int i = this.marks.Count - 1; i >= 0; i--)
            if (!this.ValidMark(this.marks[i])) this.marks.RemoveAt(i);

        for (int i = this.statuses.Count - 1; i >= 0; i--)
        {
            Status status = this.statuses[i];
            if (Alive(status.Target) && status.Target.livingData == status.Data && status.Data.debuffImmune <= 0
                && Alive(status.Source) && status.Source.livingData == status.SourceData)
            {
                while (status.Interval > 0f && status.Next <= this.time + .0001f && status.Next <= status.Until + .0001f)
                {
                    status.Next += status.Interval;
                    if (!status.Target.IsCanBeAtt()) continue;
                    HurtData damage = HurtData.Create(status.Strength, status.Source);
                    damage.isSecondary = true;
                    damage.buffHpLogBuffName = status.Label;
                    status.Source.DealDamageTo(status.Target, damage);
                    if (!Alive(status.Target)) break;
                }
                if (status.Until > this.time && Alive(status.Target)) continue;
            }
            ChangeStatus(status, -1f);
            this.statuses.RemoveAt(i);
        }
        foreach (Cast cast in this.casts.Values)
            if (cast.Spec.Shape == FinalStarSkillShape.Bulwark && cast.GuardUntil > 0f
                && (!IsBound(cast) || cast.GuardUntil <= this.time))
            {
                ClearBulwark(cast);
            }
    }

    private static void ClearBulwark(Cast cast)
    {
        if (cast.Unit is BaseMonster monster && cast.Unit.livingData == cast.Data)
            monster.SetFinalSkillBulwark(false);
        cast.GuardUntil = 0f;
    }

    private void ClearEffects()
    {
        foreach (Status status in this.statuses) ChangeStatus(status, -1f);
        this.statuses.Clear();
        foreach (BaseLiving target in this.shields.Keys)
            if (target != null) target.SetFinalSkillShieldBar(0f);
        this.shields.Clear();
        this.expiredShields.Clear();
        this.stunProtection.Clear();
        this.marks.Clear();
        this.normalStatusHits.Clear();
        this.healStamps.Clear();
        for (int i = this.zones.Count - 1; i >= 0; i--) this.RemoveZone(i);
        for (int i = this.projectiles.Count - 1; i >= 0; i--) this.ReturnProjectile(i);
        if (this.ringMaterial != null) UnityEngine.Object.Destroy(this.ringMaterial);
        this.ringMaterial = null;
    }
}
