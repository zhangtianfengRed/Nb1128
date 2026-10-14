using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 关羽：武圣庇佑
/// 配置：
/// - para1: 首击范围（/1000）
/// - para2: 首击范围伤害倍率（/1000，1000=100%）
/// - para3: 是否免疫负面（1=是）
/// </summary>
public class GuanYuWuShengPassive : MonoBehaviour, IFightDamageHook
{
    private float firstHitRange = 0.6f;
    private float firstHitDamageMul = 1f;
    private bool immuneDebuff = true;
    private int attackCount;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null)
        {
            if (skillRef.para1 > 0) firstHitRange = skillRef.para1 / 1000f;
            if (skillRef.para2 > 0) firstHitDamageMul = skillRef.para2 / 1000f;
            immuneDebuff = (skillRef.para3 == 0) ? true : (skillRef.para3 == 1);
        }
        attackCount = 0;

        // 免疫负面：用计数支持叠加/移除（这里作为永久被动，不做回退）
        var living = this.GetComponent<BaseLiving>();
        if (living != null && living.livingData != null && immuneDebuff)
        {
            living.livingData.debuffImmune += 1;
        }
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;
        attackCount++;
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;
        if (attackCount != 1) return;
        if (attacker == null || target == null) return;

        Vector3 center = target.transform.position;
        float range = firstHitRange * attacker.livingData.skillRangePer;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(target.Camp, center, range);
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving t = targets[i];
            if (t == null || t.State == EFightRoleState.Die) continue;
            if (t.id == target.id) continue;

            HurtData aoe = FightValMgr.GetHurt(attacker.livingData, t.livingData);
            aoe.hurtVal *= firstHitDamageMul;
            aoe.sourceLiving = attacker;
            attacker.DealDamageTo(t, aoe);
        }
    }
}

