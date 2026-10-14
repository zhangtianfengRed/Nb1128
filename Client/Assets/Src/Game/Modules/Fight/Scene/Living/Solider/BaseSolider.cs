using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-04 11:14
/// </summary>
public class BaseSolider : BaseMonster
{
    // 仅在攻击/攻击等待阶段生效的“强制散开”参数（低成本、无需寻路/占位）
    // 注意：这些值来自 Global 表（tb_global_ref.json），para 建议按 /1000 缩放存储浮点。
    private const int GLOBAL_ATTACK_SEPARATION_RADIUS_MAX = 1000026;           // 0.280
    private const int GLOBAL_ATTACK_SEPARATION_RADIUS_PER_ATT_RANGE = 1000027; // 0.450
    private const int GLOBAL_ATTACK_SEPARATION_SPEED = 1000028;                // 1.200
    private const int GLOBAL_ATTACK_SEPARATION_MAX_STEP = 1000029;             // 0.060

    //
    private float currRecoverTime;
    private Vector3 tfSize;

    protected override void InitFun()
    {
        base.InitFun();
        this.sortingGroup.sortingOrder = 10;
        this.tfSize = this.transform.localScale;
        // this.sortingGroup = this.transform.Find("body").gameObject.AddComponent<SortingGroup>();
        // this.OnWait();
    }
    public override void OnUpdateAttackWait(float deltaTime)
    {
        this.OnUpdate(deltaTime);
        if (this.stopTime < 0)
        {
            // this.state = EFightRoleState.Wait;
            this.OnNextAttack();
            return;
        }
        if (this.target == null)
        {
            // this.SetState(EFightRoleState.Wait);
            return;
        }
        if (this.target.State == EFightRoleState.Die)
        {
            this.target = null;
            // this.SetState(EFightRoleState.Wait);
            return;
        }

        // 攻击中强制散开（不切换到 Run，不算追击移动，只做站位微调）
        this.ApplyAttackSeparation(deltaTime);

        if (!this.IsKillTarget())
        {
            this.OnMoveTarget(deltaTime);
        }

        // this.OnMoveTarget(deltaTime);
    }

    public override void OnUpdateAttack(float deltaTime)
    {
        base.OnUpdateAttack(deltaTime);
        // 攻击动画阶段也允许轻微散开，避免多人站位完全重叠
        this.ApplyAttackSeparation(deltaTime);
    }

    protected override float GetAttackRangeComp()
    {
        // 与散开半径一致的距离补偿：避免被挤开后频繁触发追击/回拉
        return this.GetAttackSeparationRadius();
    }

    private float GetAttackSeparationRadius()
    {
        float radiusMax = PlayerMgr.Instance.GetGlobalVal(GLOBAL_ATTACK_SEPARATION_RADIUS_MAX) / 1000f;
        float radiusPer = PlayerMgr.Instance.GetGlobalVal(GLOBAL_ATTACK_SEPARATION_RADIUS_PER_ATT_RANGE) / 1000f;
        float r = this.GetAttRange() * radiusPer;
        if (r > radiusMax) r = radiusMax;
        return r;
    }

