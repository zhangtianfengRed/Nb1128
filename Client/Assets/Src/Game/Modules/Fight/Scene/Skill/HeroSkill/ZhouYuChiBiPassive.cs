using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 周瑜：烽火赤壁（基于普攻命中触发，带CD）
/// 配置（tb_skill_ref.json）：
/// - CD: 冷却(ms)
/// - para1: 燃烧BuffId（建议配置为“百分比最大生命燃烧”）
/// - para2: 火区域半径（/1000）
/// - para7: 区域特效资源（可空）
/// </summary>
public class ZhouYuChiBiPassive : MonoBehaviour, IFightDamageHook
{
    private int burnBuffId;
    private float areaRadius = 1.2f;
    private float cd = 8f;
    private float nextTime;
    private string vfx;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null)
        {
            burnBuffId = skillRef.para1;
            if (skillRef.para2 > 0) areaRadius = skillRef.para2 / 1000f;
            if (skillRef.CD > 0) cd = skillRef.CD / 1000f;
            vfx = skillRef.para7;
        }
        nextTime = 0;
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
        if (burnBuffId == 0) return;
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;
        if (Time.time < nextTime) return;

        nextTime = Time.time + cd;

        Vector3 center = target.transform.position;
        if (!string.IsNullOrEmpty(vfx))
        {
            GameObject fx = UIMgr.Instance.ShowItem(vfx, FightMgr.Instance.data.enemyData.sceneContainer);
            if (fx != null)
            {
                fx.transform.position = center;
                TimeDestroy.Add(fx, 1.5f);
            }
        }

        ERoleCamp enemyCamp = attacker.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(enemyCamp, center, areaRadius * attacker.livingData.skillRangePer);
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving t = targets[i];
            if (t == null || t.State == EFightRoleState.Die) continue;
            BaseBuffData buffData = BuffMgr.Instance.GetBuffData(burnBuffId, t);
            buffData.sourceLiving = attacker;
            BuffMgr.Instance.OnAddBuff(buffData);
        }
    }
}

