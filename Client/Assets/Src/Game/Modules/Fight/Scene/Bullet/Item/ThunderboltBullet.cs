using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 天雷
/// 长工
/// 2024-11-04 21:43
/// </summary>
public class ThunderboltBullet : BaseBullet
{
    private ThunderboltBulletData Data => this.data as ThunderboltBulletData;
    //
    // private PositionMove positionMove;
    //
    private Transform box;
    //
    private float moveTimeMax = 0.3f;
    private float currmoveTime = 0;
    private Vector3 currSpeed;

    public override void Init()
    {
        base.Init();
        this.box = this.transform.Find("box");
        this.currSpeed = new Vector3(0, this.box.localPosition.y / this.moveTimeMax, 0);
        // this.positionMove = this.gameObject.GetComponentInChildren<PositionMove>();
    }
    public override void Hide()
    {
        // TimeManager.Instance.RemoveTask(this.HitTargets);
        // StopCoroutine(this.HitTargets());
        base.Hide();
        // Destroy(this);
    }
    protected override void ShowFun()
    {
        base.ShowFun();

        this.targetPos = this.data.startPos;
        this.transform.position = this.data.startPos;
        this.data.sound = 2009;

        // TimeManager.Instance.Once(this.positionMove.moveTime, this.HitTargets);
        // StartCoroutine(this.HitTargets());
    }

    /// <summary>
    /// 
    /// </summary>
    void FixedUpdate()
    {
        float time = Time.fixedDeltaTime;
        this.currmoveTime += time;
        if (this.currmoveTime >= this.moveTimeMax)
        {
            this.box.localPosition = Vector3.zero;
            this.HitTargets();
            return;
        }
        this.box.localPosition -= this.currSpeed * time;
    }

    /// <summary>
    /// 
    /// </summary>
    private void HitTargets()
    {
        // yield return new WaitForSeconds(this.positionMove.moveTime);
        this.HitTarget();
        // if (this.Data.isShock)
        // {
        //     TimeManager.Instance.Once(this.Data.shockInterval, this.HitTarget);
        // }
        this.OnRemove();

    }
    protected override void HitTarget()
    {
        if (this.data.target == null)
        {
            return;
        }
        // this.data.target.ChangeHP(this.data.data.att);
        // base.HitTarget();
        Vector3 vector3;
        // if (this.data.target != null)
        // {
        //     vector3 = this.data.target.transform.position;
        // }
        // else
        // {
        //     vector3 = this.targetPos;
        // }
        vector3 = this.targetPos;
        // this.AddHitEffect(this.data.target.gameObject, this.Data.Ref.para4);
        this.AddHitEffect(FightMgr.Instance.data.enemyData.sceneContainer, this.Data.Ref.para7, vector3);


        float range = this.Data.sputterRange * this.data.fromTarget.livingData.skillRangePer;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(this.data.targetCamp, vector3, range);
        int len = targets.Count;
        BaseLiving target;
        HurtData val;

        BaseAttribute attribute2 = this.Data.hurtAtt;
        val = FightValMgr.GetHurt(attribute2, this.data.target.livingData);
        val.sourceLiving = this.data.fromTarget;
        this.OnHurt(this.data.target, val);

        // this.data.target.ChangeHp(val);
        // this.OnAddBuff(this.Data.buffId, target);
        // Debug.Log("target:" + this.data.target.id + " hurt:" + val.hurtVal);
        // Debug.Log("critical:" + this.data.fromTarget2.BarbetteData.attribute.critical);

        for (int i = 0; i < len; i++)
        {
            target = targets[i];
            if (this.data.target.id == target.id)
            {
                continue;
            }
            val = FightValMgr.GetHurt(attribute2, target.livingData);
            val.sourceLiving = this.data.fromTarget;
            // target.ChangeHp(val);
            this.OnHurt(target, val);
            // Debug.Log("分裂target:" + target.id + " hurt:" + val.hurtVal);
        }

        // int burstTargetNum = SkillMgr.Instance.data.skillData.allAttribute.burstTargetNum + this.Data.burstTargetNum;
        // if (burstTargetNum > 0)
        // {
        //     List<BaseLiving> targets2 = EnemyFindTarget.Instance.GetAreaTargets(this.data.targetCamp, vector3);
        //     int index = 0, length = targets2.Count;
        //     for (int i = 0; i < length; i++)
        //     {
        //         target = targets2[i];
        //         if (targets.IndexOf(target) != -1)
        //         {
        //             continue;
        //         }
        //         val = FightValMgr.GetHurt(this.data.fromTarget2.BarbetteData.attribute, target.livingData);
        //         this.OnHurt(target, val);
        //         // target.ChangeHp(val);


        //         index++;
        //         if (index >= burstTargetNum)
        //         {
        //             break;
        //         }
        //     }
        // }

        this.PlaySound();
    }
    private void OnHurt(BaseLiving target, HurtData val)
    {
        val.sourceLiving = this.data.fromTarget;
        this.data.fromTarget.DealDamageTo(target, val);
        // this.OnAddBuff(this.Data.buffId, target);
    }
    protected virtual void OnAddBuff(int id, BaseLiving target)
    {
        if (id == 0)
        {
            return;
        }
        BaseBuffData baseBuffData = BuffMgr.Instance.GetBuffData(id, target);
        baseBuffData.sourceLiving = this.data.fromTarget;
        BuffMgr.Instance.OnAddBuff(baseBuffData);
        Debug.Log(target.name + " 添加buff:" + id);
    }
}