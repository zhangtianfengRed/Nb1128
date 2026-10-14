using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 吕布：魔神降世
/// 配置（tb_skill_ref.json）：
/// - para1: 跳斩范围（/1000）
/// - para2: 跳斩伤害倍率（/1000，1000=100%）
/// - para3: 真实伤害是否忽略免伤 avoid（1=是）
/// - para7: 跳斩特效（可空）
/// </summary>
public class LuBuMoShenSkill : BaseSkill
{
    private float aoeRange = 1.0f;
    private float damageMul = 1.0f;
    private bool ignoreAvoid;
    private GameObject effectObj;

    protected override void OnStart()
    {
        base.OnStart();
        if (data == null || data.fromTarget == null || data.Ref == null)
        {
            this.OnRemove();
            return;
        }
        if (data.Ref.para1 > 0) aoeRange = data.Ref.para1 / 1000f;
        if (data.Ref.para2 > 0) damageMul = data.Ref.para2 / 1000f;
        ignoreAvoid = data.Ref.para3 == 1;

        BaseLiving attacker = data.fromTarget;
        BaseLiving target = SelectArmorMaxTarget(attacker);
        if (target == null)
        {
            this.OnRemove();
            return;
        }

        // 跳到目标（简单实现：瞬移到目标附近）
        attacker.transform.position = target.transform.position + (attacker.Camp == ERoleCamp.A ? Vector3.left : Vector3.right) * 0.2f;

        if (!string.IsNullOrEmpty(data.Ref.para7))
        {
            effectObj = UIMgr.Instance.ShowItem(data.Ref.para7, FightMgr.Instance.data.enemyData.sceneContainer);
            if (effectObj != null) effectObj.transform.position = target.transform.position;
        }

        DoAoe(attacker, target.transform.position);
        this.OnRemove();
    }

    private void DoAoe(BaseLiving attacker, Vector3 center)
    {
        ERoleCamp enemyCamp = attacker.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(enemyCamp, center, aoeRange * attacker.livingData.skillRangePer);
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving t = targets[i];
            if (t == null || t.State == EFightRoleState.Die) continue;
            EHurtType ht = ignoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
            HurtData hd = FightValMgr.GetHurt(attacker.livingData, t.livingData, ht);
            hd.hurtVal *= damageMul;
            hd.sourceLiving = attacker;
            attacker.DealDamageTo(t, hd);
        }
    }

    private BaseLiving SelectArmorMaxTarget(BaseLiving attacker)
    {
        List<BaseLiving> enemies = EnemyFindTarget.Instance.GeAntagonistLiving(attacker.Camp);
        BaseLiving best = null;
        int bestArmor = int.MinValue;
        for (int i = 0; i < enemies.Count; i++)
        {
            BaseLiving e = enemies[i];
            if (e == null || e.State == EFightRoleState.Die) continue;
            if (!e.IsCanBeAtt()) continue;
            int armor = FightValMgr.GetArmorValue(e.livingData);
            if (armor > bestArmor)
            {
                bestArmor = armor;
                best = e;
            }
        }
        return best;
    }

    public override void OnEnd()
    {
        if (effectObj != null) GameObject.Destroy(effectObj);
        base.OnEnd();
    }
}

