using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-07 18:54
/// </summary>
public class BaseProp : BaseRole
{
    //
    protected BasePropData data;
    protected EFightRoleState state;
    protected BaseRole target;
    public BaseRole Target { get => target; set => target = value; }
    public EFightRoleState State { get => state; set => state = value; }
    public BasePropData Data { get => data; set => data = value; }

    public override void Init()
    {
        base.Init();
        this.name = "prop" + this.id;
    }
    public override void Show<T>(T t)
    {
        this.Data = t as BasePropData;
        base.Show(t);

        this.transform.position = this.Data.pos;
        this.OnIdle();
    }
    public override void Hide()
    {
        base.Hide();
        this.transform.DOKill();
        this.Dispose();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnIdle()
    {
        Vector3 pos = this.Data.pos + new Vector3(NumberUtils.GetRange(-0.7f, 0.7f), NumberUtils.GetRange(-0.1f, 0.1f), 0);
        this.transform.DOMove(pos, 0.5f);
    }
    /// <summary>
    /// 移动到目标
    /// </summary>
    protected virtual void OnMove(float deltaTime)
    {
        Vector3 tagetPos;
        tagetPos = this.GetPos(this.target.transform.position);

        if (Vector3.Distance(this.transform.position, tagetPos) < this.GetAttRange())
        {
            this.state = EFightRoleState.Die;
            return;
        }
        Vector2 dir = new Vector2(tagetPos.x - this.transform.position.x, tagetPos.y - this.transform.position.y);
        float r = Mathf.Atan2(dir.y, dir.x);

        float speed = this.Data.currMoveSpeed;
        // speed = FightMgr.Instance.GetSpeed(speed);
        float sx = speed * Mathf.Cos(r) * deltaTime + this.transform.position.x;
        float sy = speed * Mathf.Sin(r) * deltaTime + this.transform.position.y;
        float sz = this.transform.position.z;

        this.transform.position = new Vector3(sx, sy, sz);

        // float angle = this.ChangeAngle(r, dir.x, dir.y);
        // Debug.Log(angle);
        // transform.localEulerAngles = new Vector3(0, angle, 0);

        // base.OnMove(deltaTime);
        // this.OnChangeOrder();
    }
    protected virtual Vector3 GetPos(Vector3 to)
    {
        return to;
    }
    public float GetAttRange()
    {
        return 0.1f;
    }
    public virtual void SetTarget(BaseRole target)
    {
        this.target = target;
        // FortMgr.Instance.AddMonster(this);
        this.SetState(EFightRoleState.Die);

    }

    public virtual void SetState(EFightRoleState state)
    {
        this.state = state;
        // switch (state)
        // {
        //     case EFightRoleState.Idle:
        //         this.OnWait();
        //         break;
        //     case EFightRoleState.attack:
        //         this.OnAttack();
        //         break;
        //     case EFightRoleState.Run:
        //         this.OnMove();
        //         break;
        //     default:
        //         this.OnOther();
        //         break;
        // }
    }

    public virtual void OnUpdate(float deltaTime)
    {
    }
    public void OnUpdateWait(float deltaTime)
    {
        // this.OnUpdate(deltaTime);
    }
    public void OnUpdateMove(float deltaTime)
    {
        this.OnUpdate(deltaTime);
        this.OnMove(deltaTime);
    }
    public virtual void OnDie()
    {
        // this.Hide();
        this.OnFly();
    }
    protected virtual void OnFly()
    {
        this.Hide();
        // PropMgr.Instance.OnRemoveProp(this);
    }
}