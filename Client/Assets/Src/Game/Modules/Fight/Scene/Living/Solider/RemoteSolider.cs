/// <summary>
/// 远程攻击者
/// 长工
/// 2025-05-06 15:45
/// </summary>
public class RemoteSolider : SkillSolider
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    protected override void OnStartAttack()
    {
        if (this.state != EFightRoleState.Attack)
        {
            return;
        }
        if (this.IsDie(this.target))
        {
            this.SetState(EFightRoleState.Wait);
            return;
        }
        base.OnStartAttack();
        if (this.skillData != null && this.skillData.isSkill)
        {
            this.skillData.isSkill = false;
            if (this.skillData.type == ESkillType.Icearrow)
            {
                BulletData data = this.OnAttackTarget(false);
                data.buffId = this.skillData.Ref.para1;
            }
        }
        else
        {
            this.OnAttackTarget();
        }

        this.SetState(EFightRoleState.attackWait);

    }

    /// <summary>
    /// 
    /// </summary>
    protected BulletData OnAttackTarget(bool isBasicAttack = true)
    {
        // if (this.target == null)
        // {
        //     Debug.Log("this.target == null");
        //     return;
        // }
        BulletData data = BulletMgr.Instance.GetBulletData(this.ItemData.Ref, this, this.target);
        data.isBasicAttack = isBasicAttack;
        // 普攻真实伤害：通过 BulletData 传递给子弹（这里用现有字段很难复用，改为由子弹读取 fromTarget.livingData.basicAttackTrueDamage）
        BulletMgr.Instance.OnAddBullet(data);
        return data;
        // Debug.Log("远程攻击");
    }

}
