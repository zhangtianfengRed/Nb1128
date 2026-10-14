using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-23 15:51
/// </summary>
public class ParabolaBullet : BaseIconBullet
{
    //
    // private PaoBulletData Data => this.data as PaoBulletData;

    public float time = 1;//代表从A点出发到B经过的时长

    // public Transform pointA;//点A

    // public Transform pointB;//点B

    public float g = -10;//重力加速度

    // Use this for initialization

    private Vector3 oldPos;//前一帧位置
    private Vector3 speed;//初速度向量

    private Vector3 Gravity;//重力向量
    private Vector3 rotateSpeed;//旋转
    private float dTime = 0;
    //
    private float bl;

    public override void Init()
    {
        base.Init();

    }
    protected override void ShowFun()
    {
        base.ShowFun();
        // 对象池复用兜底：必须重置计时与重力/速度相关状态，否则复用后 dTime 可能已 > 1，导致子弹瞬间结束“看不到”
        this.dTime = 0f;
        this.Gravity = Vector3.zero;
        this.data.startPos.z = 0;
        this.transform.position = this.data.startPos;
        this.targetPos = this.data.target.transform.position;
        this.rotateSpeed = new Vector3(0, 0, this.data.rotateSpeed);

        Transform pointA = transform;
        Transform pointB = this.data.target.transform;
        // transform.position = pointA.position;//将物体置于A点

        // this.data.moveSpeed = 5;
        // float moveTime = Vector2.Distance(pointB.position, pointA.position) / this.data.moveSpeed;
        // this.bl = time / moveTime;
        this.bl = this.data.moveSpeed;

        // if (time < 1)
        // {
        //     time = 1;
        // }
        //通过一个式子计算初速度

        speed = new Vector3((pointB.position.x - pointA.position.x) / time, (pointB.position.y - pointA.position.y) / time - 0.5f * g * time, 0);

        Gravity = Vector3.zero;//重力初始速度为0
        this.oldPos = this.transform.position;

    }
    /// <summary>
    /// 
    /// </summary>
    private void UpdateSpeed()
    {
        Transform pointA = transform;
        Transform pointB = this.data.target.transform;

        // float moveTime = Vector2.Distance(pointB.position, pointA.position) / this.data.moveSpeed;
        // this.bl = time / moveTime;
        speed = new Vector3((pointB.position.x - pointA.position.x) / time, (pointB.position.y - pointA.position.y) / time - 0.5f * g * time, 0);

    }
    public override void Hide()
    {
        base.Hide();

    }
    void FixedUpdate()
    {

        float time = Time.fixedDeltaTime * this.bl;

        Gravity.y = g * (dTime += time);//v=at

        //模拟位移

        // transform.Translate((speed + Gravity) * time);
        transform.position += (speed + Gravity) * time;

        // transform.Translate(Gravity * Time.fixedDeltaTime);

        if (dTime > 1f)
        // if (Vector2.Distance(this.transform.position, targetPos) < 0.1f)
        // if (this.transform.position.y < targetPos.y && Gravity.y < -5)
        {
            // Debug.Log("dTime=" + dTime);
            this.transform.position = targetPos;
            // this.transform.localEulerAngles = this.data.target.transform.localEulerAngles;
            this.HitTarget();
            // this.OnThunderstrike();
            // this.OnPuncture();
            this.OnRemove();

            // this.OnShock();
            return;
        }

        if (this.data.rotateSpeed == -1)
        {
            this.OnOrientation();
        }
        else if (this.data.rotateSpeed != 0)
        {
            this.transform.Rotate(this.rotateSpeed);
        }
        this.oldPos = this.transform.position;

        // this.OnChangeOrder();
        // this.UpdateSpeed();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnOrientation()
    {
        Vector2 targetDirection = new Vector2(transform.position.x - oldPos.x, transform.position.y - oldPos.y);

        // 计算当前物体朝向目标的角度（以度为单位）
        float angleToTarget = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg;

        // 获取当前物体的旋转
        // Quaternion currentRotation = transform.rotation;

        // 创建一个新的旋转，只设置Z轴（yaw）
        Quaternion targetRotation = Quaternion.Euler(0, 0, angleToTarget);

        // 平滑转向（可选）
        // transform.rotation = Quaternion.Slerp(currentRotation, targetRotation, Time.deltaTime * 5); // 5是平滑速度，可以根据需要调整
        transform.rotation = targetRotation;

    }
    protected override void HitTarget()
    {
        if (this.data.target == null)
        {
            return;
        }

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
        // this.AddHitEffect(this.data.target.gameObject, this.Data.vfx);
        this.AddHitEffect(FightMgr.Instance.data.enemyData.sceneContainer, this.data.vfx, vector3);


        HurtData val;


        BaseAttribute attribute = this.data.fromTarget.livingData;

        {
            val = FightValMgr.GetHurt(attribute, this.data.target.livingData);
            val.soundType = this.data.hitSound;

        }
        this.OnHurt(this.data.target, val);

        // this.data.target.ChangeHp(val);
        // this.OnAddBuff(this.Data.buffId, target);
        // Debug.Log("target:" + this.data.target.id + " hurt:" + val.hurtVal);
        // Debug.Log("critical:" + this.data.fromTarget2.BarbetteData.attribute.critical);
        this.OnSputterAtt();

        // if (this.data.sputterAttPer != 0)
        // {
        //     List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(this.data.targetCamp, vector3, this.data.sputterRange);
        //     int len = targets.Count;
        //     // BaseAttribute attribute2 = new BaseAttribute();
        //     // attribute2.att = this.data.sputterAtt;
        //     float per = this.data.sputterAttPer;
        //     for (int i = 0; i < len; i++)
        //     {
        //         target = targets[i];
        //         if (this.data.target.id == target.id)
        //         {
        //             continue;
        //         }
        //         val = FightValMgr.GetHurt(this.data.fromTarget.livingData, target.livingData);
        //         val.hurtVal *= per;
        //         // target.ChangeHp(val);
        //         this.OnHurt(target, val);
        //         // Debug.Log("分裂target:" + target.id + " hurt:" + val.hurtVal);
        //     }
        // }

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
        // base.HitTarget();
        // this.AddHitEffect(this.data.target.gameObject);


        // this.Hide();
        // this.Dispose();
    }

}