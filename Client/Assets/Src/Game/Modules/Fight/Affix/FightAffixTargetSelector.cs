using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 词缀目标筛选。
/// </summary>
public class FightAffixTargetSelector
{
    public void SelectTargets(AffixRef affix, FightAffixEventContext ctx, List<BaseLiving> outTargets, int scopeSoliderType = 0, ERoleCamp ownerCamp = ERoleCamp.A)
    {
        outTargets.Clear();
        if (affix == null || ctx == null)
        {
            return;
        }

        EAffixTargetType targetType = (EAffixTargetType)affix.targetType;
        BaseLiving source = this.ResolveSource(ctx);

        switch (targetType)
        {
            case EAffixTargetType.Self:
                if (source != null)
                {
                    this.TryAdd(source, outTargets);
                    return;
                }
                // 阶段/Tick 等事件无事件主体时，不能把「自己」扩散成全阵营；无 scope 时无法界定归属兵种。
                if (scopeSoliderType <= 0)
                {
                    return;
                }
                break;
            case EAffixTargetType.EventTarget:
                this.TryAdd(ctx.target, outTargets);
                return;
            case EAffixTargetType.DeadUnit:
                this.TryAdd(ctx.dead, outTargets);
                return;
            case EAffixTargetType.KillerUnit:
                this.TryAdd(ctx.killer, outTargets);
                return;
            default:
                break;
        }

        MapData mapData = FightMgr.Instance != null ? FightMgr.Instance.data : null;
        if (mapData == null)
        {
            return;
        }

        ERoleCamp camp = this.ResolveCamp((EAffixTargetCamp)affix.targetCamp, source, ownerCamp);

        if (targetType == EAffixTargetType.CampHome)
        {
            BaseHome home = camp == ERoleCamp.A ? mapData.homeA : mapData.homeB;
            this.TryAdd(home, outTargets);
            return;
        }

        List<BaseLiving> srcList = camp == ERoleCamp.A ? mapData.livingsA : mapData.livingsB;
        if (srcList == null)
        {
            return;
        }

        for (int i = 0; i < srcList.Count; i++)
        {
            BaseLiving living = srcList[i];
            if (living == null || living.State == EFightRoleState.Die || living.livingData == null)
            {
                continue;
            }
            if (scopeSoliderType > 0)
            {
                if (living.livingData.relationType != scopeSoliderType)
                {
                    continue;
                }
            }
            else if (!MatchTypeFilter(living.livingData.relationType, affix))
            {
                continue;
            }
            outTargets.Add(living);
        }

        if (targetType == EAffixTargetType.RandomOne && outTargets.Count > 1)
        {
            int idx = Random.Range(0, outTargets.Count);
            BaseLiving pick = outTargets[idx];
            outTargets.Clear();
            outTargets.Add(pick);
        }
    }

    private BaseLiving ResolveSource(FightAffixEventContext ctx)
    {
        if (ctx.source != null) return ctx.source;
        if (ctx.attacker != null) return ctx.attacker;
        if (ctx.dead != null) return ctx.dead;
        if (ctx.killer != null) return ctx.killer;
        if (ctx.target != null) return ctx.target;
        return null;
    }

    private ERoleCamp ResolveCamp(EAffixTargetCamp targetCamp, BaseLiving source, ERoleCamp ownerCamp)
    {
        if (targetCamp == EAffixTargetCamp.Self && source != null)
        {
            return source.Camp;
        }
        if (targetCamp == EAffixTargetCamp.Friend)
        {
            return source != null ? source.Camp : ownerCamp;
        }
        if (targetCamp == EAffixTargetCamp.Enemy)
        {
            if (source == null) return ownerCamp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
            return source.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        }
        return source != null ? source.Camp : ownerCamp;
    }

    /// <summary>
    /// targetPara1/2/3 兵种 OR：全为 0 则不过滤；否则 relationType 命中任一正值即通过。
    /// </summary>
    private static bool MatchTypeFilter(int relationType, AffixRef affix)
    {
        if (affix == null)
        {
            return true;
        }
        int t1 = affix.targetPara1;
        int t2 = affix.targetPara2;
        int t3 = affix.targetPara3;
        if (t1 <= 0 && t2 <= 0 && t3 <= 0)
        {
            return true;
        }
        return (t1 > 0 && relationType == t1) || (t2 > 0 && relationType == t2) || (t3 > 0 && relationType == t3);
    }

    private void TryAdd(BaseLiving living, List<BaseLiving> outTargets)
    {
        if (living == null)
        {
            return;
        }
        outTargets.Add(living);
    }
}
