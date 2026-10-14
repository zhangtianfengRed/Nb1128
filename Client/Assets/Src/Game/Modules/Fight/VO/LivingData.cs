using UnityEngine;

/// <summary>
/// 活物数据
/// 长工
/// 2022-10-26 17:24
/// </summary>
[System.Serializable]
public class LivingData : BaseLivingData
{
    // public float hp = 1000;
    public int RefId;
    public float currHP = 100;

    // public float att = 3;//攻击
    public float attRange = 0.6F;//攻击范围
    public float warnRange = 3.0F;//警戒范围
    public float lockTargetRange;//警戒范围
    // public float hpHeight = 0.6f;//血条高度
    public Vector3 originPos;//原点
    public Vector3 originRotation;//原点朝向
    public Vector3 originBodySize;//原始大小

    public ELivingType livingType;
    private int invincible;//无敌
    public EAttackType attType;//攻击类型
    public ETargetType targetType;//目标类型
    public int soundType;//音效类型
    public float bodyPer = 0;//体型百分比
    public FightBgItemData bgItemData;

    // RoundSkill 召唤表现（仅战斗内临时用，不参与配置/存档）
    public bool isRoundSkillSummon;
    public Vector3 roundSkillFromPos;

    // 技能表现锁（仅战斗内临时用，不参与配置/存档）
    // true 时将忽略外部（碰撞/索敌系统）对 SetTarget 的持续刷新，避免技能动作被打断
    public bool lockTargetBySkill;

    public override void Init()
    {
        base.Init();
        this.lockTargetRange = this.warnRange * 1.3f;
    }

    public void OnChangeInvincible(bool val)
    {
        this.invincible += val ? 1 : -1;
    }
    /// <summary>
    /// 是否无敌 true为无敌
    /// </summary>
    public bool IsInvincible()
    {
        return this.invincible != 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetBgItemData(FightBgItemData bgItemData)
    {
        if (this.bgItemData != null)
        {
            // this.bgItemData.isEmpty = false;
        }
        this.bgItemData = bgItemData;
        // if (bgItemData != null)
        //     bgItemData.isEmpty = true;
    }

    /// <summary>
    /// 
    /// </summary>
    public override void OnReset()
    {
        base.OnReset();
        this.invincible = 0;
        this.bodyPer = 0;
        this.lockTargetBySkill = false;
        // this.attPer = 0;
        // this.hpPer = 0;
    }

}