using UnityEngine;

/// <summary>
/// 战斗日志条目类型
/// </summary>
public enum EBattleLogType
{
    Damage,
    AttributeChange,
    Death,
    Buff,
}

/// <summary>
/// 伤害公式中间参数快照，用于事后还原完整公式
/// </summary>
public class DamageFormulaParams
{
    /// <summary>攻击方原始攻击力</summary>
    public int rawAtt;
    /// <summary>实际护甲（含体型加成）</summary>
    public float def;
    /// <summary>基础护甲（体型加成前，BASE_DEF * (1 + bodyPer)）</summary>
    public int baseDef;
    /// <summary>体型百分比</summary>
    public float bodyPer;
    /// <summary>护甲减免系数 = def / (200 + def)</summary>
    public float defReduce;
    /// <summary>免伤系数（defender.avoid）</summary>
    public float avoidReduce;
    /// <summary>克制关系加成值</summary>
    public float relationValue;
    /// <summary>是否命中暴击判定</summary>
    public bool isCriticalRoll;
    /// <summary>暴击倍率（千分比，2000 = 2x）</summary>
    public int criticalMultiple;
    /// <summary>是否命中闪避判定</summary>
    public bool dodgeRoll;
    /// <summary>伤害类型（普通/真实/强真实）</summary>
    public EHurtType hurtType;
    /// <summary>是否忽略护甲</summary>
    public bool ignoreDefenseReduce;
    /// <summary>是否忽略免伤</summary>
    public bool ignoreAvoidReduce;
    /// <summary>词缀持久 modifier 附加伤害倍率累加（如+远程伤害30%则为0.3）</summary>
    public float addMul;
    /// <summary>词缀持久 modifier 减伤倍率累加（如近战减伤30%则为0.3）</summary>
    public float reduceMul;
    /// <summary>进入 BeforeAttack 事件链之前的 hurtVal 快照（公式计算值），用于还原事件链综合倍率</summary>
    public float preEventHurtVal;
    /// <summary>本次结算中，持久词缀对攻防乘区（增伤/减伤）参与项的文字追溯</summary>
    public string persistentAffixMulTrace;

    public override string ToString()
    {
        if (dodgeRoll)
            return $"闪避 (att={rawAtt})";

        string critStr = isCriticalRoll
            ? $" × 暴击倍率({criticalMultiple / 1000f:F2})"
            : string.Empty;

        string defStr = ignoreDefenseReduce
            ? "护甲已忽略(真实伤害)"
            : $"defReduce={defReduce:F4}[def={def}/(200+{def})]";

        string avoidStr = ignoreAvoidReduce
            ? "免伤已忽略"
            : $"avoid={avoidReduce:F4}";

        string relStr = relationValue != 0
            ? $" × (1+关系={relationValue:F3})"
            : string.Empty;

        string hurtTypeStr = hurtType != EHurtType.Default
            ? $" [{hurtType}]"
            : string.Empty;

        return $"att={rawAtt} × (1-{avoidStr}) × (1-{defStr}){relStr}{critStr}{hurtTypeStr}";
    }
}

/// <summary>
/// 战斗日志基类
/// </summary>
public class BattleLogEntry
{
    public int id;
    /// <summary>战斗内时间（Time.time）</summary>
    public float timestamp;
    public string unitName;
    public EBattleLogType type;
}

/// <summary>
/// 伤害日志条目
/// </summary>
public class DamageLogEntry : BattleLogEntry
{
    public string sourceName;
    public string targetName;
    /// <summary>来源阵营："我方" 或 "敌方"（A=我方，B=敌方）</summary>
    public string sourceCamp;
    /// <summary>目标阵营："我方" 或 "敌方"</summary>
    public string targetCamp;
    /// <summary>最终生效伤害值（正数=扣血，负数=治疗）</summary>
    public float finalDamage;
    /// <summary>伤害公式各参数快照</summary>
    public DamageFormulaParams formulaParams;
    /// <summary>是否暴击</summary>
    public bool isCritical;
    /// <summary>是否来自二次伤害（如词缀附伤、斩杀附加等）</summary>
    public bool isSecondary;
    /// <summary>飘字类型</summary>
    public EFloatType floatType;
    /// <summary>与 <see cref="HurtData.battleLogCause"/> 对齐：词缀/技能等来源追溯</summary>
    public string battleLogCause;

    public string GetSummary()
    {
        string sec = isSecondary ? " [附伤]" : string.Empty;
        if (formulaParams == null)
            return $"{sourceName}({sourceCamp}) → {targetName}({targetCamp}): {finalDamage:F1}{sec}";
        string crit = isCritical ? " [暴击]" : string.Empty;
        return $"{sourceName}({sourceCamp}) → {targetName}({targetCamp}): {finalDamage:F1}{crit}{sec}";
    }

