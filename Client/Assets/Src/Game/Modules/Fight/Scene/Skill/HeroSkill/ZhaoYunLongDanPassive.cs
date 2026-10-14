using UnityEngine;

/// <summary>
/// 赵云：龙胆突袭
/// 配置：
/// - para1: N（第 N 下触发，默认 3）
/// </summary>
public class ZhaoYunLongDanPassive : MonoBehaviour, IFightDamageHook
{
    private int everyN = 3;
    private int attackCount;
    // 同一次普攻（含溅射/多目标/多段）只计数一次
    private int lastCountedAttackSerial = -1;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null && skillRef.para1 > 0)
        {
            everyN = skillRef.para1;
        }
        attackCount = 0;
        lastCountedAttackSerial = -1;
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;

        // 只按“普攻动作”计数：溅射/多目标/重复动画事件不应额外+1
        if (!hurtData.isBasicAttack)
        {
            return;
        }

        int serial = hurtData.attackSerial;
        if (serial != 0 && serial == lastCountedAttackSerial)
        {
            // 同一次普攻的后续伤害（溅射/多目标/多段），不计数
        }
        else
        {
            lastCountedAttackSerial = serial;
            attackCount++;
        }

        if (everyN > 0 && (attackCount % everyN) == 0)
        {
            FightValMgr.ForceCritical(attacker.livingData, hurtData);
        }
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
    }
}

