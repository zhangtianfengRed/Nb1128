using System.Collections.Generic;
using UnityEngine;

/// <summary>Battle-clock casts, projectiles and defensive effects for the final squad star.</summary>
public sealed partial class FinalStarSkillRuntime
{
    private sealed class Cast
    {
        public BaseLiving Unit;
        public SoliderData Data;
        public FinalStarSkillSpec Spec;
        public BaseLiving Target;
        public LivingData TargetData;
        public Vector3 Origin, Impact, Forward, ChargeEnd, HookStart, HookEnd;
        public float Started = -1f, Ready, GuardUntil, Healed;
        public int Released;
        public bool HookLanded;
        public LineRenderer Warning;
        public readonly HashSet<LivingData> Contacted = new HashSet<LivingData>();
        public readonly Dictionary<LivingData, int> FanHits = new Dictionary<LivingData, int>();
    }

    private readonly Dictionary<BaseLiving, Cast> casts = new Dictionary<BaseLiving, Cast>();
    private readonly List<Cast> snapshot = new List<Cast>();
    private readonly List<BaseLiving> targets = new List<BaseLiving>();
    private MapData map;
    private float time;

    public void StartRound(MapData data)
    {
        this.Reset();
        this.BattleRoundSerial++;
        this.map = data;
    }

    public void Reset()
    {
        foreach (Cast cast in this.casts.Values)
        {
            this.EndCast(cast);
            if (cast.Spec.Shape == FinalStarSkillShape.Bulwark) ClearBulwark(cast);
        }
        this.casts.Clear();
        this.snapshot.Clear();
        this.targets.Clear();
        this.ClearEffects();
        this.map = null;
        this.time = 0f;
    }

    public bool IsCasting(BaseLiving unit)
    {
        return this.casts.TryGetValue(unit, out Cast cast) && cast.Started >= 0f && IsBound(cast);
    }

    public void Advance(float delta)
    {
        if (this.map == null || delta <= 0f) return;
        this.time += delta;
        this.AdvanceEffects();
        this.BindRoster(this.map.livingsA);
        this.BindRoster(this.map.livingsB);
        this.snapshot.Clear();
        this.snapshot.AddRange(this.casts.Values);
        foreach (Cast cast in this.snapshot)
        {
            if (!IsBound(cast))
            {
                this.EndCast(cast);
                this.casts.Remove(cast.Unit);
                continue;
            }
            this.AdvanceCast(cast);
        }
        this.AdvanceProjectiles(delta);
        this.AdvanceZones();
    }

    private void BindRoster(List<BaseLiving> units)
    {
        foreach (BaseLiving unit in units)
        {
            if (!Alive(unit) || !(unit.livingData is SoliderData data) || !FinalStarSkillCatalog.Supports(data)) continue;
            if (this.casts.TryGetValue(unit, out Cast old))
            {
                if (old.Data == data) continue;
                this.EndCast(old);
            }
            FinalStarSkillSpec spec = FinalStarSkillCatalog.Get(data.Ref.soliderType);
            this.casts[unit] = new Cast
            {
                Unit = unit, Data = data, Spec = spec,
                Ready = this.time + (data.FusionSkillPending ? 0f : spec.Cooldown)
            };
        }
    }

    private static bool Alive(BaseLiving unit) =>
        unit != null && unit.isActiveAndEnabled && unit.State != EFightRoleState.Die
        && unit.livingData != null && unit.LifeData.currHP > 0f;

    private static bool IsBound(Cast cast) => Alive(cast.Unit) && cast.Unit.livingData == cast.Data;

    private static bool IsEnemy(BaseLiving source, BaseLiving target) =>
        Alive(target) && target.Camp != source.Camp && target.livingData.livingType != ELivingType.Camp
        && target.IsCanBeAtt();

    private List<BaseLiving> Opponents(BaseLiving unit) => unit.Camp == ERoleCamp.A ? this.map.livingsB : this.map.livingsA;
    private List<BaseLiving> Allies(BaseLiving unit) => unit.Camp == ERoleCamp.A ? this.map.livingsA : this.map.livingsB;

