using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
/// <summary>
/// 范围攻击
/// 长工
/// 2023-08-23 14:43
/// </summary>
public class AreaTrackBullet : TrackBullet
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
        // this.data.target.ChangeHP(this.data.data.att);
        // base.HitTarget();
        // Debug.Log("群攻" + this.data.makers.name);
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
            target.ChangeHp(val);
            // this.AddHitEffect(target.gameObject);
            // this.AddBuff(target);
        }
        // FightMgr.Instance.OnRemoveBullet(this);

    }
    /// <summary>
    /// 
    /// </summary>
    // private void AddBuff(BaseLiving target)
    // {
    //     BaseBuffData buffData = BuffMgr.Instance.GetBuffData(new MoveBuffData(), target, 0.3f, 1);
    //     BuffMgr.Instance.OnAddBuff(buffData);

    // MoveBuff buff = target.gameObject.GetComponent<MoveBuff>();
    // if (buff != null)
    // {
    //     buff.OnReset();
    // }
    // else
    // {
    //     buff = target.gameObject.AddComponent<MoveBuff>();
    //     BaseBuffData buffData = new MoveBuffData();
    //     buffData.buffVal = 0.3f;
    //     buffData.target = target;
    //     buffData.buffTime = 1;
    //     buff.Init(buffData);
    // }
    // }
}