    public string GetFormulaDetail()
    {
        if (formulaParams == null)
        {
            string tail = string.IsNullOrEmpty(this.battleLogCause) ? string.Empty : "\n" + this.battleLogCause;
            return (isSecondary ? "[附伤] " : string.Empty) + $"最终伤害: {finalDamage:F1}" + tail;
        }

        if (formulaParams.dodgeRoll)
            return $"闪避！att={formulaParams.rawAtt} → 0";

        string defPart = formulaParams.ignoreDefenseReduce
            ? "(忽略护甲)"
            : $"(1 - defReduce={formulaParams.defReduce:F4} [def={formulaParams.def:F1}/(200+{formulaParams.def:F1})])";

        string avoidPart = formulaParams.ignoreAvoidReduce
            ? "(忽略免伤)"
            : $"(1 - avoid={formulaParams.avoidReduce:F4})";

        string relPart = formulaParams.relationValue != 0
            ? $" × (1 + 克制={formulaParams.relationValue:F3})"
            : string.Empty;

        string critPart = formulaParams.isCriticalRoll
            ? $" × 暴击({formulaParams.criticalMultiple / 1000f:F2}x)"
            : string.Empty;

        string bodyPart = formulaParams.bodyPer != 0
            ? $"  体型: bodyPer={formulaParams.bodyPer:F3}, baseDef={formulaParams.baseDef}\n"
            : string.Empty;

        string hurtTypePart = formulaParams.hurtType != EHurtType.Default
            ? $"  伤害类型: {formulaParams.hurtType}\n"
            : string.Empty;

        string mulPart = string.Empty;
        if (formulaParams.addMul != 0 || formulaParams.reduceMul != 0)
            mulPart = $" × (1 + 增伤={formulaParams.addMul:F3} - 减伤={formulaParams.reduceMul:F3})";

        string persistTracePart = string.Empty;
        if (!string.IsNullOrEmpty(formulaParams.persistentAffixMulTrace))
        {
            persistTracePart = "\n  [持久词缀乘区追溯]\n" + formulaParams.persistentAffixMulTrace;
        }

        // 计算事件链（瞬时词缀/英雄技能钩子）对 hurtVal 的净影响
        string instantPart = string.Empty;
        if (formulaParams.preEventHurtVal > 0f)
        {
            float expectedAfterPersistent = formulaParams.preEventHurtVal
                * (1f + formulaParams.addMul)
                * Mathf.Max(0f, 1f - formulaParams.reduceMul);
            float instantFactor = expectedAfterPersistent > 0f ? finalDamage / expectedAfterPersistent : 1f;
            if (Mathf.Abs(instantFactor - 1f) > 0.005f)
                instantPart = $" × 事件修正({instantFactor:F3}x)[来自瞬时词缀/技能钩子]";
        }

        string causePart = string.Empty;
        if (!string.IsNullOrEmpty(this.battleLogCause))
        {
            causePart = "\n" + this.battleLogCause;
        }

        return $"{hurtTypePart}{bodyPart}" +
               $"  公式: {formulaParams.rawAtt} × {avoidPart} × {defPart}{relPart}{critPart}{mulPart}{instantPart}{persistTracePart}\n" +
               $"  最终伤害: {finalDamage:F1}{causePart}";
    }
}

/// <summary>
/// 属性变化日志条目
/// </summary>
public class AttributeChangeLogEntry : BattleLogEntry
{
    /// <summary>属性名（如 "att"、"currHP"、"attSpeedBonus" 等）</summary>
    public string attrName;
    public float oldValue;
    public float newValue;
    /// <summary>变化来源描述（如 Buff 名、词缀名等）</summary>
    public string changedBy;

    public string GetSummary()
    {
        float delta = newValue - oldValue;
        string sign = delta >= 0 ? "+" : string.Empty;
        return $"{unitName}.{attrName}: {oldValue:F2} → {newValue:F2} ({sign}{delta:F2}){(string.IsNullOrEmpty(changedBy) ? "" : $" [{changedBy}]")}";
    }
}

/// <summary>
/// Buff 日志子类型
/// </summary>
public enum EBuffLogKind
{
    Apply,
    HpTick,
    Remove,
}

/// <summary>
/// Buff 相关日志（施加 / 结算 HP / 移除），与属性变化、伤害分开展示。
/// </summary>
public class BuffLogEntry : BattleLogEntry
{
    public EBuffLogKind buffKind;
    public string buffName;
    public string targetName;
    public string sourceName;
    /// <summary>仅 HpTick：变化前 HP</summary>
    public float hpBefore;
    /// <summary>仅 HpTick：变化后 HP</summary>
    public float hpAfter;

    public string GetSummary()
    {
        switch (buffKind)
        {
            case EBuffLogKind.Apply:
                return string.IsNullOrEmpty(sourceName)
                    ? $"施加 {buffName} → {targetName}"
                    : $"施加 {buffName} → {targetName} (来源:{sourceName})";
            case EBuffLogKind.HpTick:
            {
                float d = hpAfter - hpBefore;
                string sign = d >= 0 ? "+" : string.Empty;
                return $"{buffName} 结算 HP {hpBefore:F1}→{hpAfter:F1} ({sign}{d:F1})";
            }
            case EBuffLogKind.Remove:
                return $"移除 {buffName} @ {targetName}";
            default:
                return $"{buffName} {targetName}";
        }
    }
}

/// <summary>
/// 死亡日志条目
/// </summary>
public class DeathLogEntry : BattleLogEntry
{
    public string killerName;
}
