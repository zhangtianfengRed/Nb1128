using UnityEngine;

/// <summary>
/// 贾诩：毒计安天下
/// 配置：
/// - para1: 毒BuffId（tb_buff_ref.json）
/// - para2: 降护甲（绝对值，正数；由代码写入 PoisonBuffData.armorReduce）
/// </summary>
public class JiaXuDuJiPassive : MonoBehaviour, IFightDamageHook
{
    private int poisonBuffId;
    private int armorReduce;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null)
        {
            poisonBuffId = skillRef.para1;
            armorReduce = skillRef.para2;
        }
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
        if (poisonBuffId == 0) return;
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;
        if (attacker == null || target == null) return;

        BaseBuffData buffData = BuffMgr.Instance.GetBuffData(poisonBuffId, target);
        buffData.sourceLiving = attacker;

        // 写入降护甲参数（仅对 PoisonBuffData 生效）
        if (buffData is PoisonBuffData pbd)
        {
            pbd.armorReduce = armorReduce;
        }

        BuffMgr.Instance.OnAddBuff(buffData);
    }
}

