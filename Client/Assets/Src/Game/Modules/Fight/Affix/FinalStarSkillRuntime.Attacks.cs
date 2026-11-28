using System.Collections.Generic;
using UnityEngine;

public sealed partial class FinalStarSkillRuntime
{
    private sealed class Projectile
    {
        public Cast Cast;
        public Vector3 Origin, End, Previous;
        public Vector3 VisualOffset;
        public GameObject Visual;
        public LineRenderer Warning;
        public float Age, Duration;
        public int Ordinal, Pierced;
        public bool Stone;
        public readonly HashSet<LivingData> Hit = new HashSet<LivingData>();
    }

    private enum ZoneKind { Frost, Burn, Heal }

    private sealed class Zone
    {
        public Cast Cast;
        public Vector3 Center;
        public ZoneKind Kind;
        public float Next, End;
        public LineRenderer Outline;
    }

    private readonly List<Projectile> projectiles = new List<Projectile>();
    private readonly Stack<Projectile> projectilePool = new Stack<Projectile>();
    private readonly List<Zone> zones = new List<Zone>();
    private readonly Dictionary<LivingData, (int second, float amount)> healStamps =
        new Dictionary<LivingData, (int second, float amount)>();
    private Material ringMaterial;

    private LineRenderer ShowRing(Vector3 center, float radius, Color color)
    {
        Transform parent = this.map.enemyData?.sceneContainer?.transform;
        if (parent == null) return null;
        if (this.ringMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            this.ringMaterial = new Material(shader);
        }
        var effect = new GameObject("FinalStarRange");
        effect.transform.SetParent(parent, false);
        effect.transform.position = center + Vector3.back * .03f;
        var renderer = effect.AddComponent<LineRenderer>();
        renderer.sharedMaterial = this.ringMaterial;
        renderer.useWorldSpace = false;
        renderer.loop = true;
        renderer.startWidth = renderer.endWidth = .025f;
        renderer.startColor = renderer.endColor = color;
        renderer.sortingOrder = 5;
        const int points = 36;
        renderer.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float radians = i * (Mathf.PI * 2f / points);
            renderer.SetPosition(i, new Vector3(Mathf.Cos(radians) * radius, Mathf.Sin(radians) * radius));
        }
        return renderer;
    }

    private static void HideRing(LineRenderer renderer)
    {
        if (renderer == null) return;
        renderer.enabled = false;
        Object.Destroy(renderer.gameObject);
    }

    private void Release(Cast cast, int ordinal)
    {
        switch (cast.Spec.Shape)
        {
            case FinalStarSkillShape.Arrow:
            case FinalStarSkillShape.Fan:
                this.ReleaseArrows(cast, ordinal);
                return;
            case FinalStarSkillShape.Artillery:
                this.Launch(cast, cast.Forward, ordinal, true);
                return;
            case FinalStarSkillShape.Bulwark:
                cast.GuardUntil = this.time + cast.Spec.Duration;
                this.Heal(cast, cast.Unit, cast.Unit.LifeData.maxHP * .1f);
                if (cast.Unit is BaseMonster monster) monster.SetFinalSkillBulwark(true);
                return;
            case FinalStarSkillShape.SakuraMark:
                this.ApplySakura(cast);
                return;
            default:
                this.HitArea(cast);
                return;
        }
    }

    private void HitArea(Cast cast)
    {
        bool skySword = cast.Spec.Shape == FinalStarSkillShape.SkySword;
        Vector3 center = skySword || cast.Spec.Type == 1006 ? cast.Impact : cast.Unit.transform.position;
        this.Gather(cast, center, cast.Forward, skySword ? FinalStarSkillShape.Circle : cast.Spec.Shape,
            cast.Spec.Range, cast.Spec.Width, cast.Spec.Cap);
        for (int i = 0; i < this.targets.Count; i++)
        {
            BaseLiving target = this.targets[i];
            float ratio = cast.Spec.Shape == FinalStarSkillShape.Line && i > 0 && cast.Spec.Splash > 0f
                ? cast.Spec.Splash : cast.Spec.Damage;
            float actual = this.Damage(cast, target, ratio);
            switch (cast.Spec.Type)
            {
                case 1019:
                    this.ApplyStatus(cast, target, StatusKind.Stun, 1f, .3f, immunity: 2f);
                    break;
                case 1020:
                    this.ApplyStatus(cast, target, StatusKind.ArmorBreak,
                        Mathf.Max(1, Mathf.RoundToInt(FightValMgr.GetArmorValue(target.livingData) * .2f)), 3f);
                    break;
                case 1024:
                    float healing = Mathf.Min(actual * .15f, cast.Unit.LifeData.maxHP * .04f - cast.Healed);
                    cast.Healed += healing;
                    this.Heal(cast, cast.Unit, healing);
                    break;
                case 1026:
                    this.ApplyStatus(cast, target, StatusKind.Weakness, .15f, 3f);
                    break;
            }
        }
        if (cast.Spec.Type == 1006) this.AddZone(cast, center, ZoneKind.Frost);
    }

    private float Damage(Cast cast, BaseLiving target, float ratio)
    {
        if (!IsBound(cast) || !IsEnemy(cast.Unit, target) || ratio <= 0f) return 0f;
        HurtData damage = FightValMgr.GetHurt(cast.Data, target.livingData);
        if (damage.isCritical && damage.formulaParams != null)
            damage.hurtVal /= Mathf.Max(.001f, damage.formulaParams.criticalMultiple / 1000f);
        damage.isCritical = false;
        damage.isSecondary = true;
        damage.sourceLiving = cast.Unit;
        damage.floatType = EFloatType.Default;
        damage.hurtVal *= ratio;
        damage.battleLogCause = "三星专属：" + cast.Spec.Name;
        float before = target.LifeData.currHP;
        cast.Unit.DealDamageTo(target, damage);
        return Mathf.Max(0f, before - Mathf.Max(0f, target.LifeData.currHP));
    }

    private void Heal(Cast cast, BaseLiving target, float amount)
    {
        if (!Alive(target) || amount <= 0f) return;
        HurtData heal = HurtData.Create(-amount, cast.Unit, EFloatType.JiaXue);
        heal.isSecondary = true;
        heal.battleLogCause = cast.Spec.Name;
        target.ChangeHp(heal);
    }

    private Vector3 GetChargeEnd(Cast cast)
    {
        float distance = Mathf.Min(cast.Spec.Range, Flat(cast.Impact - cast.Origin).magnitude);
        foreach (BaseLiving enemy in this.Opponents(cast.Unit))
        {
            if (!IsEnemy(cast.Unit, enemy)) continue;
            Vector3 offset = Flat(enemy.transform.position - cast.Origin);
            float along = Vector3.Dot(offset, cast.Forward);
            if (along > 0f && (offset - cast.Forward * along).sqrMagnitude < .36f)
                distance = Mathf.Min(distance, Mathf.Max(0f, along - .42f));
        }
        return cast.Origin + cast.Forward * distance;
    }

    private void AdvanceCharge(Cast cast, float elapsed)
    {
        if (elapsed < cast.Spec.Windup) return;
        float progress = Mathf.Clamp01((elapsed - cast.Spec.Windup) / cast.Spec.Duration);
        cast.Unit.transform.position = Vector3.Lerp(cast.Origin, cast.ChargeEnd, progress);
        cast.Unit.OnChangeOrder();
        this.Gather(cast, cast.Unit.transform.position, cast.Forward, FinalStarSkillShape.Circle, .55f, 0f, int.MaxValue);
        foreach (BaseLiving target in this.targets)
        {
            if (cast.Contacted.Count >= cast.Spec.Cap) break;
            if (!cast.Contacted.Add(target.livingData)) continue;
            float ratio = cast.Spec.Type == 1025 && !IsIsolated(target, this.Opponents(cast.Unit)) ? .85f : cast.Spec.Damage;
            this.Damage(cast, target, ratio);
            if (!Alive(target) || target.livingData.debuffImmune > 0) continue;
            if (cast.Spec.Type == 1007)
            {
                target.transform.position += cast.Forward * .35f;
                target.OnChangeOrder();
            }
            else
                this.ApplyStatus(cast, target, StatusKind.Bleed, cast.Unit.GetAtt() * .015f, 3f, .25f);
        }
        if (progress >= 1f) this.EndCast(cast, true);
    }

    private bool ValidTarget(Cast cast) =>
        IsEnemy(cast.Unit, cast.Target) && cast.Target.livingData == cast.TargetData;

    private void AdvanceHook(Cast cast, float elapsed)
    {
        if (elapsed < 1f) return;
        if (cast.Released == 0)
        {
            cast.Released = 1;
            if (this.ValidTarget(cast) && !cast.Target.livingData.IsInvincible()
                && Flat(cast.Target.transform.position - cast.Impact).sqrMagnitude <= .55f * .55f
                && Flat(cast.Target.transform.position - cast.Origin).sqrMagnitude <= cast.Spec.Range * cast.Spec.Range)
            {
                this.Damage(cast, cast.Target, cast.Spec.Damage);
                if (Alive(cast.Target) && cast.Target.livingData.debuffImmune <= 0)
                {
                    cast.HookLanded = true;
                    cast.HookStart = cast.Target.transform.position;
                    Vector3 offset = Flat(cast.Origin - cast.HookStart);
                    cast.HookEnd = cast.HookStart + offset.normalized * Mathf.Min(1.2f, Mathf.Max(0f, offset.magnitude - .6f));
                    this.ApplyStatus(cast, cast.Target, StatusKind.Slow, .25f, 1.5f);
                    this.ApplyStatus(cast, cast.Target, StatusKind.Stun, 1f, .5f);
                }
            }
        }
        if (cast.HookLanded && this.ValidTarget(cast) && cast.Released == 1)
        {
            float progress = Mathf.SmoothStep(0f, 1f, (elapsed - 1f) / .5f);
            cast.Target.transform.position = Vector3.Lerp(cast.HookStart, cast.HookEnd, progress);
            cast.Target.OnChangeOrder();
            if (elapsed >= 1.5f) cast.Released = 2;
        }
        if (elapsed >= 1.7f) this.EndCast(cast, true);
    }

    private void ReleaseArrows(Cast cast, int ordinal)
    {
        if (cast.Spec.Type == 1023 && !this.ValidTarget(cast))
        {
            cast.Target = this.SelectTarget(cast, false);
            cast.TargetData = cast.Target != null ? cast.Target.livingData : null;
        }
        if (!this.ValidTarget(cast)) return;
        Vector3 direction = Flat(cast.Target.transform.position - cast.Unit.transform.position).normalized;
        if (direction == Vector3.zero) direction = cast.Forward;
        if (cast.Spec.Shape == FinalStarSkillShape.Fan)
        {
            for (int arrow = 0; arrow < 5; arrow++)
                this.Launch(cast, Quaternion.Euler(0f, 0f, -35f + arrow * 17.5f) * direction, arrow, false);
        }
        else
        {
            this.Launch(cast, direction, ordinal, false);
        }
    }

    private void Launch(Cast cast, Vector3 direction, int ordinal, bool stone)
    {
        Projectile projectile = this.projectilePool.Count > 0 ? this.projectilePool.Pop() : new Projectile();
        projectile.Cast = cast;
        projectile.Previous = projectile.Origin = cast.Unit.transform.position;
        projectile.End = stone ? cast.Impact : projectile.Origin + direction * cast.Spec.Range;
        projectile.Stone = stone;
        projectile.Ordinal = ordinal;
        projectile.Duration = stone ? .8f : cast.Spec.Range / FinalStarSkillCatalog.ProjectileSpeed(cast.Spec.Type);
        if (stone)
        {
            projectile.Warning = cast.Warning;
            cast.Warning = null;
        }
        projectile.Age = 0f;
        projectile.Pierced = 0;
        string key = stone ? "Prefab/Fight/FlyOrb/paodan" : "Prefab/Fight/FlyOrb/arrow";
        projectile.Visual = FightPoolMgr.Instance.Spawn(FightPoolMgr.MakeKey(key, "FinalStarVisual"), key,
            this.map.enemyData?.sceneContainer?.transform, FightPoolCategory.Bullet);
        projectile.VisualOffset = cast.Unit.GetAttPos() - projectile.Origin;
        if (projectile.Visual != null)
        {
            projectile.Visual.transform.position = projectile.Origin + projectile.VisualOffset;
            if (!stone) projectile.Visual.transform.rotation =
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }
        this.projectiles.Add(projectile);
    }

    private void AdvanceProjectiles(float delta)
    {
        for (int i = this.projectiles.Count - 1; i >= 0; i--)
        {
            Projectile projectile = this.projectiles[i];
            Cast cast = projectile.Cast;
            if (!IsBound(cast))
            {
                this.ReturnProjectile(i);
                continue;
            }
            projectile.Age += delta;
            float progress = Mathf.Clamp01(projectile.Age / projectile.Duration);
            Vector3 current = Vector3.Lerp(projectile.Origin, projectile.End, progress);
            if (projectile.Visual != null)
            {
                Vector3 offset = projectile.VisualOffset * (projectile.Stone ? 1f - progress : 1f);
                if (projectile.Stone) offset += Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 1.2f);
                projectile.Visual.transform.position = current + offset;
            }
            if (!projectile.Stone) this.CheckArrowHits(projectile, current);
            projectile.Previous = current;
            int pierceLimit = cast.Spec.Type == 1021 ? int.MaxValue : cast.Spec.Type == 1003 ? 3 : 1;
            if (projectile.Age < projectile.Duration && projectile.Pierced < pierceLimit) continue;
            if (projectile.Stone)
            {
                this.Gather(cast, projectile.End, Vector3.right, FinalStarSkillShape.Circle, cast.Spec.Width, 0f, cast.Spec.Cap);
                foreach (BaseLiving victim in this.targets) this.Damage(cast, victim, cast.Spec.Damage);
                this.AddZone(cast, projectile.End, ZoneKind.Burn);
            }
            this.ReturnProjectile(i);
        }
    }

    private void CheckArrowHits(Projectile projectile, Vector3 current)
    {
        Cast cast = projectile.Cast;
        Vector3 segment = Flat(current - projectile.Previous);
        float length = segment.magnitude;
        if (length <= .00001f) return;
        this.Gather(cast, projectile.Previous, segment / length, FinalStarSkillShape.Line, length,
            cast.Spec.Type == 1022 ? .32f : cast.Spec.Width, int.MaxValue);
        foreach (BaseLiving target in this.targets)
        {
            if (!projectile.Hit.Add(target.livingData)) continue;
            projectile.Pierced++;
            if (cast.Spec.Type == 1022)
            {
                cast.FanHits.TryGetValue(target.livingData, out int count);
                if (count >= 2) break;
                cast.FanHits[target.livingData] = count + 1;
            }
            float ratio = cast.Spec.Damage;
            if (cast.Spec.Type == 1003 && projectile.Pierced > 1) ratio *= projectile.Pierced == 2 ? .65f : .4f;
            this.Damage(cast, target, ratio);
            if (cast.Spec.Type == 1021) this.ApplyStatus(cast, target, StatusKind.Slow, .2f, 1.5f);
            if (cast.Spec.Type == 1023 && projectile.Ordinal == 5)
                this.ApplyStatus(cast, target, StatusKind.Poison, cast.Unit.GetAtt() * .06f, 3f, 1f);
            if (cast.Spec.Type != 1021 && (cast.Spec.Type != 1003 || projectile.Pierced >= 3)) break;
        }
    }

    private void ReturnProjectile(int index)
    {
        Projectile projectile = this.projectiles[index];
        this.projectiles.RemoveAt(index);
        if (projectile.Visual != null) FightPoolMgr.Instance.Despawn(projectile.Visual);
        projectile.Visual = null;
        HideRing(projectile.Warning);
        projectile.Warning = null;
        projectile.Hit.Clear();
        projectile.Cast = null;
        this.projectilePool.Push(projectile);
    }

    private void AddZone(Cast cast, Vector3 center, ZoneKind kind)
    {
        Color color = kind == ZoneKind.Heal ? new Color(.54f, .8f, .55f, .62f)
            : kind == ZoneKind.Frost ? new Color(.6f, .78f, .9f, .62f) : new Color(.88f, .45f, .24f, .55f);
        float radius = kind == ZoneKind.Burn ? cast.Spec.Width : cast.Spec.Range;
        this.zones.Add(new Zone
        {
            Cast = cast, Center = center, Kind = kind, Next = this.time + 1f, End = this.time + 3f,
            Outline = this.ShowRing(center, radius, color)
        });
    }

    private void RemoveZone(int index)
    {
        HideRing(this.zones[index].Outline);
        this.zones.RemoveAt(index);
    }

    private void AdvanceZones()
    {
        for (int i = this.zones.Count - 1; i >= 0; i--)
        {
            Zone zone = this.zones[i];
            Cast cast = zone.Cast;
            if (!IsBound(cast))
            {
                this.RemoveZone(i);
                continue;
            }
            float radius = zone.Kind == ZoneKind.Burn ? cast.Spec.Width : cast.Spec.Range;
            if (zone.Kind == ZoneKind.Frost)
            {
                this.Gather(cast, zone.Center, Vector3.right, FinalStarSkillShape.Circle, radius, 0f, cast.Spec.Cap);
                foreach (BaseLiving victim in this.targets)
                    this.ApplyStatus(cast, victim, StatusKind.Slow, .3f, .5f);
            }
            while (zone.Next <= this.time + .0001f && zone.Next <= zone.End + .0001f)
            {
                int second = Mathf.FloorToInt(zone.Next + .0001f);
                zone.Next += 1f;
                bool healing = zone.Kind == ZoneKind.Heal;
                this.Gather(cast, zone.Center, Vector3.right, FinalStarSkillShape.Circle, radius, 0f, cast.Spec.Cap, healing);
                foreach (BaseLiving target in this.targets)
                {
                    if (!healing)
                    {
                        this.Damage(cast, target, zone.Kind == ZoneKind.Frost ? .15f : .1f);
                        continue;
                    }
                    float amount = cast.Unit.GetAtt() * .2f;
                    this.healStamps.TryGetValue(target.livingData, out var stamp);
                    float already = stamp.second == second ? stamp.amount : 0f;
                    this.healStamps[target.livingData] = (second, Mathf.Max(already, amount));
                    this.Heal(cast, target, amount - already);
                }
            }
            if (this.time >= zone.End) this.RemoveZone(i);
        }
    }
}
