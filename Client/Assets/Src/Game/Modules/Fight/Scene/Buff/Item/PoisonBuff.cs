using UnityEngine;

/// <summary>
/// 中毒：DOT + 降护甲 + 减疗
/// 说明：降护甲/减疗在 buff 生命周期内持续生效，结束时回退。
/// </summary>
public class PoisonBuff : BaseBuff
{
    public PoisonBuffData ItemData => data as PoisonBuffData;

    private GameObject effectObj;
    private float hurtTime;
    private float oldHealTakenMul = 1f;
    private int appliedArmorReduce;

    protected override void OnStart()
    {
        base.OnStart();

        if (this.data.target == null || this.data.target.livingData == null)
        {
            return;
        }

        this.effectObj = this.data.target.AddEffect(this.data.buffLink);

        // 减疗：保存旧值并覆盖（采用“取更小”策略，避免被强行抬高）
        oldHealTakenMul = this.data.target.livingData.healTakenMul;
        if (ItemData != null)
        {
            float newMul = ItemData.healTakenMul;
            if (newMul < 0) newMul = 0;
            if (newMul > 1) newMul = 1;
            this.data.target.livingData.healTakenMul = Mathf.Min(oldHealTakenMul, newMul);
        }

        // 降护甲：使用 buffVal 之外的字段，由外部（技能）设置 armorReduce；默认 0
        appliedArmorReduce = 0;
        if (ItemData != null && ItemData.armorReduce > 0)
        {
            appliedArmorReduce = ItemData.armorReduce;
            this.data.target.livingData.def -= appliedArmorReduce;
        }

        this.OnHurt();
    }

    protected override void Update()
    {
        base.Update();
        if (this.ItemData == null)
        {
            if (this.IsOver()) this.OnRemove();
            return;
        }
        this.hurtTime += Time.deltaTime;
        if (this.hurtTime >= this.ItemData.oneInterval)
        {
            this.hurtTime = 0;
            this.OnHurt();
        }
        if (this.IsOver())
        {
            this.OnRemove();
        }
    }

    private void OnHurt()
    {
        if (this.data.target == null) return;
        float dmg = this.data.buffVal;
        if (this.ItemData != null && this.ItemData.isPercentMaxHp)
        {
            dmg = this.data.target.LifeData.maxHP * this.data.buffVal;
        }
        var hd = HurtData.Create(dmg, this.data.sourceLiving, EFloatType.Default);
        hd.buffHpLogBuffName = BuffUtil.GetBuffDisplayNameForLog(this.data);
        this.data.target.ChangeHp(hd);
    }

    public override void Hide()
    {
        if (this.data != null && this.data.target != null && this.data.target.livingData != null)
        {
            // 回退减疗
            this.data.target.livingData.healTakenMul = oldHealTakenMul;
            // 回退降护甲
            if (appliedArmorReduce != 0)
            {
                this.data.target.livingData.def += appliedArmorReduce;
            }
        }

        if (this.effectObj != null)
        {
            GameObject.Destroy(this.effectObj);
        }
        base.Hide();
    }
}

