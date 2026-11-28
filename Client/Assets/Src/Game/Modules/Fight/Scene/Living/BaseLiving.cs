using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
/// <summary>
/// 活物
/// 长工
/// 2023-08-17 11:45
/// </summary>
public class BaseLiving : BaseLife
{
    // public EMeteoriteStateType state;

    public LivingData livingData;

    protected float minZ;
    protected Vector3 speedVec;
    protected SortingGroup sortingGroup;
    // protected Rigidbody2D rBody;
    [SerializeField] protected BaseLiving target;
    public BaseLiving Target { get => target; set => target = value; }
    //
    // protected BaseAnimation livingAnimation;
    /** 禁用时间 */
    public float stopTime = 0;
    // private Material flashMaterial;
    // protected Material originalMaterial;
    protected BaseAnimator animator;
    protected BaseFlashWhiteMaterial flashWhite;
    //
    protected Transform body;
    private bool hasCachedOriginBodySize;
    private Vector3 cachedOriginBodySize;

    // ===== 更稳定的层级：yBucket 带滞回（避免贴得很近时因浮点/挤压导致层级来回跳）=====
    private bool hasStickyYBucket;
    private int stickyYBucket;
    private bool hasYSortBias;
    private float ySortBias;

    // 统一排序（FightMgr.UpdateLivingSorting）使用的“上一帧排序名次”，用于 y 很接近时保持稳定（避免并排同速走反复翻转）
    internal int lastStableSortRank = int.MinValue;
    internal bool hasLastStableSortRank = false;

    // 普攻序号：每次进入 Attack 状态自增，用于“按普攻次数计数”（避免溅射/多目标把一次普攻算多次）
    internal int attackSerial = 0;
    public int AttackSerial => attackSerial;
    // 攻塔冲锋前的后退阶段状态：每次重新锁定基地时重置，一次锁定只后退一段。
    private bool assaultRetreatStarted;
    private bool assaultRetreatFinished;
    private Vector2 assaultRetreatTargetPos;
    // 冲锋目标 x 随机偏移：每次锁定基地时随机，错开各小兵冲锋路线；可大于自爆判定圈 0.2，抵达偏移点后清零改朝真实基地。
    private float assaultTargetOffsetX;
    public BaseLiving LastDamageSource { get; private set; }

    public override void Init<T>(T vo)
    {
        base.Init();
        this.livingData = vo as LivingData;
        this.InitFun();

    }

