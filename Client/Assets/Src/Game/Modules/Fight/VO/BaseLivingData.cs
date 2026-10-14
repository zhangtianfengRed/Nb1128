using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-08-17 11:50
/// </summary>
public class BaseLivingData : BaseAttribute
{
    public BaseAttribute attributeAdd;//属性增加
    // public float attPer = 0;//攻击加成
    // public float spellattPer = 0;//法术强度加成

    /// <summary>
    /// 词缀百分比攻击加成（AddAttPercent）生效前的基础攻击力。
    /// 确保多个百分比加成做加法叠加（1+5%+10%），而非乘法（1.05*1.1）。
    /// 由 SetRef / UpdataAttribute 在词缀应用之前赋值。
    /// </summary>
    public int baseAtt;

    /// <summary>
    /// 单位显示名（由 BaseLiving.InitFun 赋值），供战斗日志使用。
    /// </summary>
    public string DisplayName = string.Empty;

    public float currMoveSpeed; //
    public float moveSpeed = 1.0f; //
    public float moveSpeedPer = 1; //移动百分比

    public float oldAttSpeed; //
    public float currAttSpeed; //
    public float attSpeed = 0.5f;//攻击间隔
    /// <summary>
    /// 与 currAttSpeed/attSpeed 同步的比值，供 Buff 等读取；勿直接改写。
    /// </summary>
    public float attSpeedPer = 1;
    /// <summary>
    /// 累计攻速加成（加算）。正值加快攻击。攻击间隔 = attSpeed / (1 + attSpeedBonus)。
    /// </summary>
    public float attSpeedBonus;
    // public float animationSpeed = 1f;//动画速度
    // public float criticalMultiplePer = 0; //暴击倍率加成
    public float skillRangePer = 1f; //技能范围比例

    public float attPer = 0;//攻击加成
    public float hpPer = 0;//血量增加
    public float acquirePer = 0;//吸血
    public float recoverHp = 0;//回血
    public float recoverTime = 9999;//回血
    public int reviveVal = 0;//复活
    public float reviveHpPer = 0f;//复活
    public float reboundPer = 0;//反伤

    /// <summary>
    /// 受治疗倍率（默认 1）。例如"减疗 50%"=> 0.5
    /// </summary>
    public float healTakenMul = 1f;

    /// <summary>
    /// 负面状态免疫计数（>0 代表免疫）。
    /// </summary>
    public int debuffImmune = 0;
    public int stunControl = 0;
    public int freezeControl = 0;

    /// <summary>
    /// 普攻真实伤害开关（用于吕布等）。
    /// </summary>
    public bool basicAttackTrueDamage = false;

    /// <summary>
    /// 普攻真实伤害是否忽略免伤 avoid（更强）。
    /// </summary>
    public bool basicAttackTrueIgnoreAvoid = false;

    /// <summary>
    /// 是否为英雄单位（来自 SoliderRef，战斗内词缀等统一读取）。
    /// </summary>
    public bool isHero;

    public BaseLivingData()
    {
        this.Init();
        this.attributeAdd = new BaseAttribute();
    }
    public virtual void Init()
    {
        this.currMoveSpeed = this.moveSpeed * this.moveSpeedPer;
        this.attSpeedBonus = 0f;
        this.RefreshCurrAttSpeed();
    }

    /// <summary>
    /// 设置基础攻击间隔（表/Ref），并按当前 attSpeedBonus 重算 currAttSpeed。
    /// </summary>
    public void SetBaseAttSpeed(float baseInterval)
    {
        this.attSpeed = baseInterval;
        this.RefreshCurrAttSpeed();
    }

    private void RefreshCurrAttSpeed()
    {
        float denom = Mathf.Max(0.001f, 1f + this.attSpeedBonus);
        this.currAttSpeed = this.attSpeed / denom;
        this.attSpeedPer = this.attSpeed > 0.0001f ? (this.currAttSpeed / this.attSpeed) : 1f;
    }

    /// <summary>
    /// val>0 加快攻击（与技能/词缀/战鼓等千分比正值一致）；val<0 减慢。
    /// </summary>
    public void OnChangeAttSpeedPer(float val)
    {
        float old = this.attSpeedBonus;
        this.attSpeedBonus += val;
        this.RefreshCurrAttSpeed();
        BattleLogger.LogAttributeChange(DisplayName, "attSpeedBonus", old, this.attSpeedBonus);
    }

