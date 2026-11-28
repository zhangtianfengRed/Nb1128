/// <summary>
/// 
/// 长工
/// 2023-10-17 16:48
/// </summary>
public class HurtData
{
    //伤害
    public BaseLiving sourceLiving;
    public float hurtVal;
    // public float currHurtVal;
    public EHurtType hurtType = EHurtType.Default;//伤害类型
    public EFloatType floatType;//飘字类型
    // public bool isParry;//是否物抗
    // public bool isAntispell;//是否魔抗
    public bool isCritical;//是否暴击
    /// <summary>
    /// 标记：是否来自“普攻”（用于按普攻次数计数，例如赵云龙胆）。
    /// </summary>
    public bool isBasicAttack;
    public bool isSplash;
    public bool reducedTargetHp;
    /// <summary>
    /// 普攻序号：同一次普攻动作（含溅射/多目标/多段）应携带相同序号。
    /// 用于避免“溅射/多目标”把一次普攻算多次。
    /// </summary>
    public int attackSerial;
    /// <summary>
    /// 标记：本次变更来自吸血等“二次治疗”，用于避免递归触发吸血/叠层等逻辑。
    /// </summary>
    public bool isSecondary;
    internal AffixRuntimeState pendingFirstHitAffix;
    internal string pendingFirstHitKey;
    // public float power;//力度
    public int soundType;//音效

    /// <summary>
    /// 伤害公式各中间参数快照，由 FightValMgr.GetPhysicsHurt 填充，供战斗日志使用。
    /// </summary>
    public DamageFormulaParams formulaParams;

    /// <summary>战斗日志：本条伤害/治疗由何规则产生（如词缀追溯、瞬时效果说明）。</summary>
    public string battleLogCause;

    /// <summary>
    /// 战斗日志：本次 HP 变化写入「属性变化」时的 changedBy（如「吸血」）。
    /// 若 <see cref="buffHpLogBuffName"/> 非空，则优先记为 Buff 结算行，本字段不参与该条。
    /// </summary>
    public string attributeChangeBy;

    /// <summary>
    /// 战斗日志：若非空，本次 currHP 变化记为「Buff」类型（结算），不与普通属性变化混用同一条分类。
    /// </summary>
    public string buffHpLogBuffName;

    public static HurtData Create(float hurtVal, BaseLiving sourceLiving, EFloatType floatType = EFloatType.Default)
    {
        return new HurtData()
        {
            hurtVal = hurtVal,
            sourceLiving = sourceLiving,
            floatType = floatType,
            isBasicAttack = false,
            attackSerial = 0

        };
    }
}
