/// <summary>
/// Buff 工具：判断负面状态等。
/// </summary>
public static class BuffUtil
{
    public static bool IsDebuff(EBuffType type, float buffVal)
    {
        switch (type)
        {
            case EBuffType.Burn:
            case EBuffType.Poison:
            case EBuffType.Taunt:
            case EBuffType.Stun:
            case EBuffType.Freeze:
                return true;
            case EBuffType.Move:
            case EBuffType.AttSpeed:
            case EBuffType.MoveAndAttSpeed:
                // 这些 Buff 的实现里 buffVal > 0 代表“降低”（负面）
                return buffVal > 0;
            case EBuffType.Def:
            case EBuffType.Critical:
            case EBuffType.HP:
                // 这些既可能正也可能负，用数值符号判断
                return buffVal < 0;
            default:
                return false;
        }
    }

    public static bool IsDebuff(BaseBuffData data)
    {
        if (data == null) return false;
        return IsDebuff(data.type, data.buffVal);
    }

    /// <summary>战斗日志展示用 Buff 名称</summary>
    public static string GetBuffDisplayNameForLog(BaseBuffData data)
    {
        if (data == null) return "Buff";
        if (!string.IsNullOrEmpty(data.buffName)) return data.buffName;
        if (data.Ref != null && !string.IsNullOrEmpty(data.Ref.name)) return data.Ref.name;
        return data.type.ToString();
    }

    public static bool HasAbnormalState(BaseLiving target)
    {
        if (target == null)
        {
            return false;
        }
        if (target.GetComponent<BurnBuff>() != null) return true;
        if (target.GetComponent<PoisonBuff>() != null) return true;
        if (target.GetComponent<TauntBuff>() != null) return true;
        if (target.GetComponent<StunBuff>() != null) return true;
        if (target.GetComponent<FreezeBuff>() != null) return true;
        return false;
    }

    public static bool HasMoveOrAttackSpeedDebuff(BaseLiving target)
    {
        if (target == null || target.livingData == null)
        {
            return false;
        }
        if (target.livingData.IsControlDisabled())
        {
            return true;
        }
        return target.livingData.moveSpeedPer < 0.999f || target.livingData.attSpeedPer < 0.999f;
    }
}

