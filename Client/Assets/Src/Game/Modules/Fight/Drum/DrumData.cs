using System.Collections.Generic;

/// <summary>
/// 敲鼓玩法：战斗内（整局）与（单轮）状态
/// </summary>
public class DrumData : BaseData
{
    /// <summary>
    /// 跨轮累计的可用次数（有上限）
    /// </summary>
    public int carryTimes;

    /// <summary>
    /// 当前轮编号（从1开始）
    /// </summary>
    public int roundIndex;

    /// <summary>
    /// 本轮已生效的BUFF列表（用于UI展示/轮末清理）
    /// </summary>
    public readonly List<DrumBuffInstance> activeRoundBuffs = new List<DrumBuffInstance>(8);

    /// <summary>
    /// 连击数（音游反馈用）
    /// </summary>
    public int combo;

    /// <summary>
    /// 上一次敲击时间（Time.unscaledTime）
    /// </summary>
    public float lastHitUnscaledTime = -999f;

    public override void OnReset()
    {
        base.OnReset();
        this.carryTimes = 0;
        this.roundIndex = 0;
        this.activeRoundBuffs.Clear();
        this.combo = 0;
        this.lastHitUnscaledTime = -999f;
    }
}

public enum EDrumBuffType
{
    None = 0,
    AttPer = 1,
    HpPer = 2,
    AttSpeed = 3,
    MoveSpeed = 4,
    Critical = 5,
    Acquire = 6,
}

public class DrumBuffInstance
{
    public int refId;
    public EDrumBuffType type;
    public float floatVal;
    public int intVal;

    public string name;
    public string des;
}

