using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-11-10 11:06
/// </summary>
public class BulletMgr : BaseMgr<BulletMgr>, IMgr
{
    public MapData data;
    public event System.Action<BulletData> AddBullet;//
    public event System.Action<BaseBullet> RemoveBullet;//

    public override void Init()
    {
        base.Init();

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddBullet(BulletData data)
    {
        this.AddBullet(data);
    }
    public void OnRemoveBullet(BaseBullet data)
    {
        if (this.RemoveBullet != null)
            this.RemoveBullet(data);
    }
    public BulletData GetBulletData(BaseLivingRef livingRef, BaseLiving fromTarget, BaseLiving target)
    {
        // if (this.target == null)
        // {
        //     Debug.Log("this.target == null");

        //     return;
        // }
        BulletData data = new BulletData();
        // data.target = this.target;
        data.SetTarget(target);
        // data.makers = this.gameObject;
        // data.data = this.barbetteData;
        data.moveSpeed = livingRef.flySpeed / 1000f;
        data.fromTarget = fromTarget;
        data.attackSerial = fromTarget.AttackSerial;
        data.url = livingRef.bulletLink;
        data.sputterRange = livingRef.sputterRange / 1000f * fromTarget.livingData.skillRangePer;
        data.sputterAttPer = livingRef.sputterAtt / 1000f;

        // if (this.target.livingData.livingType == ELivingType.Barrier)
        data.vfx = livingRef.vfx;
        // data.type = EBulletType.Linear;
        data.type = (EBulletType)livingRef.bulletType;
        data.rotateSpeed = livingRef.rotateSpeed;
        // data.power = this.ItemData.power;
        data.sound = livingRef.sound;
        data.hitSound = livingRef.hitSound;

        data.hurtPos = (target).GetHitPos();
        data.startPos = fromTarget.GetAttPos();
        return data;
    }

    public void OnCheckFight(float delta)
    {
        // foreach (var item in this.skillList)
        // {
        //     item.OnUpdate(delta);
        // }
    }
}