    public void OnResetAttSpeedPer()
    {
        float old = this.attSpeedBonus;
        this.attSpeedBonus = 0f;
        this.RefreshCurrAttSpeed();
        BattleLogger.LogAttributeChange(DisplayName, "attSpeedBonus", old, this.attSpeedBonus);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMoveSpeedPer(float val)
    {
        float old = this.moveSpeedPer;
        this.moveSpeedPer += val;
        this.currMoveSpeed = this.moveSpeed * this.moveSpeedPer;
        BattleLogger.LogAttributeChange(DisplayName, "moveSpeedPer", old, this.moveSpeedPer);
    }
    /// <summary>
    /// 攻击加成
    /// </summary>
    public virtual void OnChangeAttPer(float val)
    {
        float old = this.attPer;
        this.attPer += val;
        BattleLogger.LogAttributeChange(DisplayName, "attPer", old, this.attPer);
    }
    /// <summary>
    /// 血量加成
    /// </summary>
    public virtual void OnChangeHpPer(float val)
    {
        float old = this.hpPer;
        this.hpPer += val;
        BattleLogger.LogAttributeChange(DisplayName, "hpPer", old, this.hpPer);
    }
    /// <summary>
    /// 吸血百分比
    /// </summary>
    public virtual void OnChangeAcquirePer(float val)
    {
        float old = this.acquirePer;
        this.acquirePer += val;
        BattleLogger.LogAttributeChange(DisplayName, "acquirePer", old, this.acquirePer);
    }
    /// <summary>
    /// 回血
    /// </summary>
    public virtual void OnChangeRecoverHp(float val, float val2)
    {
        float old = this.recoverHp;
        this.recoverHp += val;
        if (this.recoverTime > val2)
            this.recoverTime = val2;
        BattleLogger.LogAttributeChange(DisplayName, "recoverHp", old, this.recoverHp);
    }
    /// <summary>
    /// 复活
    /// </summary>
    public virtual void OnChangeRevivePer(int val, float val2)
    {
        float old = this.reviveVal;
        this.reviveVal = val;
        this.reviveHpPer = val2;
        BattleLogger.LogAttributeChange(DisplayName, "reviveVal", old, this.reviveVal);
    }
    /// <summary>
    /// 反伤
    /// </summary>
    public virtual void OnChangeReboundPer(float val)
    {
        float old = this.reboundPer;
        this.reboundPer += val;
        BattleLogger.LogAttributeChange(DisplayName, "reboundPer", old, this.reboundPer);
    }
    /// <summary>
    /// 技能范围比例
    /// </summary>
    public virtual void OnChangeSkillRangePer(float val)
    {
        float old = this.skillRangePer;
        this.skillRangePer += val;
        BattleLogger.LogAttributeChange(DisplayName, "skillRangePer", old, this.skillRangePer);
    }
    /// <summary>
    /// 暴击率
    /// </summary>
    public virtual void OnChangeCritical(int val)
    {
        float old = this.critical;
        this.critical += val;
        BattleLogger.LogAttributeChange(DisplayName, "critical", old, this.critical);
    }

    /// <summary>
    /// 暴击伤害倍率直接增减（单位：千分比整数，如 +500 = 暴击倍率从 2000 变为 2500 = 2.5 倍）。
    /// </summary>
    public virtual void OnChangeCriticalMultiple(int val)
    {
        float old = this.criticalMultiple;
        this.criticalMultiple += val;
        BattleLogger.LogAttributeChange(DisplayName, "criticalMultiple", old, this.criticalMultiple);
    }

    /// <summary>
    /// 物理攻击力直接增减（用于 Buff/词缀直接改 att 的场景）
    /// </summary>
    public virtual void OnChangeAtt(int val)
    {
        float old = this.att;
        this.att += val;
        BattleLogger.LogAttributeChange(DisplayName, "att", old, this.att);
    }

    /// <summary>
    /// 护甲直接增减（用于 Buff/词缀直接改 def 的场景，如毒降甲）
    /// </summary>
    public virtual void OnChangeDef(int val)
    {
        float old = this.def;
        this.def += val;
        BattleLogger.LogAttributeChange(DisplayName, "def", old, this.def);
    }

    /// <summary>
    /// 免伤系数直接增减
    /// </summary>
    public virtual void OnChangeAvoid(float val)
    {
        float old = this.avoid;
        this.avoid += val;
        BattleLogger.LogAttributeChange(DisplayName, "avoid", old, this.avoid);
    }

    public bool IsControlDisabled()
    {
        return this.stunControl > 0 || this.freezeControl > 0;
    }
    public virtual void OnReset()
    {
        // this.multiple = 1;
        // this.bodyPer = 1;
        // this.attPer = 0;
        // this.spellattPer = 0;
        // this.criticalMultiplePer = 0;
        this.attSpeedBonus = 0f;
        this.moveSpeedPer = 1;
        this.skillRangePer = 1f;
        this.currMoveSpeed = this.moveSpeed;
        this.RefreshCurrAttSpeed();

        this.attPer = 0;
        this.hpPer = 0;
        this.acquirePer = 0;
        this.recoverHp = 0;
        this.recoverTime = 9999;
        this.reviveVal = 0;
        this.reviveHpPer = 0;
        this.reboundPer = 0;
        this.healTakenMul = 1f;
        this.debuffImmune = 0;
        this.stunControl = 0;
        this.freezeControl = 0;
        this.basicAttackTrueDamage = false;
        this.basicAttackTrueIgnoreAvoid = false;
        this.isHero = false;
        this.attributeAdd.Clear();
    }
}
