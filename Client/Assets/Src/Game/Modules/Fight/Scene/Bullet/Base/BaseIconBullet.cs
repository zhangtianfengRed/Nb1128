using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 
/// 长工
/// 2024-09-24 20:31
/// </summary>
public class BaseIconBullet : BaseBullet
{
    protected SortingGroup sortingGroup;
    public override void Init()
    {
        base.Init();
        this.name = "Bullet" + this.id;
        this.sortingGroup = this.gameObject.GetComponent<SortingGroup>();
        if (this.sortingGroup == null)
        {
            this.sortingGroup = this.gameObject.AddComponent<SortingGroup>();
        }
        this.sortingGroup.sortingOrder = FightEnum.OrderBullet;
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    protected override void ShowFun()
    {
        base.ShowFun();
        this.OnChangeOrder();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnChangeOrder()
    {
        // int order = 0;
        // int order = 1000 - Mathf.CeilToInt(this.transform.position.y * 100);
        // if (order < 1)
        // {
        //     order = 1;
        // }
        // int targetOrder = 1;
        // int fromOrder = 1;
        // if (this.data.target.gameObject.GetComponentInChildren<SortingGroup>())
        //     targetOrder = this.data.target.gameObject.GetComponentInChildren<SortingGroup>().sortingOrder + 1;
        // if (this.data.fromTarget.gameObject.GetComponentInChildren<SortingGroup>())
        //     fromOrder = this.data.fromTarget.gameObject.GetComponentInChildren<SortingGroup>().sortingOrder + 1;

        // this.sortingGroup.sortingOrder = targetOrder > fromOrder ? targetOrder : fromOrder;
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnSputterAtt()
    {

        if (this.data.sputterAttPer == 0)
        {
            return;
        }
        Vector3 vector3;

        vector3 = this.targetPos;
        // this.AddHitEffect(this.data.target.gameObject, this.Data.vfx);
        this.AddHitEffect(FightMgr.Instance.data.enemyData.sceneContainer, this.data.vfx, vector3);


        BaseLiving target;
        HurtData val;

        float range = this.data.sputterRange * this.data.fromTarget.livingData.skillRangePer;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(this.data.targetCamp, vector3, range);
        int len = targets.Count;
        float per = this.data.sputterAttPer;
        for (int i = 0; i < len; i++)
        {
            target = targets[i];
            if (this.data.target.id == target.id)
            {
                continue;
            }
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, target.livingData);
            val.hurtVal *= per;
            // target.ChangeHp(val);
            this.OnHurt(target, val);
            // Debug.Log("分裂target:" + target.id + " hurt:" + val.hurtVal);
        }

    }

    protected virtual void OnHurt(BaseLiving target, HurtData val)
    {
        val.sourceLiving = this.data.fromTarget;
        val.attackSerial = this.data.attackSerial;
        val.isSecondary |= this.data.isSecondary;
        val.isBasicAttack = this.data.isBasicAttack && target == this.data.target && !val.isSecondary;
        this.data.fromTarget.DealDamageTo(target, val);
        // foreach (var item in this.Data.skillAttribute.buffDatas.Values)
        // {
        //     this.OnAddBuff(item, target);
        // }

        this.OnAddBuff(this.data.buffId, target);
    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnAddBuff(int id, BaseLiving target)
    {
        if (id == 0)
        {
            return;
        }
        BaseBuffData baseBuffData = BuffMgr.Instance.GetBuffData(id, target);
        baseBuffData.sourceLiving = this.data.fromTarget;
        BuffMgr.Instance.OnAddBuff(baseBuffData);
        // Debug.Log(target.name + " 添加buff:" + id);
    }
}