    private static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, direction.y, 0f);

    private static Vector3 Facing(BaseLiving unit) => unit.Camp == ERoleCamp.A ? Vector3.right : Vector3.left;

    private BaseLiving SelectTarget(Cast cast, bool ignoreRange)
    {
        float range = cast.Spec.Shape == FinalStarSkillShape.SkySword ? cast.Spec.Width : cast.Spec.Range;
        if (cast.Spec.Type == 1006) range = Mathf.Max(3.5f, cast.Unit.GetAttRange());
        BaseLiving best = null;
        float bestScore = float.PositiveInfinity;
        List<BaseLiving> enemies = this.Opponents(cast.Unit);
        foreach (BaseLiving enemy in enemies)
        {
            if (!IsEnemy(cast.Unit, enemy)) continue;
            Vector3 offset = Flat(enemy.transform.position - cast.Unit.transform.position);
            float score = offset.sqrMagnitude;
            if (!ignoreRange && score > range * range) continue;
            if (!ignoreRange && cast.Spec.Shape == FinalStarSkillShape.IronHook && Vector3.Dot(offset, Facing(cast.Unit)) < 0f) continue;
            if (cast.Spec.Type == 1021) score = enemy.LifeData.currHP / enemy.LifeData.maxHP * 100f + score * .001f;
            if (cast.Spec.Type == 1010 && enemy.livingData.attType == EAttackType.Remote) score -= 1000f;
            if (cast.Spec.Type == 1025 && IsIsolated(enemy, enemies)) score -= 1000f;
            if (cast.Spec.Type == 1026)
            {
                foreach (BaseLiving other in enemies)
                    if (other != enemy && IsEnemy(cast.Unit, other)
                        && Flat(other.transform.position - enemy.transform.position).sqrMagnitude <= 1f) score -= 100f;
            }
            if (score >= bestScore) continue;
            best = enemy;
            bestScore = score;
        }
        return best;
    }

    private static bool IsIsolated(BaseLiving target, List<BaseLiving> roster)
    {
        foreach (BaseLiving peer in roster)
        {
            if (peer != target && Alive(peer)
                && Flat(peer.transform.position - target.transform.position).sqrMagnitude < .81f) return false;
        }
        return true;
    }

    private void Gather(Cast cast, Vector3 origin, Vector3 direction, FinalStarSkillShape shape,
        float range, float width, int cap, bool friendly = false)
    {
        this.targets.Clear();
        foreach (BaseLiving unit in friendly ? this.Allies(cast.Unit) : this.Opponents(cast.Unit))
        {
            if (friendly ? !Alive(unit) || unit is BaseHome : !IsEnemy(cast.Unit, unit)) continue;
            if (!FinalStarSkillCatalog.InShape(Flat(unit.transform.position - origin), direction, shape, range, width)) continue;
            float score = friendly ? unit.LifeData.currHP / unit.LifeData.maxHP
                : Flat(unit.transform.position - origin).sqrMagnitude;
            int index = 0;
            while (index < this.targets.Count)
            {
                BaseLiving next = this.targets[index];
                float nextScore = friendly ? next.LifeData.currHP / next.LifeData.maxHP
                    : Flat(next.transform.position - origin).sqrMagnitude;
                if (score < nextScore) break;
                index++;
            }
            if (index >= cap) continue;
            this.targets.Insert(index, unit);
            if (this.targets.Count > cap) this.targets.RemoveAt(cap);
        }
    }

    private void AdvanceCast(Cast cast)
    {
        if (cast.Data.IsControlDisabled())
        {
            if (cast.Started >= 0f) this.EndCast(cast, true);
            return;
        }
        if (cast.Started >= 0f)
        {
            this.ReleaseScheduled(cast);
            return;
        }
        if (cast.Ready > this.time || cast.Data.lockTargetBySkill
            || (cast.Unit is Solider assassin && assassin.IsShadowOpening)) return;
        switch (cast.Spec.Shape)
        {
            case FinalStarSkillShape.Shield:
                this.ApplyShield(cast.Unit, cast.Unit.LifeData.maxHP * .25f, cast.Spec.Duration);
                this.RecordCast(cast);
                return;
            case FinalStarSkillShape.Guard:
                cast.GuardUntil = this.time + cast.Spec.Duration;
                this.RecordCast(cast);
                return;
            case FinalStarSkillShape.Heal:
                this.AddZone(cast, cast.Unit.transform.position, ZoneKind.Heal);
                this.RecordCast(cast);
                return;
        }
        cast.Target = this.SelectTarget(cast, cast.Data.FusionSkillPending);
        if (cast.Target == null) return;
        if (cast.Spec.Shape == FinalStarSkillShape.Bulwark && !cast.Data.FusionSkillPending)
        {
            this.Gather(cast, cast.Unit.transform.position, Facing(cast.Unit), FinalStarSkillShape.Circle, 1.4f, 0f, 2);
            if (this.targets.Count < 2) return;
        }
        cast.Origin = cast.Unit.transform.position;
        cast.Impact = cast.Target.transform.position;
        cast.TargetData = cast.Target.livingData;
        cast.Forward = Flat(cast.Impact - cast.Origin).normalized;
        if (cast.Forward == Vector3.zero) cast.Forward = Facing(cast.Unit);
        cast.Started = this.time;
        cast.Released = 0;
        cast.Healed = 0f;
        cast.HookLanded = false;
        cast.Contacted.Clear();
        cast.FanHits.Clear();
        cast.Unit.SetState(EFightRoleState.Wait);
        cast.Data.lockTargetBySkill = true;
        if (cast.Unit is BaseMonster monster) monster.PlayFinalSkillAnimation(cast.Forward);
        if (cast.Spec.Shape == FinalStarSkillShape.SkySword || cast.Spec.Shape == FinalStarSkillShape.Artillery)
        {
            float radius = cast.Spec.Shape == FinalStarSkillShape.Artillery ? cast.Spec.Width : cast.Spec.Range;
            cast.Warning = this.ShowRing(cast.Impact, radius, new Color(.89f, .46f, .26f, .8f));
        }
        if (cast.Spec.Shape == FinalStarSkillShape.Charge) cast.ChargeEnd = this.GetChargeEnd(cast);
        this.RecordCast(cast);
    }

    private void RecordCast(Cast cast)
    {
        cast.Data.FusionSkillPending = false;
        cast.Ready = this.time + cast.Spec.Cooldown;
    }

    private void EndCast(Cast cast, bool cooldown = false)
    {
        if (cast.Started < 0f) return;
        HideRing(cast.Warning);
        cast.Warning = null;
        cast.Started = -1f;
        if (cooldown) cast.Ready = this.time + cast.Spec.Cooldown;
        if (cast.Unit == null || cast.Unit.livingData != cast.Data) return;
        cast.Data.lockTargetBySkill = false;
        if (!IsBound(cast)) return;
        cast.Unit.SetState(EFightRoleState.Wait);
        cast.Unit.OnChangeAnim(RoleActionType.idle);
        cast.Unit.SetTarget(IsEnemy(cast.Unit, cast.Target) ? cast.Target : null);
    }

    private void ReleaseScheduled(Cast cast)
    {
        float elapsed = this.time - cast.Started;
        if (cast.Spec.Shape == FinalStarSkillShape.Charge)
        {
            this.AdvanceCharge(cast, elapsed);
            return;
        }
        if (cast.Spec.Shape == FinalStarSkillShape.IronHook)
        {
            this.AdvanceHook(cast, elapsed);
            return;
        }
        while (cast.Released < cast.Spec.Hits && elapsed + .0001f >= cast.Spec.ReleaseAt(cast.Released))
        {
            int ordinal = cast.Released++;
            this.Release(cast, ordinal);
        }
        if (elapsed >= cast.Spec.ReleaseAt(cast.Spec.Hits - 1) + .2f) this.EndCast(cast, true);
    }
}
