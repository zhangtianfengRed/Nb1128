using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 弹力球
/// 长工
/// 2025-05-01 10:02
/// </summary>
public class TouchBallItem : BaseUI
{
    // protected float forceThreshold = 8f;//力 
    public TouchBallItemData itemData;
    protected Rigidbody2D rBody;
    protected Collider2D C2D;
    //
    private Vector3 originBodySize;
    private SortingGroup sortingGroup;
    private bool isStart;
    private float mass;

    public override void Init()
    {
        base.Init();
        this.rBody = this.gameObject.GetComponent<Rigidbody2D>();
        this.C2D = this.gameObject.GetComponent<Collider2D>();
        this.sortingGroup = this.gameObject.GetComponentInChildren<SortingGroup>();
        this.originBodySize = this.transform.localScale;
        this.mass = this.rBody.mass;
        this.OnStopRBody();
    }
    public override void Show<T>(T t)
    {
        this.itemData = t as TouchBallItemData;
        base.Show(t);
        this.OnChangeRb();
    }
    public override void Hide()
    {
        this.transform.DOKill();
        base.Hide();

        this.Dispose();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeRb()
    {
        if (this.itemData.isCollisionBuild)
        {
            this.rBody.mass = this.mass;
        }
        else
        {
            this.rBody.mass = 0;
        }
    }
    public void OnCollisionEnter2D(Collision2D collision)
    {
        // float minForceThreshold = 2;

        // return;
        if (collision.gameObject.layer == FightEnum.Building)
        {
            this.OnAddExp(collision);

            // Debug.Log(this.name + "==碰撞==" + collision.gameObject.name);
            // 获取碰撞的相对速度
            // Vector2 relativeVelocity = collision.relativeVelocity;

            // if (collision.gameObject.name == "1")
            // {
            //     this.OnHoming();
            //     return;
            // }
        }
        // else if (collision.gameObject.layer == FightEnum.Obstacle)
        // {
        //     this.OnCollisionObstacle(collision);
        // }

        // Rigidbody2D rb = this.rBody;
        // Vector3 newDirection = -this.rBody.velocity.normalized; // 直接反向
        // this.rBody.velocity = newDirection * this.itemData.currSpeed;
        // 获取法线方向
        // Vector2 normal = collision.contacts[0].normal;
        // Debug.Log("碰撞法线：" + normal);
        // Debug.Log("碰撞前速度：" + rb.velocity);

        // // 计算反射方向
        // Vector2 reflectDir = Vector2.Reflect(rb.velocity.normalized, normal);
        // rb.velocity = reflectDir * rb.velocity.magnitude;
        // Debug.Log("碰撞前速度：" + rb.velocity);

        // Debug.Log("碰撞后速度：" + reflectDir * rb.velocity.magnitude);

        this.OnChangeBallAngle(1, 5);
    }
    public void OnCollisionStay2D(Collision2D collision)
    {
        if (collision.gameObject.layer == FightEnum.Building)
        {
            // Debug.Log(this.name + "=在里面=" + collision.gameObject.name);
            this.OnAddExp(collision);
        }
        // else if (collision.gameObject.layer == FightEnum.Obstacle)
        // {
        //     this.OnCollisionObstacle(collision);
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCollisionObstacle(Collision2D collision)
    {
        // MineObstacleItem role = collision.collider.gameObject.GetComponent<MineObstacleItem>();
        // if (role != null)
        // {

        //     // role.OnChangeNum();
        //     if (collision.contacts.Length > 0)
        //         role.OnChangeNum(collision.contacts[0].point);
        // }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddExp(Collision2D collision)
    {
        BaseTouchBallDragItem role = collision.collider.transform.parent.parent.gameObject.GetComponent<BaseTouchBallDragItem>();
        if (!this.itemData.touchTimes.ContainsKey(role.id))
        {
            this.itemData.touchTimes[role.id] = 0;
        }
        float touchTime = this.itemData.touchTimes[role.id];
        if (touchTime + this.itemData.touchInterval > Time.time)
        {
            return;
        }
        this.itemData.touchTimes[role.id] = Time.time;

        if (role != null)
        {
            role.OnAddExp();
        }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeBallAngle(int min, int max)
    {

        // 1. 获取现有力的方向（假设为当前速度方向）
        Vector2 existingDirection = this.rBody.velocity.normalized;

        // 如果当前速度为0，可以指定一个默认方向（例如物体正前方）
        if (existingDirection == Vector2.zero)
        {
            existingDirection = transform.forward;
            // if (existingDirection == Vector2.zero)
            // {
            //     Debug.Log("当前速度为0，请检查代码。");
            //     this.OnAddForceByAngle(NumberUtils.GetRange(0, 360));
            // }
        }

        int angle = NumberUtils.GetRange(min, max);
        if (NumberUtils.GetSuccessProbability())
        {
            angle = -angle;
        }
        // 2. 计算左右 45 度的方向
        // Vector3 leftDirection = Quaternion.Euler(0, -angleOffset, 0) * existingDirection;
        Vector3 direction = RotateVector(existingDirection, angle);
        // 3. 施加额外的力
        // rb.AddForce(leftDirection * additionalForceMagnitude, ForceMode.Impulse);
        // this.rBody.AddForce(direction * this.itemData.currSpeed, ForceMode2D.Impulse);
        this.rBody.velocity = direction.normalized * this.itemData.currSpeed;

    }
    // 辅助方法：绕 Z 轴旋转向量
    private Vector2 RotateVector(Vector2 vector, float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector2(
            vector.x * cos - vector.y * sin,
            vector.x * sin + vector.y * cos
        );
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnAddForceByAngle(int angle)
    {
        float speed = this.itemData.currSpeed;

        Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
        // this.rBody.AddForce(direction.normalized * speed, ForceMode2D.Impulse);
        this.rBody.velocity = direction.normalized * speed;

    }
    void FixedUpdate()
    {
        if (!this.isStart) return;
        if (this.rBody.velocity.normalized == Vector2.zero)
        {
            // Debug.Log("当前速度为0，请检查代码。");
            // Debug.Log(transform.forward);
            this.OnAddForceByAngle(NumberUtils.GetRange(0, 360));
            return;
        }

        // 持续锁定速度大小
        this.rBody.velocity = this.rBody.velocity.normalized * this.itemData.currSpeed;
        this.OnCheckOut();
        this.OnChangeAngles(this.rBody.velocity.normalized);
    }
    protected virtual void OnChangeAngles(Vector2 dir)
    {
        if (dir == Vector2.zero)
        {
            return;
        }
        Vector3 size = this.originBodySize;
        if (dir.x < 0)
        {
            // this.transform.localEulerAngles = Vector3.zero;
            // this.transform.localScale = this.livingData.originBodySize

        }
        else
        {
            // this.transform.localEulerAngles = new Vector3(0, 179, 0);
            size.x = -size.x;
        }
        this.transform.localScale = size;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnCheckOut()
    {
        Vector2 pos = this.transform.localPosition;
        if (
            pos.x < -800 || pos.x > 800
             || pos.y < -500 || pos.y > 500)
        {
            TouchBallMgr.Instance.OnBallGoHome(this);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnAppear()
    // {
    //     int changeY = 300;
    //     this.C2D.enabled = false;
    //     Vector3 pos = this.transform.localPosition;
    //     pos.y += changeY;
    //     this.transform.localPosition = pos;
    //     pos.y -= changeY;
    //     float time = 0.2f;

    //     GameObject obj = UIMgr.Instance.AddPrefab("Effect/Merge", this.gameObject);
    //     this.transform.DOLocalMove(pos, time).OnComplete(() =>
    //     {
    //         this.OnStartRBody();
    //     }).SetDelay(0.5f);
    // }
    /// <summary>
    /// 出现
    /// </summary>
    public void OnAppear(Vector3 to, Vector3 from)
    {
        if (Vector3.zero == from)
        {
            this.transform.position = to;
            this.OnStartRBody();
            return;
        }
        this.sortingGroup.sortingOrder = 10;
        this.transform.position = from;
        float time = 0.5f;
        this.transform.DOMove(to, time).OnComplete(() =>
        {
            this.sortingGroup.sortingOrder = -1;
            this.OnStartRBody();
        });
    }
    /// <summary>           
    /// 
    /// </summary>
    private void OnStartRBody()
    {
        this.C2D.enabled = true;
        this.rBody.bodyType = RigidbodyType2D.Dynamic;
        // this.rBody.gravityScale = this.gScale;
        // float speed = this.forceThreshold;
        // Vector2 fixedForceDirection = this.startNormalized;
        int startAngle = NumberUtils.GetRange(0, 360);
        this.OnAddForceByAngle(startAngle);
        this.isStart = true;
        // this.isStartRBody = true;
        // this.rBody.gravityScale = this.gScale;

    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeSpeed(float bl)
    // {
    //     this.data.currSpeed
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnStopRBody()
    {
        this.isStart = false;
        this.C2D.enabled = false;
        // this.rBody.bodyType = RigidbodyType2D.Static;
        // this.rBody.Sleep();
        // this.rBody.gravityScale = 0;
    }

}