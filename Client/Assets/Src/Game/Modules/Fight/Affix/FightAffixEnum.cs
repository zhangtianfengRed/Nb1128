/// <summary>
/// 词缀系统枚举定义。
/// </summary>
public class FightAffixEnum
{
}

public enum EAffixScope
{
    None = 0,
    Battle = 1,     // 仅战斗阶段生效
    Prepare = 2,    // 仅准备阶段生效
    Out = 3,        // 局外/结算生效
}

public enum EAffixPhaseType
{
    None = 0,
    Prepare = 1,
    Battle = 2,
}

public enum EAffixEventType
{
    None = 0,
    PreparePhaseStart = 1,
    BattlePhaseStart = 2,
    BattlePhaseEnd = 3,
    BeforeAttack = 4,
    AfterAttack = 5,
    HpThresholdCross = 6,
    UnitDead = 7,
    UnitKill = 8,
    GainSolider = 9,
    Tick = 10,
    Settlement = 11,
}

public enum EAffixTriggerType
{
    None = 0,
    Continuous = 1,                 // 持续生效（在阶段开始时挂上）
    OnPreparePhaseStart = 2,
    OnBattlePhaseStart = 3,
    OnBattlePhaseEnd = 4,
    OnBeforeAttack = 5,
    OnAfterAttack = 6,
    OnHpCrossBelow = 7,             // from > x && to <= x
    OnHpCrossAbove = 8,             // from < x && to >= x
    OnUnitDead = 9,
    OnUnitKill = 10,
    OnGainSolider = 11,
    OnInterval = 12,                // 每隔X秒
    OnSettlement = 13,
    OnAttackedBySoliderType = 14,   // 被某兵种攻击
    OnBattleCountBelow = 15,        // 战斗阶段兵数量 < x
    OnBattleCountAbove = 16,        // 战斗阶段兵数量 > x
    OnBattleTypeCountBelow = 17,    // 战斗阶段兵种种类 < x
    OnBattleTypeCountAbove = 18,    // 战斗阶段兵种种类 > x
    OnAttackAbnormalTarget = 19,    // 攻击异常状态目标
    OnTargetHpBelowInFight = 20,    // 与血线< x 的目标战斗
    OnTargetHpAboveInFight = 21,    // 与血线> x 的目标战斗
    OnSelfUnderSlowOrControl = 22,  // 自身处于减速/控制
    OnBattlePhaseIndexLE = 23,      // 第x战斗阶段及之前
    OnBattlePhaseIndexGE = 24,      // 第x战斗阶段及以后
    OnEveryNAttack = 25,            // 每N次攻击触发
    /// <summary>
    /// 被指定攻击类型的单位攻击时触发（BeforeAttack 视角，可立即修改本次伤害）。
    /// triggerPara1: 攻击类型过滤 0=不限 1=近战(Combat) 2=远程(Remote)
    /// scopeSoliderType: 由宝石/解锁系统设置，限定被攻击方的兵种；0=不限
    /// triggerPara6（通用）: 触发概率千分比，0=必然触发
    /// </summary>
    OnBeingAttackedByAttType = 26,
    /// <summary>
    /// 攻击时自身血量低于 X% 时触发（BeforeAttack，每次攻击动态检查）。
    /// triggerPara1: 自身血量阈值（千分比，默认 300=30%）；低于此值时触发
    /// triggerPara6（通用）: 触发概率千分比，0=必然触发
    /// 配合短 durationMs（如 2000ms）+ stackMode=2 可实现动态增益：
    /// 血量降到阈值以下时每次攻击刷新 modifier，治愈回阈值以上后 modifier 自然到期消失。
    /// </summary>
    OnSelfHpBelowInFight = 27,
    OnAttackBurningTarget = 29,
    OnTargetFullHp = 30,
}

public enum EAffixTargetCamp
{
    None = 0,
    Friend = 1,
    Enemy = 2,
    Self = 3,
}

public enum EAffixTargetType
{
    ByCamp = 0,         // 按 targetCamp 取全体
    Self = 1,           // 事件主体
    EventTarget = 2,    // 攻击事件中的 target
    DeadUnit = 3,
    KillerUnit = 4,
    CampHome = 5,       // 对应阵营基地
    RandomOne = 6,
    BySoliderType = 7,  // 结合 targetPara1 过滤
}

public enum EAffixEffectType
{
    None = 0,
    AddAttPercent = 1,
    AddHpPercent = 2,
    AddDefFlat = 3,
    AddAvoidPercent = 4,
    AddAttSpeedPercent = 5,
    AddMoveSpeedPercent = 6,
    AddCritical = 7,
    AddAcquirePercent = 8,
    HealPercentPerSec = 9,

    AddDamagePercent = 10,
    AddDamageRandomPercent = 11,
    AddDamageToTypePercent = 12,
    ReduceRemoteDamageTakenPercent = 13,
    ReduceMeleeDamageTakenPercent = 14,

    DealTargetMaxHpPercent = 15,
    ExecuteTargetLowHp = 16,

    AddBuffById = 17,
    AddInvincible = 18,
    AddStun = 19,
    AddFreeze = 20,
    ExtraAttack = 21,
    DeathExplosion = 22,
    DeathSummon = 23,
    SettlementRewardMul = 24,
    SettlementScoreMul = 25,
    ReviveChance = 26,
    GrantSoliderGroup = 27,
    GrantGroundBuffCard = 28,

    /// <summary>攻击方增伤：目标 isHero 时生效；effectPara1 千分比。</summary>
    AddDamageToHeroPercent = 29,
    /// <summary>攻击方增伤：目标非英雄时生效；effectPara1 千分比。</summary>
    AddDamageToNonHeroPercent = 30,
    /// <summary>防守方减伤：攻击方为英雄时生效；effectPara1 千分比。</summary>
    ReduceHeroDamageTakenPercent = 31,
    /// <summary>防守方减伤：攻击方非英雄时生效；effectPara1 千分比。</summary>
    ReduceNonHeroDamageTakenPercent = 32,
    /// <summary>攻击方增伤：目标为远程 attType 时生效；effectPara1 千分比。</summary>
    AddDamageToRemotePercent = 33,
    /// <summary>攻击方增伤：目标为近战 attType 时生效；effectPara1 千分比。</summary>
    AddDamageToMeleePercent = 34,
    /// <summary>
    /// 暴击伤害倍率加成（千分比整数）。
    /// effectPara1: 增加量（千分比），如 500 = 暴击倍率 +0.5 倍（默认 2 倍变为 2.5 倍）。
    /// </summary>
    AddCriticalMultiple = 35,
    HealMissingHpOnKill = 37,
    HealMaxHpOnKill = 38,
    AddHealingPercent = 39,
    HealingShieldPercent = 40,
    FirstHitDamagePercent = 41,
    LostHpAttPercent = 42,
    LostHpAttSpeedPercent = 43,
    LivingCampDamageReductionAura = 44,
    KillReinforcement = 45,
}
