using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
/// <summary>
/// 跟踪子弹
/// 长工
/// 2022-10-03 16:11
/// </summary>
public class TrackBullet : BaseIconBullet
{
    // protected SortingGroup spriteRenderer;
    private Vector3 oldPos;//前一帧位置
    private Vector3 rotateSpeed;//旋转

    public override void Init()
    {
        base.Init();
        // this.name = "Bullet" + this.id;
        // this.spriteRenderer = this.gameObject.GetComponent<SortingGroup>();
        // if (this.spriteRenderer == null)
        // {
        //     this.spriteRenderer = this.gameObject.AddComponent<SortingGroup>();
        // }
    }
    public override void Hide()
    {
        base.Hide();
        // Destroy(this.gameObject);
    }
    protected override void ShowFun()
    {
        base.ShowFun();

        this.transform.position = this.data.startPos;
        this.targetPos = this.data.hurtPos;
        this.rotateSpeed = new Vector3(0, 0, this.data.rotateSpeed);
        this.oldPos = this.transform.position; // 复用兜底：避免朝向计算使用上一发子弹残留的 oldPos

    }

    void Update()
    {
        this.OnMove(Time.deltaTime);
    }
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
    protected virtual void OnMove(float deltaTime) //移动到目标
    {
        if (this.data == null || this.data.target == null)
        {
            this.OnRemove();
            return;
        }
        Vector3 targetPos;
        // if (this.data.target == null)
        // {
        targetPos = this.targetPos;
        // }
        // else
        // {
        //     targetPos = this.GetPos(this.data.target.transform.position);
        //     this.targetPos = targetPos;
        // }

        // Debug.Log("距离===" + Vector3.Distance(this.transform.position, targetPos));
        this.transform.position = Vector2.MoveTowards(this.transform.position, targetPos, this.data.moveSpeed * deltaTime);

        if (Vector2.Distance(this.transform.position, targetPos) < 0.1f)
        // if (this.transform.position.x - targetPos.x < 0.1f)
        {

            this.transform.position = targetPos;
            // this.transform.localEulerAngles = this.data.target.transform.localEulerAngles;
            this.HitTarget();
            this.OnRemove();
            return;
        }
        // Vector2 dir = new Vector2(targetPos.x - this.transform.position.x, targetPos.y - this.transform.position.y);
        // float r = Mathf.Atan2(dir.y, dir.x);

        // float speed = this.data.moveSpeed;
        // // speed = FightMgr.Instance.GetSpeed(speed);
        // float sx = speed * Mathf.Cos(r) * deltaTime + this.transform.position.x;
        // float sy = speed * Mathf.Sin(r) * deltaTime + this.transform.position.y;
        // float sz = this.transform.position.z;

        // this.transform.position = new Vector3(sx, sy, sz);

        // float speed = this.data.moveSpeed * deltaTime;
        // speed = FightMgr.Instance.GetSpeed(speed);
        // float sx = speed * Mathf.Cos(r);
        // float sy = speed * Mathf.Sin(r);
        // float sz = this.transform.position.z;
        // Vector3 vector3 = new Vector3(speed, 0, 0);

        // this.transform.position -= vector3;

        // float angle = this.ChangeAngle(r, dir.x, dir.y);
        // Debug.Log(angle);
        // transform.localEulerAngles = new Vector3(0, 0, angle);

        // this.OnOrientation();
        if (this.data.rotateSpeed == -1)
        {
            this.OnOrientation();
        }
        else if (this.data.rotateSpeed != 0)
        {
            this.transform.Rotate(this.rotateSpeed);
        }

        this.OnChangeOrder();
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
        this.oldPos = this.transform.position;

    }

    /// <summary>
    /// 返回两个坐标点连线上的随机一点
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <returns></returns>
    protected virtual Vector3 GetPos(Vector3 to)
    {
        to.z = this.transform.position.z;
        return to;
    }
    protected float ChangeAngle(float r, float changeX, float changeY)
    {
        float angle = r * (180 / Mathf.PI);
        return angle - 90;
    }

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
    protected override void HitTarget()
    {

        if (this.data.target == null)
        {
            return;
        }
        // base.HitTarget();
        // this.AddHitEffect(this.data.target.gameObject);
        HurtData val;
        if (this.data.fromTarget != null && this.data.fromTarget.livingData != null && this.data.fromTarget.livingData.basicAttackTrueDamage)
        {
            EHurtType ht = this.data.fromTarget.livingData.basicAttackTrueIgnoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData, ht);
        }
        else
        {
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData);
        }
        val.soundType = this.data.hitSound;

        // val.sourceLiving = this.data.fromTarget;
        // val.power = this.data.target.transform.position.x > this.data.fromTarget.transform.position.x ? -this.data.power : this.data.power;
        // this.data.target.ChangeHp(val);
        this.OnSputterAtt();
        this.OnHurt(this.data.target, val);
        if (this.data.vfx != "")
            this.data.target.AddEffect(this.data.vfx);
        this.PlaySound();
        // this.Hide();
        // this.Dispose();
    }
}