    private void ApplyAttackSeparation(float deltaTime)
    {
        if (this.state != EFightRoleState.Attack && this.state != EFightRoleState.attackWait)
        {
            return;
        }
        if (deltaTime <= 0)
        {
            return;
        }
        // 攻击大本营时不散开（避免被推离导致“打基地抖动/漏打”）
        if (this.target != null && this.target.livingData != null && this.target.livingData.livingType == ELivingType.Camp)
        {
            return;
        }

        var data = FightMgr.Instance?.data;
        if (data == null)
        {
            return;
        }
        var allies = this.Camp == ERoleCamp.A ? data.livingsA : data.livingsB;
        if (allies == null || allies.Count <= 1)
        {
            return;
        }

        float minDist = this.GetAttackSeparationRadius();
        if (minDist <= 0.001f)
        {
            return;
        }

        Vector2 pos = this.transform.position;
        Vector2 push = Vector2.zero;
        int len = allies.Count;
        for (int i = 0; i < len; i++)
        {
            var other = allies[i];
            if (other == null || other == this)
            {
                continue;
            }
            if (other.State == EFightRoleState.Die)
            {
                continue;
            }
            // 只在“我方攻击时”做推开；被推对象不要求也在攻击状态，低成本即可
            Vector2 oPos = other.transform.position;
            Vector2 diff = pos - oPos;
            float d = diff.magnitude;
            if (d < 0.0001f || d >= minDist)
            {
                continue;
            }
            // 越近推力越大
            float w = (minDist - d) / minDist;
            push += (diff / d) * w;
        }

        if (push == Vector2.zero)
        {
            return;
        }

        Vector2 dir = push.normalized;
        float speed = PlayerMgr.Instance.GetGlobalVal(GLOBAL_ATTACK_SEPARATION_SPEED) / 1000f;
        float maxStep = PlayerMgr.Instance.GetGlobalVal(GLOBAL_ATTACK_SEPARATION_MAX_STEP) / 1000f;
        float step = speed * deltaTime;
        if (step > maxStep) step = maxStep;

        this.transform.position += new Vector3(dir.x * step, dir.y * step, 0);
        this.OnChangeOrder();
    }

    public override void ChangeHp(HurtData val)
    {
        base.ChangeHp(val);
        if (this.State == EFightRoleState.Die)
        {
            this.OnRevive();
            return;
        }
        // this.OnSound(val.soundType);
        if (val.sourceLiving.State == EFightRoleState.Die)
        {
            return;
        }
        if (val.hurtVal <= 0) return;
        // BaseLiving sourceLiving = val.sourceLiving;

        // if (val.hurtType == EHurtType.Default)//反伤
        // {
        //     HurtData hurtData = new HurtData();
        //     hurtData.hurtType = EHurtType.Rebound;
        //     hurtData.hurtVal = this.livingData.reboundPer * sourceLiving.livingData.att;
        //     if (hurtData.hurtVal > sourceLiving.LifeData.currHP)
        //     {
        //         hurtData.hurtVal = sourceLiving.LifeData.currHP - 1;
        //     }
        //     hurtData.sourceLiving = this;
        //     sourceLiving.ChangeHp(hurtData);
        // }
        // if (sourceLiving.livingData.acquirePer > 0)//吸血
        // {
        //     HurtData hurtData = new HurtData();
        //     // hurtData.hurtType = EHurtType.Default;
        //     hurtData.sourceLiving = this;
        //     hurtData.hurtVal = -sourceLiving.livingData.acquirePer * val.hurtVal;
        //     hurtData.floatType = EFloatType.JiaXue;
        //     sourceLiving.ChangeHp(hurtData);
        // }
    }
    protected override void OnUpdate(float val)
    {
        base.OnUpdate(val);
        this.OnRecoverHp(val);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRecoverHp(float val)
    {

        if (this.livingData.recoverHp == 0) return;
        this.currRecoverTime += val;
        if (this.currRecoverTime >= this.livingData.recoverTime)
        {
            HurtData hurtData = HurtData.Create(-this.livingData.recoverHp, this, EFloatType.JiaXue);
            this.ChangeHp(hurtData);
            this.currRecoverTime = 0;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnRevive()
    {
        if (this.livingData.reviveVal == 0) return;
        if (NumberUtils.GetSuccessProbability(this.livingData.reviveVal))
        {
            this.target = null;
            this.SetState(EFightRoleState.Wait);
            this.lifeData.currHP = this.lifeData.maxHP * this.livingData.reviveHpPer;
            base.OnRevive();
            // 复活时重置朝向，避免复用/死亡时翻转残留
            if (this.Camp == ERoleCamp.A)
            {
                this.OnChangeAngles(Vector2.right);
            }
            else
            {
                this.OnChangeAngles(Vector2.left);
            }
            // this.Show();
            // this.OnReset();
        }
    }
    public override void UpdataAttribute()
    {
        this.lifeData.currHP = this.lifeData.maxHP = this.livingData.hp;
        this.OnChangeAttSpeed();

        // this.bod
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnChangeBody()
    {
        this.transform.localScale = (this.tfSize) * (this.livingData.bodyPer + 1f);
    }
    // public override void OnStartFight()
    // {

    //     base.OnStartFight();

    // }

}