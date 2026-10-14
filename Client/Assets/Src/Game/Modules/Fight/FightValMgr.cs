using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-17 10:13
/// </summary>
public class FightValMgr
{
    /// <summary>
    /// 基础体型
    /// </summary>
    private const int BASE_BODY_SIZE = 100;
    /// <summary>
    /// 基础护甲
    /// </summary>
    private const int BASE_DEF = 100;

    /// <summary>
    /// 获取伤害 
    /// </summary>
    public static HurtData GetHurt(BaseAttribute attacker, BaseAttribute defender)
    {
        // BaseAttribute newAttribute = FightValMgr.GetAttributeByMultiple(attacker);
        // BaseAttribute newdefender = FightValMgr.GetAttributeByMultiple(defender);
        BaseAttribute newAttribute = attacker;
        BaseAttribute newdefender = defender;

        float val;
        HurtData hurtData = new HurtData();
        val = FightValMgr.GetPhysicsHurt(newAttribute, newdefender, hurtData);
        hurtData.hurtVal = val;
        return hurtData;
    }

    /// <summary>
    /// 获取伤害（支持真实伤害等类型）。
    /// </summary>
    public static HurtData GetHurt(BaseAttribute attacker, BaseAttribute defender, EHurtType hurtType)
    {
        BaseAttribute newAttribute = attacker;
        BaseAttribute newdefender = defender;

        HurtData hurtData = new HurtData();
        hurtData.hurtType = hurtType;

        bool ignoreDef = (hurtType == EHurtType.True || hurtType == EHurtType.TrueIgnoreAvoid);
        bool ignoreAvoid = (hurtType == EHurtType.TrueIgnoreAvoid);
        float val = FightValMgr.GetPhysicsHurt(newAttribute, newdefender, hurtData, ignoreDef, ignoreAvoid);
        hurtData.hurtVal = val;
        return hurtData;
    }

    /// <summary>
    /// 对已计算好的伤害强制暴击（用于"第N下必暴击"）。
    /// - 不覆盖闪避（伤害为0则不处理）
    /// - 不重复乘暴击（已暴击则不处理）
    /// </summary>
    public static void ForceCritical(BaseAttribute attacker, HurtData hurtData)
    {
        if (hurtData == null) return;
        if (hurtData.hurtVal <= 0) return;
        if (hurtData.isCritical) return;
        hurtData.hurtVal *= attacker.criticalMultiple / 1000f;
        hurtData.isCritical = true;
        hurtData.floatType = EFloatType.BaoJi;
        // 同步补充公式参数中的暴击标记
        if (hurtData.formulaParams != null)
        {
            hurtData.formulaParams.isCriticalRoll = true;
            hurtData.formulaParams.criticalMultiple = attacker.criticalMultiple;
        }
    }
    // public static HurtData GetHurt(int att, BaseAttribute defender)
    // {
    //     BaseAttribute newdefender = defender;

    //     float val;
    //     HurtData hurtData = new HurtData();
    //     // if (!FightValMgr.isParry(newAttribute, newdefender))
    //     // {
    //     val = FightValMgr.GetPhysicsHurt(att, newdefender, hurtData);
    //     // hurtData.hurtType = EHurtType.Default;
    //     // }
    //     // else
    //     {
    //         // hurtData.isParry = true;
    //     }
    //     hurtData.hurtVal = val;
    //     return hurtData;
    // }

    /// <summary>
    /// 获取护甲值（基于体型）
    /// </summary>
    private static int GetDefense(BaseLivingData livingData)
    {
        if (livingData == null)
        {
            return BASE_DEF;
        }
        float bodyPer = 0f;
        if (livingData is LivingData)
        {
            bodyPer = (livingData as LivingData).bodyPer;
        }
        // 实际护甲 = 基础护甲 * (1 + 体型百分比)
        int baseDef = Mathf.FloorToInt(BASE_DEF * (1f + bodyPer));
        int extraDef = livingData.def; // 作为"额外护甲增减"（毒降甲/BUFF 加甲等）
        int total = baseDef + extraDef;
        if (total < 0) total = 0;
        return total;
    }

