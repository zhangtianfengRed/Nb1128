using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 冰霜箭
/// 长工
/// 2023-11-01 11:29
/// </summary>
public class IcearrowSkill : BaseSkill
{
    private float hurtIntervalTime = 0.3f;
    protected float hurtlivingTime;

    private BaseLiving target;//目标
    private GameObject effect;//飛行
    protected Vector3 targetPos;
    public float moveSpeed = 3;
    //
    private int hurtNumMax;
    private int hurtNum;
    // private SkillRef magicmasterSkill;
    // private Vector3 oldPos;//前一帧位置
    // private Vector3 rotateSpeed;//旋转

    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();
        // this.target = this.data.target;
        this.data.isSkill = true;
        // this.transform.position = this.data.fromTarget.transform.position;
        // this.targetPos = this.target.transform.position;

        // this.HitTarget();
        // this.effect = this.AddEffect("Particles/F_Ice_arrow", FightMgr.Instance.data.enemyData.sceneContainer);

        // this.OnHurt();
    }
    /// <summary>
    /// 
    /// </summary>
    // private ChainLightningSkillData GetData()
    // {
    //     return this.data as ChainLightningSkillData;
    // }
    public override void Hide()
    {
        base.Hide();
        if (this.effect != null)
        {
            Destroy(this.effect);
        }
    }
    // protected void Update()
    // {
    //     // base.Update();
    //     // this.OnMove(Time.deltaTime);
    //     this.hurtlivingTime += Time.deltaTime;
    //     if (this.hurtlivingTime > this.hurtIntervalTime)
    //     {
    //         this.hurtlivingTime = 0;
    //         this.OnHurt();
    //         this.hurtNum++;
    //         if (this.hurtNum >= this.hurtNumMax)
    //         {
    //             this.OnRemove();
    //         }
    //     }
    // }

    // protected virtual Vector3 GetPos(Vector3 to)
    // {
    //     to.z = this.transform.position.z;
    //     return to;
    // }
    // protected float GetAngle(float r, float changeX, float changeY)
    // {
    //     float angle = r * (180 / Mathf.PI);
    //     return angle - 90;
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void HitTarget()
    // {
    //     this.OnHurt();

    //     // SkillRef Ref = HeroMgr.Instance.GetHeroSkillByType(this.data.fromTarget.livingData as HeroData, ESkillType.Magicmaster);
    //     // if (Ref != null)
    //     // {
    //     //     this.hurtIntervalTime = Ref.para5 / 1000f;
    //     //     this.hurtNumMax = this.GetHurtNum(Ref);
    //     //     this.hurtNum = 1;
    //     // }
    //     // if (this.hurtNumMax == 0)
    //     //     this.OnRemove();
    // }
    /// <summary>
    /// 
    /// </summary>
    // private int GetHurtNum(SkillRef Ref)
    // {
    //     int val = 2;
    //     int range = NumberUtils.GetRange(0, 1000);
    //     int len = 4;
    //     int range2 = range;
    //     int[] paras = new int[4] { Ref.para1, Ref.para2, Ref.para3, Ref.para4 };
    //     for (int i = 0; i < len; i++)
    //     {
    //         if (range2 > paras[i])
    //         {
    //             range2 -= paras[i];
    //             val++;
    //         }
    //         else
    //         {
    //             break;
    //         }
    //     }
    //     GameLog.Log(Ref.chineseName + "随机数" + range + "次数" + val);
    //     return val;
    // }

    // public override void Hide()
    // {
    //     base.Hide();
    //     // Destroy(this.gameObject);
    // }
    // protected override void ShowFun()
    // {
    //     base.ShowFun();

    //     this.transform.position = this.data.startPos;
    //     this.targetPos = this.data.hurtPos;
    //     this.rotateSpeed = new Vector3(0, 0, this.data.rotateSpeed);

    // }

    // void Update()
    // {
    //     this.OnMove(Time.deltaTime);
    // }
    /// <summary>
    /// 
    /// </summary>
    // protected override void OnMove(float deltaTime)
    // {
    //     if (this.data == null)
    //     {
    //         return;
    //     }
    //     base.OnMove(deltaTime);
    // }
    // protected virtual void OnMove(float deltaTime) //移动到目标
    // {
    //     if (this.data == null || this.data.target == null)
    //     {
    //         this.OnRemove();
    //         return;
    //     }
    //     Vector3 targetPos;
    //     // if (this.data.target == null)
    //     // {
    //     targetPos = this.targetPos;
    //     // }
    //     // else
    //     // {
    //     //     targetPos = this.GetPos(this.data.target.transform.position);
    //     //     this.targetPos = targetPos;
    //     // }

    //     // Debug.Log("距离===" + Vector3.Distance(this.transform.position, targetPos));
    //     this.transform.position = Vector2.MoveTowards(this.transform.position, targetPos, this.data.moveSpeed * deltaTime);

    //     if (Vector2.Distance(this.transform.position, targetPos) < 0.1f)
    //     // if (this.transform.position.x - targetPos.x < 0.1f)
    //     {

    //         this.transform.position = targetPos;
    //         // this.transform.localEulerAngles = this.data.target.transform.localEulerAngles;
    //         this.HitTarget();
    //         this.OnRemove();
    //         return;
    //     }
    //     // Vector2 dir = new Vector2(targetPos.x - this.transform.position.x, targetPos.y - this.transform.position.y);
    //     // float r = Mathf.Atan2(dir.y, dir.x);

    //     // float speed = this.data.moveSpeed;
    //     // // speed = FightMgr.Instance.GetSpeed(speed);
    //     // float sx = speed * Mathf.Cos(r) * deltaTime + this.transform.position.x;
    //     // float sy = speed * Mathf.Sin(r) * deltaTime + this.transform.position.y;
    //     // float sz = this.transform.position.z;

    //     // this.transform.position = new Vector3(sx, sy, sz);

    //     // float speed = this.data.moveSpeed * deltaTime;
    //     // speed = FightMgr.Instance.GetSpeed(speed);
    //     // float sx = speed * Mathf.Cos(r);
    //     // float sy = speed * Mathf.Sin(r);
    //     // float sz = this.transform.position.z;
    //     // Vector3 vector3 = new Vector3(speed, 0, 0);

    //     // this.transform.position -= vector3;

    //     // float angle = this.ChangeAngle(r, dir.x, dir.y);
    //     // Debug.Log(angle);
    //     // transform.localEulerAngles = new Vector3(0, 0, angle);

    //     // this.OnOrientation();
    //     // if (this.data.rotateSpeed == -1)
    //     // {
    //     //     this.OnOrientation();
    //     // }
    //     // else if (this.data.rotateSpeed != 0)
    //     // {
    //     //     this.transform.Rotate(this.rotateSpeed);
    //     // }

    //     // this.OnChangeOrder();
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnOrientation()
    // {
    //     Vector2 targetDirection = new Vector2(transform.position.x - oldPos.x, transform.position.y - oldPos.y);

    //     // 计算当前物体朝向目标的角度（以度为单位）
    //     float angleToTarget = Mathf.Atan2(targetDirection.y, targetDirection.x) * Mathf.Rad2Deg;

    //     // 获取当前物体的旋转
    //     // Quaternion currentRotation = transform.rotation;

    //     // 创建一个新的旋转，只设置Z轴（yaw）
    //     Quaternion targetRotation = Quaternion.Euler(0, 0, angleToTarget);

    //     // 平滑转向（可选）
    //     // transform.rotation = Quaternion.Slerp(currentRotation, targetRotation, Time.deltaTime * 5); // 5是平滑速度，可以根据需要调整
    //     transform.rotation = targetRotation;
    //     this.oldPos = this.transform.position;

    // }

    // protected float ChangeAngle(float r, float changeX, float changeY)
    // {
    //     float angle = r * (180 / Mathf.PI);
    //     return angle - 90;
    // }

    /// <summary>
    /// 
    /// </summary>
    // protected virtual void OnChangeOrder()
    // {
    //     int order = 1000 - Mathf.CeilToInt(this.transform.position.y * 100);
    //     if (order < 1)
    //     {
    //         order = 1;
    //     }
    //     this.spriteRenderer.sortingOrder = order;
    // }
    // protected void HitTarget()
    // {

    //     if (this.data.target == null)
    //     {
    //         return;
    //     }
    //     // base.HitTarget();
    //     // this.AddHitEffect(this.data.target.gameObject);
    //     HurtData val = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData);
    //     // val.power = this.data.target.transform.position.x > this.data.fromTarget.transform.position.x ? -this.data.power : this.data.power;
    //     this.OnHurt(this.data.target, val);

    //     // this.data.target.ChangeHp(val);
    //     // if (this.data.Ref.vfx != "")
    //     //     this.data.target.AddEffect(this.data.vfx);
    //     // this.PlaySound();
    //     // this.Hide();
    //     // this.Dispose();
    // }
    // protected virtual void OnHurt(BaseLiving target, HurtData val)
    // {
    //     target.ChangeHp(val);
    //     this.OnAddBuff(this.data.Ref.BuffID, target);
    //     // foreach (var item in this.data.Ref)
    //     // {
    //     //     this.OnAddBuff(item, target);
    //     // }
    // }
    // protected virtual void OnAddBuff(int id, BaseLiving target)
    // {
    //     if (id == 0)
    //     {
    //         return;
    //     }
    //     BaseBuffData baseBuffData = BuffMgr.Instance.GetBuffData(id, target);
    //     BuffMgr.Instance.OnAddBuff(baseBuffData);
    //     Debug.Log(target.name + " 添加buff:" + id);
    // }

}