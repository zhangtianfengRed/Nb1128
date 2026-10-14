using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-20 17:18
/// </summary>
public class SkillSolider : Solider
{

    protected BaseSkillData skillData;
    // protected bool isSkill;

    protected override void InitFun()
    {
        base.InitFun();

        if (this.ItemData.Ref.skill != 0)
        {
            this.ItemData.skillData = this.skillData = CreateSkillData();
            this.skillData.fromCamp = this.camp;
            this.skillData.fromTarget = this;
            this.skillData.SetRef(SkillMgr.Instance.GetRef(this.ItemData.Ref.skill));

            // 英雄被动：初始化时直接安装到单位身上（不走 SkillCenter 的“释放一次”逻辑）
            HeroSkillInstaller.TryInstall(this, this.skillData.Ref);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual BaseSkillData CreateSkillData()
    {
        return new BaseSkillData();
    }
    public override void Show()
    {
        base.Show();
        if (this.skillData != null)
            this.skillData.releaseTime = -this.skillData.cdTime;
    }
    public override void Hide()
    {
        base.Hide();

    }
    protected override void OnStartAttack()
    {
        // this.skeletonAnimation.AnimationName = ERoleStateType.Attack.ToString();
        base.OnStartAttack();
        if (this.IsDie(this.target))
        {
            this.SetState(EFightRoleState.Wait);
            return;
        }
        this.OnCheckSkill();
        // if (this.skillData.isSkill)
        // {
        //     this.skillData.isSkill = false;
        //     return;
        // }


    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnCheckSkill()
    {
        if (this.skillData == null)
        {
            return;
        }

        // 被动技能不触发“释放”
        if (HeroSkillInstaller.IsPassiveOnly(this.skillData.type))
        {
            return;
        }

        // if (this.stateController.IsActionPre())
        // {
        //     return;
        // }
        // if (this.target == null)
        // {
        //     return;
        // }
        // if (this.target.livingData.livingType == ELivingType.Boss)
        // {
        //     return;
        // }
        if (this.skillData.cdTime + this.skillData.releaseTime > Time.time)
        {
            return;
        }
        this.skillData.SetTarget(this.target);
        this.skillData.releaseTime = Time.time;
        this.skillData.hurtVal = this.GetAtt();
        this.skillData.moveSpeed = this.ItemData.Ref.flySpeed;
        // this.skillData.BulletData = this.GetBulletData();
        // this.GetSkillData().SetBulletData(this.GetMultishotBulletData());
        // this.skillData.hurtVal = this.livingData.GetSpellatt() * this.skillData.Ref.para5 / 1000f;
        SkillMgr.Instance.OnAddSkill(this.skillData);
        // this.isSkill = true;

    }

}