using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-08-18 11:19
/// </summary>
public class FightEnum
{
    public static int SceneUI = LayerMask.NameToLayer("Scene");
    public static int UI = LayerMask.NameToLayer("UI");
    public static int Role = LayerMask.NameToLayer("Role");
    public static int MonsterLayer = LayerMask.NameToLayer("Monster");
    public static int Map = LayerMask.NameToLayer("Map");
    public static int Map2 = LayerMask.NameToLayer("Map2");
    public static int Building = LayerMask.NameToLayer("Building");
    // public static int Building2 = LayerMask.NameToLayer("Building2");
    // public static int Ball = LayerMask.NameToLayer("Ball");
    // public static int Obstacle = LayerMask.NameToLayer("Obstacle");//障碍物
    public static int Compress = LayerMask.NameToLayer("Compress");//挤压墙
    public static int SoliderRangeA = LayerMask.NameToLayer("SoliderRangeA");//出兵拖动范围A
    public static int DragRole = LayerMask.NameToLayer("DragRole");


    public static LayerMask CompressMask = LayerMask.GetMask("Compress");
    public static LayerMask BuildingMask = LayerMask.GetMask("Building");
    public static LayerMask SoliderRangeALM = LayerMask.GetMask("SoliderRangeA");
    public static LayerMask RoleLM = LayerMask.GetMask("Role");
    public static LayerMask MapLM = LayerMask.GetMask("Map");

    public static float CameraMoveTime = 1f;
    public static float SoliderMoveTime = 2f;

    public static int OrderMapBgFront = 10000;//地图背景最上层
    public static int OrdeDragRole = 15000;//
    public static int OrderFly = 20000;//飞行怪
    public static int OrderBullet = 30000;//子弹

    // ===== 角色(士兵/怪物/英雄等)的默认层级参数 =====
    // 注意：需要保证 < OrderMapBgFront，避免踩到 Drag/Bullet/Fly 等保留区间。
    // 说明：
    // - yScale 决定“yBucket”的精度。之前 20f（0.05一档）在“并排同速走”时过粗，
    //   两个角色很容易落在同一 bucket，排序退化为 stableKey 的 tie，可能出现你观察到的“顺序反转”闪烁。
    // - 这里改为 100f（0.01一档），在保留滞回的前提下，让并排行走时的细微 y 差也能体现在 order 上。
    // - tieRange 同步缩小到 4：有了更细的 yBucket，极少需要大范围 tie 打散；同时可扩大 primary 的可用范围。
    public const int DefaultRoleOrderLayer = 2000;
    public const int DefaultRoleTieRange = 4;
    public const float DefaultRoleYScale = 100f;             // y 量化：0.01 一档
    public const float DefaultRoleYHysteresisRatio = 0.2f;   // 滞回占一个档位的比例（0.2 * 0.01 = 0.002）
    public const float DefaultRoleYBiasEpsilon = 0.0001f;    // y 的极小偏移：用于同 y 时稳定打散，不应影响正常 y 排序
    /// <summary>
    /// 获取层级
    /// </summary>
    public static int GetOrder(float y, int layer = 1000)
    {
        int order = layer - Mathf.CeilToInt(y * 100);
        if (order < 1)
        {
            order = 1;
        }
        return order;
    }

    /// <summary>
    /// 更稳定的层级：
    /// - 主排序：对 y 做“粗量化” + Floor，避免移动/浮点抖动导致的层级来回跳（看起来像 z-fighting）。
    /// - 次排序：用稳定Key打散同层级竞争，降低同 sortingOrder 造成的渲染顺序不确定闪烁。
    ///
    /// 重要：本项目保留了 10000/15000/20000/30000 等区间（见上方常量），
    /// 因此这里的默认参数会把角色层级控制在 < 10000，避免踩到 Drag/Bullet/Fly 的层级。
    /// </summary>
    public static int GetOrderStable(float y, int stableKey, int layer = DefaultRoleOrderLayer, int tieRange = DefaultRoleTieRange, float yScale = DefaultRoleYScale)
    {
        if (tieRange < 1) tieRange = 1;
        if (yScale <= 0.0001f) yScale = 20f;

        // 关键：用 Floor 而不是 Round。
        // Round 在“临界点”附近会因为浮点抖动导致 primary 来回跳（移动时像 z-fighting）。
        // Floor 提供天然的“滞回”（需要跨过整格才切换），移动过程更稳定。
        //
        // 同时把 y 做粗量化（默认 yScale=20 => 0.05 一档），避免细粒度排序在移动/挤压时频繁翻转。
        int tie = Mathf.Abs(stableKey) % tieRange;
        int yBucket = Mathf.FloorToInt(y * yScale + 0.0001f);
        return GetOrderStableFromYBucket(yBucket, stableKey, layer, tieRange);
    }

