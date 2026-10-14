using System.Collections.Generic;

/// <summary>
/// 词缀事件上下文。
/// </summary>
public class FightAffixEventContext
{
    public EAffixEventType eventType;
    public EAffixPhaseType phaseType;
    public int preparePhaseIndex;
    public int battlePhaseIndex;

    public BaseLiving source;
    public BaseLiving attacker;
    public BaseLiving target;
    public BaseLiving dead;
    public BaseLiving killer;
    public HurtData hurtData;

    public ERoleCamp camp;
    public int soliderType;
    public int gainCount;
    public int gainCountType;
    public int gainCountTotal;

    public float fromHpPct;
    public float toHpPct;

    public bool isWin;
    public bool isFullHpWin;
}

/// <summary>
/// 单词缀运行时状态。
/// </summary>
public class AffixRuntimeState
{
    public AffixRef Ref;
    /// <summary>宝石等场景：仅对该兵种类型生效；0 表示沿用 AffixRef.targetPara1。</summary>
    public int scopeSoliderType;
    /// <summary>词缀所属阵营（决定 source 为 null 时的目标阵营兜底）。</summary>
    public ERoleCamp camp;
    public int triggerCountPhase;
    public int triggerCountMatch;
    public float nextIntervalTime;
    public int currentStack;
    public int reviveSuccessCount;

    public HashSet<string> phaseMarks = new HashSet<string>();
    public HashSet<string> matchMarks = new HashSet<string>();
    public Dictionary<int, int> lastAttackSerialByAttacker = new Dictionary<int, int>();
    public Dictionary<int, int> attackCountByAttacker = new Dictionary<int, int>();
}

/// <summary>
/// 已生效的词缀修饰记录（用于到期回退）。
/// </summary>
public class AffixAppliedModifier
{
    public int affixId;
    public EAffixEffectType effectType;
    public BaseLiving target;
    public float value1;
    public float value2;
    public int intValue1;
    public int intValue2;
    /// <summary>AddDamageToTypePercent：兵种 OR 第三项。</summary>
    public int intValue3;
    public float expireAt;
    public float tickInterval;
    public float nextTickAt;
    public int remainingCount;

    // 回滚辅助值
    public int appliedIntDelta;
    public float appliedFloatDelta;
    public float appliedHpDelta;
    public float appliedMaxHpBefore;

    public bool IsPermanent => expireAt < 0;
    public bool IsExpired(float now)
    {
        return !IsPermanent && now >= expireAt;
    }
}

/// <summary>
/// 结算词缀倍率汇总。
/// </summary>
public class FightAffixSettlementResult
{
    public float rewardMul = 1f;
    public float scoreMul = 1f;
    public bool fullHpWin;
}

/// <summary>
/// 全局词缀运行时。
/// </summary>
public class FightAffixRuntimeData
{
    public EAffixPhaseType currPhase = EAffixPhaseType.None;
    public int preparePhaseIndex;
    public int battlePhaseIndex;
    public float matchTime;
    public bool fightStarted;
    public bool fightEnded;

    public readonly List<AffixRuntimeState> states = new List<AffixRuntimeState>(32);
    public readonly List<AffixAppliedModifier> activeModifiers = new List<AffixAppliedModifier>(128);
    public readonly Dictionary<int, List<AffixAppliedModifier>> modifiersByUnitId = new Dictionary<int, List<AffixAppliedModifier>>(128);

    public void ResetForNewMatch()
    {
        currPhase = EAffixPhaseType.None;
        preparePhaseIndex = 0;
        battlePhaseIndex = 0;
        matchTime = 0f;
        fightStarted = false;
        fightEnded = false;
        states.Clear();
        activeModifiers.Clear();
        modifiersByUnitId.Clear();
    }
}
