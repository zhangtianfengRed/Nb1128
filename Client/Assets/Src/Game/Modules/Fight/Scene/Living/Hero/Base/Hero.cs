using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-06 20:47
/// </summary>
public class Hero : BaseHero
{
    // public static Hero Instance;
    // protected float moveSpeed = 0.03f; // 从玩家配置文件里面读取;
    // protected float moveSpeed = 2f; // 从玩家配置文件里面读取;
    public EJobType jobType;
    protected Vector2 moveDir;
    // protected bool isStop;
    // private HeroEquipController equipController;
    // private MeshRenderer meshRenderer;
    // protected bool isMuster;//集合

    // protected bool isMouseDown;//鼠标按下
    // protected float musterLivingTime;//集合时间
    // protected float musterIntervalTime = 1.5f;//集合时间

    protected override void InitFun()
    {
        base.InitFun();
        // this.camp = ERoleCamp.A;
        // this.stateController.Init();
        // this.equipController = this.gameObject.AddComponent<HeroEquipController>();
        // this.equipController.Init();


        // attTime = this.ItemData.attSpeed;

        // Hero.Instance = this;
    }
    public override void Show()
    {
        this.UpdataAttribute();
        base.Show();

        // this.equipController.Show(this.ItemData);

        // this.OnReset();
    }
    public override void Hide()
    {
        base.Hide();
        
        // this.equipController.Hide();

        // FunctionUtils.SetLayerContainsChildren(this.transform, FightEnum.UILayer);

    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnUpdate(float deltaTime)
    {
        base.OnUpdate(deltaTime);
        // if (isMuster)
        // {
        //     this.musterLivingTime += deltaTime;
        //     if (Vector3.Distance(transform.position, musterPos) < 0.7f)
        //     {
        //         this.musterLivingTime = this.musterIntervalTime;
        //     }
        //     // GameLog.Log(Vector3.Distance(transform.position, musterPos));
        //     if (this.musterLivingTime >= this.musterIntervalTime)
        //     {
        //         this.isMuster = false;
        //         this.OnMouseButtonUp();
        //         // this.transform.position = this.transform.forward
        //         // musterPos
        //         return;

        //     }
        //     Vector3 newPosition = Vector3.MoveTowards(transform.position, musterPos, this.livingData.currMoveSpeed * deltaTime);
        //     this.rigid.MovePosition(newPosition);
        // }
    }
    // protected override void OnMove(float deltaTime)
    // {
    //     // base.OnMove(deltaTime);
    //     if (this.state == EFightRoleState.Die)
    //     {
    //         return;
    //     }
    //     // this.musterLivingTime += deltaTime;
    //     // if (Vector3.Distance(transform.position, musterPos) < 0.7f)
    //     {
    //         // transform.position = Vector3.MoveTowards(transform.position, target.position, speed * Time.deltaTime);
    //         // this.musterLivingTime = this.musterIntervalTime;
    //         // this.OnMouseButtonUp();

    //     }
    //     // GameLog.Log(Vector3.Distance(transform.position, musterPos));
    //     if (Vector3.Distance(transform.position, this.livingData.originPos) < 0.03f)
    //     // if (this.musterLivingTime >= this.musterIntervalTime)
    //     {
    //         // this.isMuster = false;
    //         // this.OnMouseButtonUp();
    //         // this.transform.position = this.transform.forward
    //         // this.rbody.MovePosition(this.livingData.originPos);
    //         this.transform.localEulerAngles = this.livingData.originRotation;
    //         this.SetState(EFightRoleState.Idle);
    //         TimeManager.Instance.Loop(this.ItemData.restoreHpInterval, 10, this.OnRestoreHp);
    //         // this.ItemData.isHoming = true;
    //         // if (this.jobType == EJobType.Priest)
    //         // {
    //         //     PropMgr.Instance.OnStartAutoPick();
    //         // }
    //         return;

    //     }
    //     // Vector3 newPosition = Vector3.MoveTowards(transform.position, musterPos, this.livingData.currMoveSpeed * 2 * deltaTime);
    //     // this.rbody.MovePosition(newPosition);
    //     // this.MoveMuster(this.livingData.originPos, deltaTime);
    //     base.OnMove(deltaTime);

    // }

    /// <summary>
    /// 
    /// </summary>
    // private void MovePosition(Vector2 inputVector)
    // {
    //     float deltaTime = Time.deltaTime;
    //     // float deltaTime = Time.fixedDeltaTime;
    //     // Vector2 currentPos = rbody.position;
    //     // float horizontalInput = Input.GetAxis("Horizontal");
    //     // float verticalInput = Input.GetAxis("Vertical");
    //     // Vector2 inputVector = new Vector2(horizontalInput, verticalInput);
    //     // inputVector = Vector2.ClampMagnitude(inputVector, 1);
    //     // Vector2 movement = inputVector * (this.livingData.currMoveSpeed + NumberUtils.GetRange(-0.4f, 0.4f));
    //     // Vector2 newPos = currentPos + movement * deltaTime;
    //     // newPos = currentPos;
    //     // Debug.Log(Vector2.Distance(newPos, this.musterPos));

    //     // if (Vector2.Distance(newPos, this.musterPos) > 0.2f)//回归原点
    //     {
    //         // newPos = Vector3.MoveTowards(currentPos, this.musterPos, this.livingData.currMoveSpeed * 2 * deltaTime);
    //     }
    //     // rbody.MovePosition(newPos);
    //     this.MoveMuster(this.musterPos, deltaTime);
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void MoveMuster(Vector3 vector3, float deltaTime)
    // {
    //     Vector3 newPosition = Vector3.MoveTowards(transform.position, vector3, this.livingData.currMoveSpeed * deltaTime);
    //     this.rbody.MovePosition(newPosition);
    // }
    // public virtual void OnChangeJoyStick(Vector2 dir)
    // {
    //     this.moveDir = dir;
    //     // if (this.isStop)
    //     // {
    //     //     return;
    //     // }
    //     if (dir == Vector2.zero)
    //     {
    //         return;
    //     }
    //     if (this.state == EFightRoleState.Die)
    //     {
    //         return;
    //     }
    //     // if (dir)
    //     // {
    //     //     return;
    //     // }
    //     // this.OnChangePos(dir, true);
    //     // this.move.Move(dir);
    //     // this.rigid.AddForce(dir, ForceMode.VelocityChange);
    //     // this.rigid.AddForce(dir * this.moveSpeed);
    //     // this.rigid.AddForce(dir);

    //     // this.rigid.velocity = dir * this.moveSpeed;

    //     // this.transform.position += new Vector3(dir.x, dir.y, 0) * this.moveSpeed;
    //     this.MovePosition(dir);
    //     this.OnChangeAngles(dir);
    //     this.OnChangeBarPos();
    //     this.OnChangeOrder();


    //     // this.OnUpdateProp();
    // }
    // public Vector3 GetCameraPos()
    // {
    //     Vector3 vector3 = this.transform.position;
    //     vector3.z = -10;
    //     return vector3;
    // }

    // public override void OnUpdateAttack(float deltaTime)
    // {
    //     base.OnUpdateAttack(deltaTime);

    //     this.ItemData.continuousTime += deltaTime;
    //     if (this.ItemData.continuousTime >= this.ItemData.continuousInterval)
    //     {
    //         this.ItemData.continuousTime = 0;
    //         this.OnBulletAttack();
    //         // this.barbetteData.attHurtStart = false;
    //         // this.AddBullet();
    //         GameLog.Log("释放技能");
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void SetMusterPos(Vector3 pos)
    // {
    //     this.musterPos = pos;

    // }
    /// <summary>
    /// 集合
    /// </summary>
    // public void OnMuster(Vector3 pos)
    // {
    //     // this.isMuster = true;
    //     this.musterPos = pos;
    //     this.musterLivingTime = 0;

    //     this.OnChangeAngles(this.musterPos - this.transform.position);
    //     this.SetState(EFightRoleState.Run);
    // }
    /// <summary>
    /// 拾取范围
    /// </summary>
    // public override Vector3 GetOriginPos()//原点
    // {
    //     return this.transform.position;
    // }

    /// <summary>
    /// 
    /// </summary>
    // public void OnMouseButtonDown()
    // {
    //     if (this.state == EFightRoleState.Die)
    //     {
    //         return;
    //     }
    //     // this.stateController.OnMove();
    //     // this.isMuster = false;
    //     // this.isMouseDown = true;
    //     this.SetTarget(null);
    //     // this.SetState(EFightRoleState.Idle);
    //     // this.state = EFightRoleState.WaitPlace;
    //     this.SetState(EFightRoleState.Manual);
    //     this.RemoveBar();
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void OnMouseButtonUp()
    // {
    //     // this.stateController.OnIdle();
    //     // this.isMouseDown = false;
    //     // this.musterLivingTime = 0;
    //     if (this.state == EFightRoleState.Manual)
    //         this.SetState(EFightRoleState.Run);


    // }
    protected override void OnAttack()
    {
        this.OnChangeAngles(this.target.transform.position - this.transform.position);
        base.OnAttack();
        // Debug.Log("OnAttack");
    }

    /// <summary>
    /// 
    /// </summary>
    // protected bool IsTarget()
    // {
    //     if (this.target == null || this.target.State == EFightRoleState.Die)
    //     {
    //         // this.SetState(EFightRoleState.Wait);
    //         this.SetTarget(null);
    //         this.SetState(EFightRoleState.Run);
    //         return true;
    //     }
    //     return false;
    // }
    // public override void SetState(EFightRoleState state)
    // {
    //     // if (this.isMouseDown)
    //     // {
    //     //     return;
    //     // }
    //     base.SetState(state);
    //     if (state == EFightRoleState.Run)
    //     {
    //         // if (this.state == EFightRoleState.Die)
    //         // {
    //         //     this.OnReset();
    //         // }
    //         // else
    //         // {
    //         // this.musterLivingTime = 0;
    //         // this.livingData.OnChangeMoveSpeedPer(1.1f);
    //         this.OnChangeAngles(this.livingData.originPos - this.transform.position);
    //         // this.ItemData.isHoming = false;
    //         // this.capsuleCollider2D
    //         // }
    //     }
    //     else
    //     {
    //         // TimeManager.Instance.RemoveTask(this.OnRestoreHp);
    //     }
    //     // this.capsuleCollider2D.enabled = false;
    // }
    /// <summary>
    /// 
    /// </summary>
    protected virtual HurtData OnHurt()
    {
        return null;
        // this.target.ChangeHp(20);
    }
    /// <summary>
    /// 回复血量
    /// </summary>
    // private void OnRestoreHp()
    // {
    //     this.lifeData.currHP += this.ItemData.restoreHp;
    //     if (this.lifeData.currHP >= this.lifeData.maxHP)
    //     {
    //         this.lifeData.currHP = this.lifeData.maxHP;
    //         this.RemoveBar();
    //         TimeManager.Instance.RemoveTask(this.OnRestoreHp);
    //         return;
    //     }
    //     if (this.lifeBar != null)
    //         this.lifeBar.SetHp(this.lifeData.currHP, this.lifeData.maxHP);
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void UpdataAttribute()
    // {
    //     this.lifeData.maxHP = this.livingData.hp * this.livingData.hpPer;
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void OnChangeEquip(EquipItemData itemData)
    // {
    //     // this.equipController.OnChangeEquip(itemData);
    //     this.AddEffect("Particles/Gain");
    //     this.UpdataAttribute();
    // }
    // public void OnEnterLevel()
    // {
    //     this.stateController.OnMove();
    //     this.stateController.OnChangeSpeed(0.5f);
    // }
    // public void OnEnterLevelOver()
    // {
    //     this.stateController.OnIdle();
    //     this.stateController.OnChangeSpeed(1);
    // }
}