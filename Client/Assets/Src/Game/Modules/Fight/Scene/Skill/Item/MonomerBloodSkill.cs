using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2025-05-20 20:52
/// </summary>
public class MonomerBloodSkill : BaseSkill
{
    // private float intervalTime = 0.3f;

    protected override void OnStart()
    {
        base.OnStart();
        this.OnHurt();

        this.OnRemove();
    }
    // protected override void Update()
    // {
    //     base.Update();

    // }
    /// <summary>
    /// 伤害
    /// </summary>
    private void OnHurt()
    {
        // this.data.targetId = this.target.id;
        // this.data.targetPos = this.target.transform.position;
        // this.data.Camp = this.target.Camp;
        this.data.target = EnemyFindTarget.Instance.GetLossMaxHpLivingByCamp(this.data.fromCamp);
        if (this.data.target == null)
        {
            return;
        }
        this.data.isSkill = true;
        float hurtVal = this.data.hurtVal;
        hurtVal *= this.data.Ref.para1 / 100f;
        var affixes = FightMgr.Instance?.affixMgr;
        AffixRef bonus = affixes?.GetScopedBattleAffix(this.data.fromTarget, EAffixEffectType.AddHealingPercent);
        if (bonus != null)
            hurtVal *= 1f + bonus.effectPara1 / 1000f;
        // if (NumberUtils.GetSuccessProbability(this.data.Ref.para1))
        // {
        //     val *= this.data.Ref.para2 / 100f;
        // }
        hurtVal = -hurtVal;
        HurtData val = HurtData.Create(hurtVal, this.data.fromTarget);
        val.floatType = EFloatType.JiaXue;
        // val.soundType = this.data.Ref.para2;

        var recipient = this.data.target;
        float previousHp = recipient.LifeData.currHP;
        recipient.ChangeHp(val);
        float restoredHp = recipient.LifeData.currHP - previousHp;
        if (restoredHp > 0f)
        {
            AffixRef shield = affixes?.GetScopedBattleAffix(this.data.fromTarget, EAffixEffectType.HealingShieldPercent);
            if (shield != null)
                FightMgr.Instance?.finalStarSkills.ApplyShield(recipient,
                    restoredHp * shield.effectPara1 / 1000f, shield.effectPara2 / 1000f);
        }
        // Native Priest recovery is presentation only and follows an actual
        // heal. Keep the existing skill as the sole owner of HP/cooldown rules.
        if (this.data.fromTarget != null)
        {
            var kingsLeagueAnimator = this.data.fromTarget.GetComponentInChildren<KingsLeague.KingsLeagueBattleAnimator>();
            if (kingsLeagueAnimator != null) kingsLeagueAnimator.NotifyHealPerformed();
        }
        this.data.target.AddEffect(this.data.Ref.para7);

        SoundMgr.Instance.Play(this.data.Ref.para2);
        // this.OnCure();

        // this.OnHurt2(val);
    }
    /// <summary>
    /// 二段加血
    /// </summary>
    // private void OnHurt2(float val)
    // {
    //     SkillRef Ref = HeroMgr.Instance.GetHeroSkillByType(this.data.fromTarget.livingData as HeroData, ESkillType.DOUBLEHEAL);
    //     if (Ref == null)
    //     {
    //         return;
    //     }
    //     // SkillRef Ref = SkillMgr.Instance.GetRef(100007);

    //     val *= Ref.para2 / 1000f;

    //     List<BaseLiving> list = SkillMgr.Instance.GeTrecentLivingByLiving(this.data.target);

    //     // if (NumberUtils.GetSuccessProbability(this.data.Ref.para1))
    //     // {
    //     //     val *= this.data.Ref.para2 / 1000f;
    //     // }
    //     int len = Ref.para1;
    //     if (len > list.Count)
    //     {
    //         len = list.Count;
    //     }
    //     BaseLiving target;
    //     for (int i = 0; i < len; i++)
    //     {
    //         target = list[i];
    //         target.ChangeHp(-val);
    //         target.AddEffect("Particles/Healing");
    //     }

    // }

    // private void OnCure()//牧师每次治疗对主目标增加3次恢复效果,每次恢复1%血量
    // {
    //     SkillRef Ref = HeroMgr.Instance.GetHeroSkillByType(this.data.fromTarget.livingData as HeroData, ESkillType.CURE);
    //     if (Ref != null)//战士每次嘲讽后,护甲值提升1000点,持续3秒
    //     {

    //         HpBuffData buffData = BuffMgr.Instance.GetBuffData(new HpBuffData(), this.data.target, Ref.para1 / 1000f * this.data.target.LifeData.maxHP, Ref.para3 / 1000f) as HpBuffData;
    //         buffData.buffNum = Ref.para2;
    //         BuffMgr.Instance.OnAddBuff(buffData);
    //     }
    // }
}
