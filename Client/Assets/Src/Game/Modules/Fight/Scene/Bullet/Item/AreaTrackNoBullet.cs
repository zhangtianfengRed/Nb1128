using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-08-24 16:52
/// </summary>
public class AreaTrackNoBullet : BaseBullet
{
    public override void Init()
    {
        base.Init();

    }
    public override void Hide()
    {
        base.Hide();
        // Destroy(this);
    }
    protected override void ShowFun()
    {
        base.ShowFun();

        // this.transform.position = this.data.startPos;
        this.HitTarget();
    }

    protected override void HitTarget()
    {
        // this.data.target.ChangeHP(this.data.data.att);
        // base.HitTarget();
        Vector3 vector3;
        if (this.data.target != null)
        {
            vector3 = this.data.target.transform.position;
        }
        else
        {
            vector3 = this.targetPos;
        }
        float range = 0.4f * this.data.fromTarget.livingData.skillRangePer;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(this.data.targetCamp, vector3, range);

        int len = targets.Count;
        BaseLiving target;
        HurtData val;
        for (int i = 0; i < len; i++)
        {
            target = targets[i];
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, target.livingData);
            val.sourceLiving = this.data.fromTarget;
            this.data.fromTarget.DealDamageTo(target, val);
            this.AddHitEffect2(target.gameObject);
            this.AddBuff(target);
        }
        this.OnRemove();
    }
    /// <summary>
    /// 
    /// </summary>
    private void AddBuff(BaseLiving target)
    {
        MoveBuffData buffData = BuffMgr.Instance.GetBuffData(new MoveBuffData(), target, this.data.fromTarget, 0.5f, 1) as MoveBuffData;
        // this.data.Ref.para3;
        BuffMgr.Instance.OnAddBuff(buffData);

        // MoveBuff buff = target.gameObject.GetComponent<MoveBuff>();
        // if (buff)
        // {
        //     buff.OnReset();
        // }
        // else
        // {
        //     buff = target.gameObject.AddComponent<MoveBuff>();
        //     BaseBuffData buffData = new MoveBuffData();
        //     buffData.buffVal = 0.5f;
        //     buffData.target = target;
        //     buffData.buffTime = 1;
        //     buff.Init(buffData);
        // }
    }
}