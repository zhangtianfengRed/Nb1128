using UnityEngine;

/// <summary>
/// 曹操：乱世枭雄
/// 配置：
/// - para1: 吸血比例（/1000，200=20%）
/// - para2: 每次攻击叠加攻击百分比（/1000，100=10%）
/// - para3: 最大叠加层数（10 => 100%）
/// </summary>
public class CaoCaoLuanShiPassive : MonoBehaviour, IFightDamageHook
{
    private float lifestealPer = 0.2f;
    private float attPerPerStack = 0.1f;
    private int maxStacks = 10;
    private int stacks;

    private SoliderData soliderData;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null)
        {
            if (skillRef.para1 > 0) lifestealPer = skillRef.para1 / 1000f;
            if (skillRef.para2 > 0) attPerPerStack = skillRef.para2 / 1000f;
            if (skillRef.para3 > 0) maxStacks = skillRef.para3;
        }

        stacks = 0;

        var living = this.GetComponent<BaseLiving>();
        soliderData = living != null ? living.livingData as SoliderData : null;

        // 吸血比例直接写到 livingData.acquirePer，由 BaseLife.ChangeHp 统一结算
        if (living != null && living.livingData != null)
        {
            living.livingData.acquirePer = lifestealPer;
        }
    }

    public void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData)
    {
    }

    public void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData)
    {
        if (hurtData == null || hurtData.isSecondary) return;
        if (hurtData.hurtVal <= 0) return;
        if (soliderData == null || soliderData.Ref == null) return;

        if (stacks >= maxStacks) return;
        stacks++;

        soliderData.OnChangeAttPer(attPerPerStack);
        soliderData.UpdataAttribute();
    }
}