    /// <summary>
    /// 在已经得到 yBucket（y * yScale 的 Floor 结果）后，生成稳定 sortingOrder。
    /// 这里会把 primary 做上限钳制，确保 order < OrderMapBgFront，不踩保留区间。
    /// </summary>
    public static int GetOrderStableFromYBucket(int yBucket, int stableKey, int layer = DefaultRoleOrderLayer, int tieRange = DefaultRoleTieRange)
    {
        if (tieRange < 1) tieRange = 1;
        int tie = Mathf.Abs(stableKey) % tieRange;

        int primary = layer - yBucket;
        if (primary < 1) primary = 1;

        // 确保最终 order < OrderMapBgFront（避免覆盖 Drag/Bullet 等保留层级）
        int maxPrimary = (OrderMapBgFront - tieRange) / tieRange; // 例如 (10000-32)/32=311
        if (maxPrimary < 1) maxPrimary = 1;
        if (primary > maxPrimary) primary = maxPrimary;

        int order = primary * tieRange + tie;
        if (order < 1) order = 1;
        return order;
    }

}
public interface ILife
{
    // void Init();
    void ChangeHp(HurtData val);
}
public enum EFightBalanceType
{
    Win,//胜利
    Fail,//失败
    Out,//退出
}
public enum EDragItemType
{

}
public enum EDragItemState
{
    Pending,//挑选区
    Map,//地图
    Draging,//拖动
}
public enum ERoleCamp
{
    A,//我方
    B,//敌方
}
public enum ELivingType
{
    Monster = 1,//小怪
    Solider = 1,//兵
    Elite,//精英
    Boss,//boss
    Hero,//英雄
    Camp,//英雄
    // Summon,//召唤物
    // Barrier,//阻挡物
    // StartFight,//战斗即将开始
}
public enum EFightRoleState
{
    Manual, // 手动控制
    Wait, // 等候
    Idle, // 站立
    Run, // 移动
    MoveWait, // 移动等待
    // AttackMove, // 攻击移动
    Attack, // 攻击
    attackWait, // 攻击等待
    Die, // 死亡
    // Pickup, // 拾取
    // Impact, // 撞击
}
public enum ERoleStateType
{
    Idle,//站立
    Wait,//等待
    Run,//移动
    Walk,//移动
    Attack,//移动
    Dead, // 死亡
}
public enum EActionType
{
    Idle,//站立
    Wait,//等待
    Run,//移动
    Walk,//移动
    Attack,//攻击
    Skill,//技能
    Death, // 死亡
}

// public enum ERolePropertyType
// {
//     speed = 1,
//     hp,
//     att,
//     def,
//     counter, //反击
//     doubleAtt,//连击
//     critical,//暴击
//     stun,//击晕
//     dodge,//闪避
//     blood,//吸血

//     ccounter,//抗反击
//     ccritical,//抗暴击
//     cstun,//抗击晕
//     cdodge,//抗闪避
//     cblood,//抗吸血
//     brutal,//暴虐
//     muddy,//泥泞
//     benevolence,//仁爱
//     plunder,//掠财
//     lethal,//禁疗
//     restore,//回复
//     bully,//欺凌
//     gladiator,//角斗士
//     // money,//钱
// }
public enum EHurtType//伤害类型
{
    Default,//默认
    Parry = 1,//物理
    Antispell,//魔法
    Rebound,//反伤
    All,//所有
    /// <summary>
    /// 真实伤害：忽略护甲减免（仍会受免伤 avoid 影响；如需同时忽略免伤请用 TrueIgnoreAvoid）。
    /// </summary>
    True,
    /// <summary>
    /// 真实伤害（更强）：忽略护甲减免 + 忽略免伤 avoid（仍可能被闪避）。
    /// </summary>
    TrueIgnoreAvoid
}
public enum EFloatType//飘字类型
{
    Default,//默认
    RanShao,//燃烧
    BaoJi,//暴击
    JiaXue,//加血
    BeiJi,//倍攻
    ShanBl,//闪避
}
public enum EFrontWeaponType//伤害类型
{
    frontBoard = 1,//挡板
    FrontWeapon,//钢锯
}
public enum EAttackType//攻击类型
{
    Combat = 0,//近战
    Remote,//远程
    BOSS,//远程
}
public enum ETargetType//目标类型
{
    Nearest = 0,//0：最近目标
    RemoteFarthest,//1：优先远程最远目标
    Random,//2：随机目标
    HPMax,//3：血量最高
    RemoteNearest,//远程最近目标
    RemoteRandom,//远程随机目标
    NearestX,//0：x最近目标

}
public enum ETouchBallBuildingState
{
    Default,
    Can,
    No
}
public enum ETouchBallTouchState
{
    Default,
    Touch,
    Active,
    AdUnlocked  // 广告地块未解锁状态
    // No
}
public enum ECardTargetType
{
    Default,
    Any,//任意宠物
    DesignatedLv,//指定宠物
    DesignatedType,//指定宠物
}
public enum ESoliderType
{
    Default = 1000,

    JianShi,//剑士
    ChangQiangBing,//长枪兵
    GongShou,//弓手
    DunBing,//盾兵
    JiSi,//牧师
    FaShi,//法师
    QiBing,//骑士
    TouShiChe,//投石车
}
public enum EFightEmoteType
{
    Sad,//伤心
    Happy,//开心
    Impatient,//不耐烦（等待太久/催促）
}