    /// <summary>
    /// 对外提供"护甲值"（用于按护甲选目标等）。
    /// </summary>
    public static int GetArmorValue(BaseLivingData livingData)
    {
        return FightValMgr.GetDefense(livingData);
    }
    /// <summary>
    /// 获取护甲伤害减免
    /// 公式：护甲伤害减免 = 护甲 / (200 + 护甲)
    /// </summary>
    private static float GetDefenseReduce(float def)
    {
        if (def <= 0)
        {
            return 0f;
        }
        return def / (200f + def);
    }
    /// <summary>
    /// 获取物理伤害 
    /// </summary>
    private static float GetPhysicsHurt(BaseAttribute attacker, BaseAttribute defender, HurtData hurtData)
    {
        return FightValMgr.GetPhysicsHurt(attacker, defender, hurtData, ignoreDefenseReduce: false, ignoreAvoidReduce: false);
    }

    private static float GetPhysicsHurt(BaseAttribute attacker, BaseAttribute defender, HurtData hurtData, bool ignoreDefenseReduce, bool ignoreAvoidReduce)
    {
        float val = attacker.att;

        // 计算护甲（含体型加成）
        float def = defender.def;
        float bodyPer = 0f;
        int baseDef = BASE_DEF;
        if (defender is BaseLivingData defLivingData)
        {
            def = FightValMgr.GetDefense(defLivingData);
            if (defLivingData is LivingData defLD) bodyPer = defLD.bodyPer;
            baseDef = Mathf.FloorToInt(BASE_DEF * (1f + bodyPer));
        }

        // 护甲减免
        float defReduce = ignoreDefenseReduce ? 0f : FightValMgr.GetDefenseReduce(def);

        // 免伤系数
        float avoidReduce = ignoreAvoidReduce ? 0f : defender.avoid;

        // 无敌：默认免疫伤害；TrueIgnoreAvoid 允许穿透（用于"强真实伤害"）。
        if (!ignoreAvoidReduce && defender is LivingData livingDef && livingDef.IsInvincible())
        {
            hurtData.floatType = EFloatType.ShanBl;
            hurtData.formulaParams = new DamageFormulaParams
            {
                rawAtt = attacker.att,
                def = def,
                baseDef = baseDef,
                bodyPer = bodyPer,
                defReduce = defReduce,
                avoidReduce = avoidReduce,
                relationValue = 0f,
                isCriticalRoll = false,
                criticalMultiple = attacker.criticalMultiple,
                dodgeRoll = false,
                hurtType = hurtData.hurtType,
                ignoreDefenseReduce = ignoreDefenseReduce,
                ignoreAvoidReduce = ignoreAvoidReduce,
            };
            return 0f;
        }

        // 克制关系加成
        float relationValue = SoliderMgr.Instance.GetRelationValue(attacker.relationType, defender.relationType);

        // 最终伤害 = 攻击力 * (1 - 免伤) * (1 - 护甲减免) * (1 + 克制关系值)
        val *= (1f - avoidReduce) * (1f - defReduce) * (1f + relationValue);

        bool isCrit = false;
        bool isDodge = false;
        if (FightValMgr.isCritical(attacker, defender))
        {
            val *= attacker.criticalMultiple / 1000f;
            isCrit = true;
            hurtData.isCritical = true;
            hurtData.floatType = EFloatType.BaoJi;
        }
        else if (NumberUtils.GetSuccessProbability(defender.dodge))
        {
            val = 0;
            isDodge = true;
            hurtData.floatType = EFloatType.ShanBl;
        }

        // 填充伤害公式参数快照（供战斗日志使用）
        hurtData.formulaParams = new DamageFormulaParams
        {
            rawAtt = attacker.att,
            def = def,
            baseDef = baseDef,
            bodyPer = bodyPer,
            defReduce = defReduce,
            avoidReduce = avoidReduce,
            relationValue = relationValue,
            isCriticalRoll = isCrit,
            criticalMultiple = attacker.criticalMultiple,
            dodgeRoll = isDodge,
            hurtType = hurtData.hurtType,
            ignoreDefenseReduce = ignoreDefenseReduce,
            ignoreAvoidReduce = ignoreAvoidReduce,
        };

        return val;
    }
    private static float GetPhysicsHurt(float val, BaseAttribute defender, HurtData hurtData)
    {
        // float defPer = (defender.def - attacker.defPenetration) * 0.06f;//(护甲/100-护甲穿透/100)*0.06
        // val = attacker.att * (attacker.attPer + 1) * (1 - (defPer / (1 + defPer)));
        // if (FightValMgr.isCritical(attacker, defender))
        // {
        //     val *= attacker.criticalMultiple / 1000f;
        //     hurtData.isCritical = true;
        //     hurtData.floatType = EFloatType.BaoJi;
        // }
        return val;
    }