    public override void Init()
    {
        base.Init();

        // this.livingData = new LivingData();
        this.InitFun();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void InitFun()
    {
        // this.lifeData.maxHP = this.livingData.hp * (this.livingData.hpPer + 1);
        // this.UpdataAttribute();
        // this.lifeData.hpHeight = this.livingData.hpHeight;

        // this.rBody = this.gameObject.GetComponent<Rigidbody2D>();
        // this.state = EFightRoleState.Idle;
        this.body = this.transform.Find("body");
        this.livingData.originPos = this.transform.position;
        if (this.body != null)
        {
            if (!hasCachedOriginBodySize)
            {
                cachedOriginBodySize = this.body.localScale;
                hasCachedOriginBodySize = true;
            }
            this.livingData.originBodySize = cachedOriginBodySize;
            this.body.localScale = cachedOriginBodySize;
            this.sortingGroup = this.body.GetComponent<SortingGroup>();
            if (this.sortingGroup == null)
            {
        this.sortingGroup = this.body.AddComponent<SortingGroup>();
            }
        }
        this.InitAnimation();

        // 设置显示名，供战斗日志标识单位
        if (this.livingData != null)
        {
            string displayName = this.gameObject.name;
            if (this.livingData is SoliderData sd && sd.Ref != null && !string.IsNullOrEmpty(sd.Ref.name))
                displayName = sd.Ref.name;
            this.livingData.DisplayName = displayName;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void InitAnimation()
    {
        // 兜底：部分 prefab/平台可能缺 Animator（或裁剪导致 controller 为空），此处不应直接 NRE。
        if (this.animator == null) return;
        this.animator.SetHeroData(this.livingData);
    }

    public override void Show()
    {
        base.Show();
        // this.livingData.OnReset();

        this.OnChangeOrder();
        // this.livingAnimation.Show();
    }
    public override void Hide()
    {
        base.Hide();
        // this.livingAnimation.Hide();


        // FightMgr.Instance.RemoveLife(this);
        this.target = null;
        this.LastDamageSource = null;
    }
    public override void OnReset()
    {
        // this.lifeData.currHP = this.lifeData.maxHP;
        this.UpdataAttribute();
        base.OnReset();
        this.OnResetEffect();
        this.LastDamageSource = null;
        // this.OnChangeOrder();


        // if (this.state == EFightRoleState.Die)
        // FightMgr.Instance.AddLife(this);

    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void UpdataAttribute()
    {
        this.lifeData.maxHP = this.livingData.hp;
    }
    public virtual void OnRevive()
    {
        this.animator.OnRevive();
    }
    public override void SetState(EFightRoleState state)
    {
        if (this.livingData != null && this.livingData.IsControlDisabled())
        {
            if (state == EFightRoleState.Attack || state == EFightRoleState.attackWait || state == EFightRoleState.Run)
            {
                state = EFightRoleState.Wait;
            }
        }
        base.SetState(state);
        switch (state)
        {
            case EFightRoleState.Idle:
            case EFightRoleState.Wait:
                this.OnWait();
                break;
            case EFightRoleState.Attack:
                this.OnAttack();
                break;
            case EFightRoleState.Run:
                this.OnMove();
                break;
            // case EFightRoleState.AttackMove:
            //     this.OnMove();
            //     break;
            default:
                // this.OnOther();
                break;
        }
    }
    public virtual void SetTarget(BaseLiving target)
    {
        this.target = target;

        // 每次重新锁定基地都开启一次新的后退周期；锁定只发生在 SetTarget 这一刻，移动过程中不会重复触发。
        if (target != null && target.livingData != null && target.livingData.livingType == ELivingType.Camp)
        {
            this.assaultRetreatStarted = false;
            this.assaultRetreatFinished = false;
            this.assaultTargetOffsetX = Random.Range(-EnemyData.TowerAssaultTargetOffsetX, EnemyData.TowerAssaultTargetOffsetX);
        }

        // this.SetState()
        // FortMgr.Instance.AddMonster(this);
        // this.rigid.MovePosition(target.transform.position);
    }

    /// <summary>
    /// 统一伤害入口：会触发英雄技能钩子（例如第N下必暴击、普攻附毒、普攻真实伤害等）。
    /// </summary>
    public void DealDamageTo(BaseLiving target, HurtData hurtData)
    {
        if (hurtData != null && hurtData.hurtVal > 0f && target is Solider soldier && soldier.IsShadowPhased)
        {
            hurtData.hurtVal = 0f;
            return;
        }
        if (target == null || hurtData == null)
        {
            return;
        }
        if (this.State == EFightRoleState.Die)
        {
            return;
        }

        // Unit 表支持“对基地伤害”单独配置：命中基地时优先使用该固定值。
        if (target.livingData != null && target.livingData.livingType == ELivingType.Camp)
        {
            if (this.livingData is SoliderData sd && sd.Ref != null && sd.Ref.damageToCamp > 0)
            {
                hurtData.hurtVal = sd.Ref.damageToCamp;
            }
        }

        // 造成伤害前
        var hooks = this.GetComponents<IFightDamageHook>();
        // 在进入事件链前快照 hurtVal，用于战斗日志还原"事件综合倍率"
        if (hurtData.formulaParams != null)
            hurtData.formulaParams.preEventHurtVal = hurtData.hurtVal;
        if (hooks != null)
        {
            for (int i = 0; i < hooks.Length; i++)
            {
                hooks[i].OnBeforeDealDamage(this, target, ref hurtData);
            }
        }
        if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            FightMgr.Instance.affixMgr.OnBeforeDealDamage(this, target, ref hurtData);
        }

        // 受击方减免/吸血/减疗等在 ChangeHp 内结算
        float hpBeforeHit = target.LifeData.currHP;
        target.ChangeHp(hurtData);
        hurtData.reducedTargetHp = target.LifeData.currHP < hpBeforeHit;
        FightMgr.Instance?.finalStarSkills.AfterNormalHit(this, target, hurtData);
        if (FightMgr.Instance != null)
        {
            FightMgr.Instance.TryTriggerGarbageTime(target, hurtData.hurtVal);
        }

        // 记录伤害日志（hurtData.formulaParams 由 FightValMgr 填充，hurtVal 为最终值）
        if (hurtData.hurtVal != 0 || hurtData.formulaParams != null)
        {
            FightStatisticsMgr.Instance.RecordRoundDamage(this, hurtData);
            string srcName = this.livingData != null ? this.livingData.DisplayName : this.gameObject.name;
            string tgtName = target.livingData != null ? target.livingData.DisplayName : target.gameObject.name;
            string srcCamp = this.Camp == ERoleCamp.A ? "我方" : "敌方";
            string tgtCamp = target.Camp == ERoleCamp.A ? "我方" : "敌方";
            var entry = new DamageLogEntry
            {
                sourceName = srcName,
                targetName = tgtName,
                unitName = srcName,
                sourceCamp = srcCamp,
                targetCamp = tgtCamp,
                finalDamage = hurtData.hurtVal,
                formulaParams = hurtData.formulaParams,
                isCritical = hurtData.isCritical,
                isSecondary = hurtData.isSecondary,
                floatType = hurtData.floatType,
                battleLogCause = hurtData.battleLogCause,
            };
            BattleLogger.LogDamage(entry);
        }

        // 造成伤害后
        if (hooks != null)
        {
            for (int i = 0; i < hooks.Length; i++)
            {
                hooks[i].OnAfterDealDamage(this, target, hurtData);
            }
        }
        if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            FightMgr.Instance.affixMgr.OnAfterDealDamage(this, target, hurtData);
        }
    }

    /// <summary>
    /// 移动到目标
    /// </summary>
    protected override void OnMove(float deltaTime)
    {

        this.OnChangeBarPos();
        // this.OnChangeOrder();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnMoveTarget(float deltaTime)
    {
        if (this.target == null)
        {
            return;
        }
        Vector3 tagetPos;
        tagetPos = this.GetPos(this.target.transform.position);
        this.OnMovePos(deltaTime, tagetPos);
        // if (Vector3.Distance(this.transform.position, tagetPos) < this.GetAttRange())
        // {
        //     this.SetState(EFightRoleState.Attack);
        //     return;
        // }
        // Vector2 dir = new Vector2(tagetPos.x - this.transform.position.x, tagetPos.y - this.transform.position.y);
        // float r = Mathf.Atan2(dir.y, dir.x);

        // float speed = this.livingData.currMoveSpeed;
        // float sx = speed * Mathf.Cos(r) * deltaTime;
        // float sy = speed * Mathf.Sin(r) * deltaTime;
        // Vector3 vector3 = new Vector3(sx, sy, 0);
        // this.rbody.MovePosition(vector3 + this.transform.position);

        // Vector3 newPosition = Vector3.MoveTowards(transform.position, tagetPos, this.livingData.currMoveSpeed * deltaTime);
        // this.rbody.MovePosition(newPosition);



        // float angle = this.ChangeAngle(dir.x, dir.y);
        // Debug.Log(angle);
        // transform.localEulerAngles = new Vector3(0, angle, 0);

        // base.OnMove(deltaTime);
        // this.OnChangeAngles(dir);
        // this.OnChangeBarPos();
        // this.OnChangeOrder();
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnMovePos(float deltaTime, Vector3 tagetPos)
    {
        // Vector2 dir = new Vector2(tagetPos.x - this.transform.position.x, tagetPos.y - this.transform.position.y);
        // float r = Mathf.Atan2(dir.y, dir.x);

        float speed = this.livingData.currMoveSpeed * deltaTime;
        // 清场后，胜方幸存小兵攻塔时全程加速：近塔 5.6 倍，远离防御塔时再提速至 6.8 倍。
        // 普通交战移动不受影响。
        if (this.target != null && this.target.livingData != null && this.target.livingData.livingType == ELivingType.Camp)
        {
            EnemyData enemyData = FightMgr.Instance != null && FightMgr.Instance.data != null
                ? FightMgr.Instance.data.enemyData
                : null;
            if (enemyData != null && enemyData.IsTowerAssaulting(this.Camp))
            {
                // 攻塔后撤/冲锋与播放倍速解耦：用真实帧间隔，倍速 1x/2x 下速度一致；暂停(timeScale=0)时不动。
                // 普通交战移动仍走 deltaTime（随倍速）。
                float unscaledDt = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
                // 冲锋先后退一小段拉开身位：后撤速度为基础移速 2 倍，退到位后才进入加速冲锋；每次锁定基地只后退一次。
                if (!this.assaultRetreatStarted)
                {
                    this.assaultRetreatStarted = true;
                    Vector2 awayDir = (Vector2)(this.transform.position - this.target.transform.position);
                    if (awayDir.sqrMagnitude < 0.0001f)
                    {
                        // 与基地完全重叠时按阵营兜底方向后退。
                        awayDir = this.Camp == ERoleCamp.A ? Vector2.left : Vector2.right;
                    }
                    else
                    {
                        awayDir = awayDir.normalized;
                    }
                    this.assaultRetreatTargetPos = (Vector2)this.transform.position + awayDir * EnemyData.TowerAssaultRetreatDistance;
                }
                if (!this.assaultRetreatFinished)
                {
                    float retreatSpeed = this.livingData.currMoveSpeed * EnemyData.TowerAssaultRetreatSpeedMultiplier * unscaledDt;
                    this.transform.position = Vector2.MoveTowards(this.transform.position, this.assaultRetreatTargetPos, retreatSpeed);
                    this.OnChangeOrder();
                    if (Vector2.Distance(this.transform.position, this.assaultRetreatTargetPos) < 0.01f)
                    {
                        this.assaultRetreatFinished = true;
                    }
                    return;
                }
                // 冲锋段：基础速度改用 unscaledDt（真实时间固定速率，不随倍速）；近塔 5.6 倍、远塔 6.8 倍不变。
                speed = this.livingData.currMoveSpeed * unscaledDt;
                float distanceToTower = Vector2.Distance(this.transform.position, this.target.transform.position);
                float distantThreshold = this.GetAttRange() * 4f;
                float speedMultiplier = distanceToTower > distantThreshold
                    ? EnemyData.DistantTowerAssaultMoveSpeedMultiplier
                    : EnemyData.TowerAssaultMoveSpeedMultiplier;
                speed *= speedMultiplier;
                // 冲锋目标加每兵随机 x 偏移（抵达偏移点后清除偏移改朝真实基地，可大于判定圈 0.2），错开进军路线。
                Vector3 chargePos = new Vector3(tagetPos.x + this.assaultTargetOffsetX, tagetPos.y, tagetPos.z);
                this.transform.position = Vector2.MoveTowards(this.transform.position, chargePos, speed);
                // 抵达偏移点后清除偏移：后续改朝真实基地移动，走进 0.2 自爆判定圈（偏移可大于判定圈）。
                if (Vector2.Distance(this.transform.position, chargePos) <= 0.05f)
                {
                    this.assaultTargetOffsetX = 0f;
                }
                this.OnChangeOrder();
                return;
            }
        }
        // speed = FightMgr.Instance.GetSpeed(speed);
        // float sx = speed * Mathf.Cos(r);
        // float sy = speed * Mathf.Sin(r);
        // float sz = this.transform.position.z;
        // Vector3 vector3 = new Vector3(sx, sy, 0);
        // this.transform.position += vector3;
        // this.rigid.velocity = new Vector3(sx, sy, 0) * 50;
        // this.rbody.MovePosition(vector3 + this.transform.position);
        this.transform.position = Vector2.MoveTowards(this.transform.position, tagetPos, speed);
        // this.OnChangeBarPos();
        this.OnChangeOrder();

    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnMovePos(float deltaTime)
    {
        // Vector2 dir = new Vector2(tagetPos.x - this.transform.position.x, tagetPos.y - this.transform.position.y);
        // float r = Mathf.Atan2(dir.y, dir.x);

        float speed = this.livingData.currMoveSpeed * deltaTime;
        // speed = FightMgr.Instance.GetSpeed(speed);
        // float sx = speed * Mathf.Cos(r);
        // float sy = speed * Mathf.Sin(r);
        // float sz = this.transform.position.z;
        Vector3 vector3 = new Vector3(speed, 0, 0);

        this.transform.position -= vector3;
        // this.rigid.velocity = new Vector3(sx, sy, 0) * 50;
        // this.rbody.MovePosition(vector3 + this.transform.position);
        // this.transform.position = vector3;
        // this.OnChangeBarPos();
        // this.OnChangeOrder();

    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnChangeOrder()
    {
        // 使用稳定排序：
        // - y：粗量化 + Floor + 滞回（hysteresis）降低临界抖动
        // - stableKey：打散同层级竞争（混入 camp，降低 A/B 碰撞概率）
        int campKey = (int)this.Camp; // A=0, B=1
        int stableKey = unchecked(this.id * 73856093) ^ unchecked(campKey * 19349663);

        float y = this.transform.position.y;
        // 更好的稳定方案：把 stableKey 变成 y 上的“极小偏移”，只用于 y 完全相等/极近时的稳定打散，
        // 保证：只要 y 有差异，排序一定以 y 为主，不会出现“y差异不大但被 stableKey 反转”的闪烁。
        if (!this.hasYSortBias)
        {
            this.hasYSortBias = true;
            float t = (Mathf.Abs(stableKey) % 1024) / 1023f; // [0,1]
            this.ySortBias = (t - 0.5f) * FightEnum.DefaultRoleYBiasEpsilon;
        }
        float yWithBias = y + this.ySortBias;
        float yScale = FightEnum.DefaultRoleYScale;
        float step = 1f / yScale;
        float hysteresis = step * FightEnum.DefaultRoleYHysteresisRatio;

        // raw bucket（不带滞回）
        int rawBucket = Mathf.FloorToInt(yWithBias * yScale + 0.0001f);
        if (!this.hasStickyYBucket)
        {
            this.hasStickyYBucket = true;
            this.stickyYBucket = rawBucket;
        }
        else if (rawBucket > this.stickyYBucket)
        {
            // y 变大（向“更靠上/更远”方向跨桶），需要超过边界 + hysteresis 才允许切换
            float threshold = (this.stickyYBucket + 1) * step + hysteresis;
            if (yWithBias >= threshold)
            {
                this.stickyYBucket = rawBucket;
            }
        }
        else if (rawBucket < this.stickyYBucket)
        {
            // y 变小（向“更靠下/更近”方向跨桶），需要低于边界 - hysteresis 才允许切换
            float threshold = this.stickyYBucket * step - hysteresis;
            if (yWithBias <= threshold)
            {
                this.stickyYBucket = rawBucket;
            }
        }

        int order = FightEnum.GetOrderStableFromYBucket(this.stickyYBucket, stableKey, FightEnum.DefaultRoleOrderLayer, FightEnum.DefaultRoleTieRange);
        this.OnChangeOrder(order);
    }
    public virtual void OnChangeOrder(int y)
    {
        // int order = 1000 - Mathf.CeilToInt(y * 100);
        // order -= order % 3;
        // if (order < 1)
        // {
        //     order = 1;
        // }
        // this.sortingGroup.sortingOrder = order;

        if (this.sortingGroup != null && this.sortingGroup.sortingOrder == y)
        {
            return;
        }
        this.sortingGroup.sortingOrder = y;

    }
    protected virtual void OnChangeAngles(Vector2 dir)
    {
        if (dir == Vector2.zero)
        {
            return;
        }
        Vector3 size = this.livingData.originBodySize;
        // 兜底：originBodySize 可能被错误翻转，统一取绝对值作为基准
        size.x = Mathf.Abs(size.x);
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
        this.body.localScale = size;
    }
    /// <summary>
    /// 攻击节点
    /// </summary>
    protected virtual void OnStartAttack()//
    {

    }

    /// <summary>
    /// 返回两个坐标点连线上的随机一点
    /// </summary>
    /// <param name="from"></param>
    /// <param name="to"></param>
    /// <returns></returns>
    protected virtual Vector3 GetPos(Vector3 to)
    {
        // Vector3 from = GameApp.Instance.mainCamera.transform.position;

        // Vector3 pos;// = Vector3.zero;
        // // float dis = Vector3.Distance(from, to);//计算距离
        // Vector3 vector = (to - from).normalized; //向量单位化
        // float rand = to.y / vector.y;
        // // // float rand = Random.Range(0, dis);//随机距离
        // pos = vector * rand; //得到新坐标
        // pos = to - pos; //使新的坐标点在 post1与 post2之间
        // return pos;
        // to.z = this.transform.position.z;
        return to;
    }
    // protected virtual float ChangeAngle(float changeX, float changeY)
    // {
    //     float angle = 0;
    //     if (changeX > 0)
    //     {
    //         angle = 180;
    //     }
    //     return angle;
    // }
    protected virtual void OnIdle()
    {
        this.OnChangeAnim(RoleActionType.idle);
    }
    protected virtual void OnAttack()
    {
        // 每次进入 Attack 状态，认为开始了一次新的“普攻动作”
        // 注意：真正伤害可能由动画事件触发（OnStartAttack），甚至同一次动画可能误触发多次；
        // 通过 attackSerial 可以把同一次普攻产生的多段伤害归一。
        attackSerial++;
        this.stopTime = this.livingData.currAttSpeed;

        this.OnChangeAnim(RoleActionType.attack);
    }
    protected virtual void OnMove()
    {
        this.OnChangeAnim(RoleActionType.walk);
    }
    protected virtual void OnWait()
    {
        this.OnChangeAnim(RoleActionType.idle);
    }
    protected virtual void OnHit()
    {
        this.OnChangeAnim(RoleActionType.hit);
    }
    protected virtual void OnOther()
    {
        // this.animator.Play(ERoleStateType.Idle.ToString());
    }
    protected virtual void OnDead()
    {
        this.OnChangeAnim(RoleActionType.die);
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnChangeAnim(RoleActionType actionType)
    {
        if (this.animator != null)
            this.animator.Play(actionType.ToString());
    }

    /// <summary>
    /// 播放自定义动画状态名（用于技能：跳跃/特殊攻击等）。
    /// </summary>
    public void PlayAnim(string animStateName)
    {
        if (string.IsNullOrEmpty(animStateName)) return;
        if (this.animator != null)
        {
            this.animator.Play(animStateName);
        }
    }
    protected virtual void OnNextAttack()
    {
        this.SetState(EFightRoleState.Attack);
    }
    public virtual void OnChangeAttSpeed()
    {
        this.animator?.OnChangeAttSpeed();
    }
    public virtual void OnChangeBody()
    {
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnUpdate(float deltaTime)
    {
        this.stopTime -= deltaTime;
        this.OnChangeBarPos();
        // this.OnChangeOrder();

    }

    public virtual void OnUpdateWait(float deltaTime)
    {
        this.OnUpdate(deltaTime);
    }
    public virtual void OnUpdateMove(float deltaTime)
    {
        this.OnUpdate(deltaTime);
        this.OnMove(deltaTime);
    }
    public virtual void OnUpdateAttack(float deltaTime)
    {
        this.OnUpdate(deltaTime);
        if (this.stopTime < 0)
        {
            // this.OnNextAttack();
        }
    }
    public virtual void OnUpdateAttackWait(float deltaTime)
    {
        this.OnUpdate(deltaTime);
        if (this.stopTime < 0)
        {
            // this.state = EFightRoleState.Wait;
            this.OnNextAttack();
        }
        // this.OnMoveTarget(deltaTime);
    }
    public override void ChangeHp(HurtData val)
    {
        // if (this.livingData.IsInvincible() && val.hurtVal > 0)
        // {
        //     // this.AddEffect("Particles/Invincible");
        //     return;
        // }
        base.ChangeHp(val);
        // if (this.state == EFightRoleState.Die)
        // {
        //     return;
        // }
        // SoundMgr.Instance.PlayByType(val.soundType);
        this.OnSound(val.soundType);
    }
    public virtual void OnMove(Vector3 targetPos, float speed)
    {
        this.transform.position = Vector3.MoveTowards(this.transform.position, targetPos, speed);
    }
    /// <summary>
    /// 获取攻击范围
    /// </summary>
    public virtual float GetAttRange()
    {
        return this.livingData.attRange;
    }

    // public virtual Vector3 GetOriginPos()//原点
    // {
    //     return this.livingData.originPos;
    // }
    public float GetAtt()//攻击
    {
        return this.livingData.att;
    }
    /// <summary>
    /// 是否被攻擊
    /// </summary>
    public virtual bool IsCanBeAtt()
    {
        return true;
    }
    public virtual bool IsCanAtt()    /// 是否能攻擊
    {
        if (this.livingData != null && this.livingData.IsControlDisabled())
        {
            return false;
        }
        return true;
    }
    public virtual Vector3 GetAttPos()//攻擊點
    {
        return this.body.Find("attPoint").position;
    }
    public virtual Vector3 GetHitPos()//受击点
    {
        return this.body.position;
        // return this.body.Find("hitPoint").position;
    }

    protected virtual void AddHitEffect()
    {
        if (this.flashWhite != null)
            this.flashWhite.AddHitEffect();
    }
    protected virtual void OnResetEffect()
    {
        if (this.flashWhite != null)
            this.flashWhite.OnResetEffect();
    }
    protected virtual void OnSound(int id)
    {
        SoundMgr.Instance.Play(id);
    }

    public virtual GameObject AddEffect(string url, bool isUp = true)
    {
        if (url == "") return null;
        // GameObject parent = this.body.gameObject;
        GameObject parent = this.gameObject;
        GameObject obj = UIMgr.Instance.AddPrefab(url, parent);
        // obj.GetComponent<SortingGroup>().sortingOrder = this.spriteRenderer.sortingOrder + (isUp ? 1 : -1);
        return obj;
    }
    public virtual GameObject AddUIEffect(string url, float removeTime)
    {
        GameObject parent = GameUI.Instance.sceneUI;
        GameObject obj = UIMgr.Instance.AddPrefab(url, parent);

        obj.transform.position = Vector3Utils.ScenesToUIPoint(this.transform.position);
        BaseFollowMove.Add<FollowMove2DTo3D>(obj, this.transform);
        TimeDestroy.Add(obj, removeTime);
        // obj.GetComponent<SortingGroup>().sortingOrder = parent.GetComponentInChildren<SortingGroup>().sortingOrder + 1;
        return obj;
    }

    public void SetLastDamageSource(BaseLiving source)
    {
        this.LastDamageSource = source;
    }
}
