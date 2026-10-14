using UnityEngine;

/// <summary>
/// 多重箭彈道
/// 长工
/// 2023-11-08 16:29
/// </summary>
public class MultishotBullet : TrackBullet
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
    protected override void HitTarget()
    {
        HurtData data = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData);
        data.sourceLiving = this.data.fromTarget;
        float val = data.hurtVal * (this.data as MultishotBulletData).hurtPer;
        data.hurtVal = val;
        // this.data.target.ChangeHp(val.hurtVal);
        this.data.target.ChangeHp(data);
        // Debug.Log(this.data.fromTarget.name + "伤害" + val.hurtVal * this.data.hurtPer);
        string str = "-" + Mathf.FloorToInt(val);
        FloatingText3D.ShowView("Prefab/TD/FloatText3", str, this.data.target.GetHpPos(), FightMgr.Instance.data.enemyData.sceneContainer);

    }
}