    /// <summary>
    /// 获取法术伤害=法术攻击力
    /// </summary>
    // private static float GetSpellHurt(BaseAttribute attacker, BaseAttribute defender)
    // {
    //     float val = attacker.spellatt;
    //     // float defPer = (attacker.spellatt - defender.defPenetration) * 0.0006f;
    //     // val = attacker.att * (1 - defPer) / (1 + defPer);

    //     return val;
    // }
    /// <summary>
    /// 暴击伤害 伤害*暴击倍率
    /// </summary>
    // public static float GetCriticalHurt(BaseAttribute attacker, BaseAttribute defender)
    // {
    //     float val = FightValMgr.GetPhysicsHurt(attacker, defender);
    //     if (FightValMgr.isCritical(attacker, defender))
    //     {
    //         val *= attacker.criticalMultiple / 1000f;
    //     }
    //     return val;
    // }
    /// <summary>
    /// 暴击率 暴击概率=(暴击-暴击抗性)*0.0006/(1+(暴击-暴击抗性)*0.0006)
    /// </summary>
    private static bool isCritical(BaseAttribute attacker, BaseAttribute defender)
    {

        float val = 0;
        // float criticalPer = (attacker.critical - defender.antiCritical) * 0.0006f;
        // val = criticalPer / (1 + criticalPer);
        val = attacker.critical;
        // Debug.Log("暴击:" + attacker.critical);
        // Debug.Log("暴击率:" + val);
        if (NumberUtils.GetRange(0, 1000) < val)
        {
            return true;
        }
        return false;
    }
    /// <summary>
    /// 格挡概率=(格挡-无视格挡)*0.0006/(1+(格挡-无视格挡)*0.0006)
    /// </summary>
    // private static bool isParry(BaseAttribute attacker, BaseAttribute defender)
    // {
    //     float val = 0;
    //     float parryPer = (defender.parry - attacker.antiParry) * 0.0006f;
    //     val = parryPer / (1 + parryPer);
    //     if (NumberUtils.GetRange(0f, 1f) < val)
    //     {
    //         return true;
    //     }
    //     return false;
    // }
    /// <summary>
    /// 法术抵抗概率=(法抗-法抗穿透)*0.06/(1+(法抗-法抗穿透)*0.06)
    /// </summary>
    // private static bool isAntispell(BaseAttribute attacker, BaseAttribute defender)
    // {
    //     float val = 0;
    //     float parryPer = (defender.antispell - attacker.spellPenetration) * 0.06f;
    //     val = parryPer / (1 + parryPer);
    //     if (NumberUtils.GetRange(0f, 1f) < val)
    //     {
    //         return true;
    //     }
    //     return false;
    // }
    /// <summary>
    /// 
    /// </summary>
    // public static BaseAttribute GetAttributeByMultiple(BaseLivingData itemAttribute)
    // {
    //     BaseAttribute newAttribute = new BaseAttribute();
    //     newAttribute.speed = Mathf.FloorToInt(itemAttribute.speed * itemAttribute.multiple + itemAttribute.attributeAdd.speed);
    //     newAttribute.hp = Mathf.FloorToInt(itemAttribute.hp * itemAttribute.multiple + itemAttribute.attributeAdd.hp);
    //     //物理
    //     newAttribute.att = Mathf.FloorToInt(itemAttribute.att * (itemAttribute.multiple + itemAttribute.attPer) + itemAttribute.attributeAdd.att);
    //     newAttribute.def = Mathf.FloorToInt(itemAttribute.def * itemAttribute.multiple + itemAttribute.attributeAdd.def);
    //     newAttribute.defPenetration = Mathf.FloorToInt(itemAttribute.defPenetration * itemAttribute.multiple + itemAttribute.attributeAdd.defPenetration);
    //     newAttribute.parry = Mathf.FloorToInt(itemAttribute.parry * itemAttribute.multiple + itemAttribute.attributeAdd.parry);
    //     newAttribute.antiParry = Mathf.FloorToInt(itemAttribute.antiParry * itemAttribute.multiple + itemAttribute.attributeAdd.antiParry);
    //     //法术
    //     newAttribute.spellatt = Mathf.FloorToInt(itemAttribute.spellatt * (itemAttribute.multiple + itemAttribute.spellattPer) + itemAttribute.attributeAdd.spellatt);
    //     newAttribute.antispell = Mathf.FloorToInt(itemAttribute.antispell * itemAttribute.multiple + itemAttribute.attributeAdd.antispell);
    //     newAttribute.spellPenetration = Mathf.FloorToInt(itemAttribute.spellPenetration * itemAttribute.multiple + itemAttribute.attributeAdd.spellPenetration);
    //     //暴击
    //     newAttribute.critical = Mathf.FloorToInt(itemAttribute.critical * itemAttribute.multiple + itemAttribute.attributeAdd.critical);
    //     newAttribute.antiCritical = Mathf.FloorToInt(itemAttribute.antiCritical * itemAttribute.multiple + itemAttribute.attributeAdd.antiCritical);
    //     newAttribute.criticalMultiple = Mathf.FloorToInt(itemAttribute.criticalMultiple * (itemAttribute.multiple + itemAttribute.criticalMultiplePer) + itemAttribute.attributeAdd.criticalMultiple);
    //     newAttribute.multiple = itemAttribute.multiple;
    //     return newAttribute;
    // }


