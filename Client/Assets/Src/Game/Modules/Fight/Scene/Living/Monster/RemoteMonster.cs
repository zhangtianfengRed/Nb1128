using UnityEngine;

/// <summary>
/// 远程怪
/// 长工
/// 2025-05-04 15:24
/// </summary>
public class RemoteMonster : Monsters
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
        base.OnStartAttack();
        if (this.state != EFightRoleState.Attack)
        {
            return;
        }

        this.OnAttackTarget();
        this.SetState(EFightRoleState.attackWait);

        // Debug.Log("OnAttack" + this.target.id);
    }

    /// <summary>
    /// 
    /// </summary>
    protected void OnAttackTarget()
    {
        if (this.target == null)
        {
            Debug.Log("this.target == null");

            return;
        }
        // BulletData data = new BulletData();
        // // data.target = this.target;
        // data.SetTarget(this.target);
        // // data.makers = this.gameObject;
        // // data.data = this.barbetteData;
        // data.sputterRange = this.ItemData.Ref.sputterRange;
        // data.sputterAtt = this.ItemData.Ref.sputterAtt;
        // data.moveSpeed = this.ItemData.Ref.flySpeed / 1000f;
        // data.fromTarget = this;
        // data.url = this.ItemData.Ref.bulletLink;
        // // if (this.target.livingData.livingType == ELivingType.Barrier)
        // data.vfx = this.ItemData.Ref.vfx;
        // // data.type = EBulletType.Linear;
        // data.type = (EBulletType)this.ItemData.Ref.bulletType;
        // data.rotateSpeed = this.ItemData.Ref.rotateSpeed;
        // // data.power = this.ItemData.power;
        // data.sound = this.ItemData.Ref.sound;

        // data.hurtPos = (this.target).GetAttPos();
        // data.startPos = this.GetAttPos();
        BulletData data = BulletMgr.Instance.GetBulletData(this.ItemData.Ref, this, this.target);
        BulletMgr.Instance.OnAddBullet(data);
        // Debug.Log("远程攻击");
    }

}