    /// <summary>
    /// 获取物理减伤 物理伤害=攻击力*(1-(护甲/100-护甲穿透/100)*0.06/(1+(护甲/100-护甲穿透/100)*0.06))
    /// </summary>
    // public static float GetPhysicsReduceHurt(int def)
    // {
    //     float val = 0;
    //     float defPer = (def) * 0.0006f;//(护甲/100-护甲穿透/100)*0.06
    //     val = 1 - (1 - (defPer / (1 + defPer)));
    //     return val;
    // }
    /// <summary>
    /// 格挡概率=(格挡-无视格挡)*0.0006/(1+(格挡-无视格挡)*0.0006)
    /// </summary>
    // public static float GetParry(int parry)
    // {
    //     float val = 0;
    //     float parryPer = (parry) * 0.0006f;
    //     val = parryPer / (1 + parryPer);
    //     return val;
    // }
    /// <summary>
    /// 暴击率 暴击概率=(暴击-暴击抗性)*0.0006/(1+(暴击-暴击抗性)*0.0006)
    /// </summary>
    // public static float GetCritical(int critical)
    // {
    //     float val = 0;
    //     float criticalPer = (critical) * 0.0006f;
    //     val = criticalPer / (1 + criticalPer);
    //     return val;
    // }
    /// <summary>
    /// 暴击率 暴击概率=(暴击-暴击抗性)*0.0006/(1+(暴击-暴击抗性)*0.0006)
    /// </summary>
    public static HurtData GetHurt(HurtData hurtData, AttributeIncreased defender)
    {
        float val = hurtData.hurtVal;
        hurtData.hurtVal = (defender.attMultiple * val) + defender.att;
        return hurtData;
    }
    // public static HurtData GetReboundHurt(BaseAttribute attacker, BaseAttribute defender)
    // {
    //     BaseAttribute newAttribute = attacker;
    //     BaseAttribute newdefender = defender;

    //     float val;
    //     HurtData hurtData = new HurtData();
    //     return hurtData;
    // }

}
