using System.Collections.Generic;

public class RefEnum
{

}
[System.Serializable]
public class Refs<T>
{
    public T[] datas;
}
public class BaseRef
{
    public int id;
}
public class BaseWeightRef : BaseRef
{
    public int weight;
}
// public class BaseUpRef : BaseRef
// {
//     public string name; //
//     public string icon;//资源名称
//     public string describe;//文字描述
//     public int level;
//     public int para;//数值
//     public int resourseNum;//消耗
//     public int type;//类型
//     public int drawOrder;//显示顺序
//     public int condition;//升级条件
//     public string txt;//升级成功提示
// }
[System.Serializable]
public class GuideRef : BaseRef
{
    public float desY;
    public float desX;
    public string des;
    public bool isStartNext;
    public int nextId;
    public int backId;
    public int teamId;//组
    public int paraType;//
    public int para1;//
    public string para2;//
}

[System.Serializable]
public class EventRef : BaseRef
{
    public int groupID;
    public int eventType;
    public int condition;
    public int nextGroupID;
    public int para1;
    public int para2;
    public int para3;
    public string para4;
    public string para5;
    public int para6;
}
[System.Serializable]
public class FishOpenRef : BaseRef
{
    public string name; //鱼类名称
    public int placeId;//所属景点
    public int nextId;//下一个ID
    public int expend;//消耗
    public int num;//数量
    public int type;//类型
    public string icon;//资源名称
    public int basePrice;//基础价格
    public int storyId;//对话Id
}


[System.Serializable]
public class TaskRef : BaseRef
{
    public string name; //名称
    public string describe;//任务描述
    public int nextId;//下一个
    public int taskType;
    public int para1;//数值
    public int para2;//数值
    public int rewardType;//消耗
    public int rewardNum;//数量
    public int rewardType1;//消耗
    public int rewardNum1;//数量
    public int placeId;//景点id
    public int taskLink;//任务链ID
    public int cost;//任务消耗
    public int price;//门票
    public int clickValue;//点击加钱数量
}



[System.Serializable]
public class SoundRef : BaseRef
{
    public string name; //鱼类名称
    public string path;//路径
    public int type;//类型
    public float speed;//播放速度
    public float volume;//音量
    public bool superposition;//自身不可叠加
}
[System.Serializable]
public class LevelRef : BaseRef
{

    public string unlockIcon;//解锁角色
    public int point;//积分
    public int currPoint;//积分
    // public int num;//关卡数量
    public int nextId;//下一关
    public int goal;//关卡目标
    public int gold;//金币奖励
    /// <summary>
    /// 双方基地血量（关卡级配置，优先生效）。
    /// <=0 表示沿用 Global(1000003)。
    /// </summary>
    public int homeHp;
    /// <summary>
    /// AI 行为扰动附加值（千分比）：
    /// 在 Global(GLOBAL_AI_TIE_JITTER) 基础上叠加。
    /// </summary>
    public int aiTieJitterPermilleAdd;
    /// <summary>
    /// 敌方阵容“总金币”下限（A自动约束模式）。
    /// <=0 视为不限制下限。
    /// </summary>
    public int enemyTotalGoldMin;
    /// <summary>
    /// 敌方阵容“总金币”上限（A自动约束模式）。
    /// <=0 视为不限制上限。
    /// </summary>
    public int enemyTotalGoldMax;
    public int level;//等级
    public int dropId;//掉落
    public int times;//出牌次数

    /// <summary>
    /// 每轮最多生成的“广告buff/额外buff卡”数量。
    /// -1 表示不限制（沿用 ChoiceNumsRef.extraCardNum）；0 表示本关禁用额外buff卡。
    /// </summary>
    public int extraAdBuffCardMaxPerRound = -1;

    public int rewardLevel1;//
    public int rewardLevel2;//
    public int rewardLevel3;//
    public int[] rewardLevels;//关卡奖励等级

    public int levelBox1;//
    public int levelBox2;//
    public int levelBox3;//
    public int[] levelBoxs;//


    public string name;
    public string prefabsLink;
    public string iconLink;
    public string scoreName;//阶段名

    /// <summary>
    /// 通关（进度满跨段）时解锁的英雄碎片（ItemId）
    /// 解锁后该碎片才会进入“战斗随机掉落池”
    /// </summary>
    public int unlockFragmentId;

    /// <summary>
    /// 通关（进度满跨段）奖励：道具ID（通常配置为英雄碎片 ItemId）
    /// </summary>
    public int passRewardItemId;

    /// <summary>
    /// 通关（进度满跨段）奖励：数量
    /// </summary>
    public int passRewardNum;
}
[System.Serializable]
public class StrategyRef : BaseRef
{
    /// <summary>
    /// 分数区间下限（B手动方案）。
    /// </summary>
    public int scoreMin;
    /// <summary>
    /// 分数区间上限（B手动方案），<=0 代表无上限。
    /// </summary>
    public int scoreMax;
    // public int teamID;//组ID
    // public int wave;//波数
    // public int rowID;//行
    // public int hpRatio;//血量系数
    // public int monsterNum;//怪物数
    // public int pokerNum;//掉牌数量
    // public int exp;
    public int unit1;
    public int unit2;
    public int unit3;
    public int unit4;
    public int unit5;
    public int unit6;
    public int unit7;
    public int unit8;
    public int unit9;
    public int unit10;

    public int[] units;//列

    public string name;
    // public string eliteNum;//精英怪
    // public int eliteChance; //精英怪概率万分比
    // public int stoneHP; //石块血量
    // public int eliteRoleChance; //出高级角色概率万分比
    // public string path;
}
[System.Serializable]
public class BaseWeaponRef : BaseRef
{
    public int iconX;//
    public int iconY;
    public int iconPositionX;
    public int iconPositionY;

    public int type;//
    public int quality;//
    public int loadLimt;//装载上限
    public int fragmentNum;//碎片数量
    public int coinNum;//金币消耗
    public int level;//等级
    public int exp;//
    public int eatSpeed;//吃食速度X点生命每秒
    public int arthropod;//节数
    public int slot;//武器槽数量
    public int itemId;//
    public int sound;//
    public int weight;//
    public int hp;//
    public float scale;//

    public string name;
    public string des;
    public string icon;
    public string vfx;
    public string link;
    public string material;
}

[System.Serializable]
public class FrontWeaponRef : BaseWeaponRef
{
    // public int hp;//血量
    // public int type;//
    public int defence;//
    public int price;//
    // public string des;//描述
    // public string icon;
    // public int fragmentNum;//碎片数量
    // public int coinNum;//金币消耗
    // public int level;//等级
    public int hitDamage;//撞击损血


    // public string name;
    // public string link;
    // public string icon;
}
[System.Serializable]
public class WeaponRef : BaseWeaponRef
{
    public int bulletType;//子弹类型
    public int frequency;//发射频率
    public int continuousNum;//连发数量
    public int continuousCD;//连发间隔
    public int flySpeed;//子弹飞行速度
    public int rotateSpeed;//子弹旋转速度(每帧X度)
    public int damage;//基础伤害
    public int sputterDamage;//溅射伤害
    public int sputterRange;//伤害范围
    public int attackRange;//攻击距离(/1000)
    public int attackRangeLimit;//攻击距离(/1000)
    public int price;//
    public int bulletNum;//装弹数量
    public int critical;//暴击
    public int targetType;//目标类型
    public float recoilForce;//后座力
    public float hitForce;//命中力
    // public int fragmentNum;//碎片数量
    // public int coinNum;//金币消耗
    // public int level;//
    public int[] skills;//
    public int[] conditions;//
    public int skill1;//
    public int condition1;//
    public int skill2;//
    public int condition2;//
    public int skill3;//
    public int condition3;//
    public int[] fettersSkills;//
    public int[] fettersConditions;//
    public int fettersSkill1;//
    public int fettersCondition1;//
    public int fettersSkill2;//
    public int fettersCondition2;//
    public int fettersSkill3;//
    public int fettersCondition3;//

    public string bulletLink;//子弹路径
    // public string des;//描述
    // public string icon;
    public string fireVfx;

    // public string name;
    // public string link;
    // public string icon;
}
[System.Serializable]
public class ChoiceRef : BaseWeightRef
{
    public int firstWeight;//
    public int itemId;//
    public int type;//
    public bool isPreCondition;//需要预检测
    public int time;//次数
    // public int weight;//向前速度(/1000)

    public string name;
    // public string link;
    // public string icon;
}
[System.Serializable]
public class IncreaseRef : BaseRef
{
    public int point;//
    public int num;//
}
[System.Serializable]
public class EquipRef : BaseRef
{
    public int type;//类型
    public int num;//显示顺序
    public int quality;//品质
    public int role;//职业
    public int coefficient;//属性系数

    public string name;
    public string path;
    public string icon;
}
[System.Serializable]
public class EquipValueRef : BaseRef
{
    public int role;//职业
    public int type;//类型
    public int level;//等级
    public int quality;//品质
    public int speed;//速度
    public int speedch;//速度随机
    public int hp;//血量
    public int hpch;//血量随机
    public int att;//攻击
    public int attch;//攻击随机
    public int def;//防御
    public int defch;//防御随机
    public int spellatt;//法术攻击
    public int spellran;//法强随机
    public int antispell;//法术抗性
    public int antispellran;//法抗随机

    public int critical;//暴击
    public int antiCritical;//暴击抗性
    public int criticalMultiple;//暴击倍率
    public int parry;//格挡
    public int antiParry;//无视格挡
    public int spellPenetration;//法术穿透
    public int defPenetration;//物理护甲穿透

    public int generateExp;//吞噬经验
    public int exp;//升级经验
    public int money;//钱
    public int updateMoney;//每次升级增加经验
}
[System.Serializable]
public class GradeRef : BaseRef
{
    public int level;//等级
    public int exp;//经验
    public int nextId;//下一等级
    public string name;//等级
}
[System.Serializable]
public class ProbabilityRef : BaseRef//宝箱等级概率分布
{
    public int level;//等级
    public int quality;//品质
    public int weight;//权重
    public int probability;//概率
}
[System.Serializable]
public class ProlevelRef : BaseRef//宝箱等级经验
{
    public int level;//等级
    public int money;//经验
    public int times;//段数
    public int exp;//经验
    public int score;//积分
    public int goldStuff;//金币系数(百分比)

    public string name;
    public string icon;
    public string uiPath;
}
[System.Serializable]
public class HeroRef : BaseWeaponRef//英雄等级
{
    // public int level;//等级
    public int speed;
    // public int hp;
    public int attack;//攻击
    // public int sputterAtt;//溅射伤害
    // public int def;//防御
    // public float scale;
    public int specialType;//单双花
    public int num;//
    public int bulletType;//弹道类型
    // public int damage;//
    // public int frequency;//发射频率(ms)
    // public int attackRange;//攻击距离(/1000)
    // public int flySpeed;//弹道飞行数独
    // public int gridType;//格子类型
    // public int quality;//品质
    // public int continuousNum;//连发数量
    // public int continuousCD;//连发间隔
    // public int bulletNum;//装弹数量
    // public int targetType;//攻击目标
    // public int rotateSpeed;//弹道旋转
    // public int sputterRange;//溅射范围
    // public int critical;//暴击
    // public int weight;//权重

    public string bulletLink;//子弹路径

    // public int[] skills;//
    // public int[] conditions;//
    // public int skill1;//
    // public int condition1;//
    // public int skill2;//
    // public int condition2;//
    // public int skill3;//
    // public int condition3;//
    // public int[] fettersSkills;//
    // public int[] fettersConditions;//
    // public int fettersSkill1;//
    // public int fettersCondition1;//
    // public int fettersSkill2;//
    // public int fettersCondition2;//
    // public int fettersSkill3;//
    // public int fettersCondition3;//
    // public int[] weapons;//
    // public int weapon1;//
    // public int weapon2;//
    // public int weapon3;//
    // public int weapon4;//
    // public int[] frontweapons;//
    // public int frontweapon1;//
    // public int frontweapon2;//
    // public int frontweapon3;//
    // public int frontweapon4;//



    // public int hpHeight;
    // public int sound;
    // public string des;
    // public string vfx;
    // public string name;
    // public string path;
    // public string tailLink;//尾巴
    // public string drop;//掉落
    // public int dropChance;//概率
    // public string link;
}
[System.Serializable]
public class MonsterSetRef : BaseRef
{
    public int speed;
    public int hp;
    public int type;
    public int monster1weight;//怪物数量
    public int attack;//攻击
    public int attackspeed;//攻击速度
    public int movespeed;//移动速度
    public int skill;//技能
    public int coin;//金币
    public int exp;//经验
    public int chestExp;//宝箱经验
    public int mass;//质量
    public int hpHeight;
    public int attrange;//攻击距离
    public string name;
    public string path;
    public string uiPath;
    public int score;//积分
}
[System.Serializable]
public class BoxRef : BaseRef//箱子
{
    // public int level;//等级
    // public int weight;//权重
    // public int type;//类型
    // public int score;//积分
    public string name;//积分

    public int[] itemweights;//道具权重s
    public int[] itemIds;//道具s
    public int item1weight;//道具1权重
    public int item1id;//道具1
    public int item2weight;//
    public int item2id;//
    public int item3weight;//
    public int item3id;//
    public int item4weight;//
    public int item4id;//
    public int item5weight;//
    public int item5id;//
}
[System.Serializable]
public class SkillRef : BaseRef//技能
{
    public string name;
    public string des;
    public string ps;
    public string chineseName;
    public string icon;
    public string link;
    public bool isAssist;//是否是备选
    /// <summary>
    /// 稀有度：0/1/2/3（默认0，兼容旧配置）。
    /// </summary>
    public int rarity;
    public int range;//施法距离
    public int targetType;//作用对象类型
    public int targetID;//作用对象id
    public int CD;//施法间隔(ms)
    // public int show;//是否显示
    public int type;//类型
    public int level;//等级
    public int price;//价格
    public int sellPrice;//出售价
    public int quality;//品质
    public int teamId;//
    public int teamType;//
    // public int CD;//施法间隔
    public int para1;
    public int para2;
    public int para3;
    public int para4;
    public int para5;
    public int para6;
    public string para7;
    public string para8;
    public string para9;
    public string para10;
}
[System.Serializable]
public class BuffRef : BaseRef//技能
{
    public string name;
    public string link;
    public int type;//类型
    public int para1;
    public int para2;
    public int para3;
    public int para4;
    public int para5;
}

[System.Serializable]
public class DrumBuffPoolRef : BaseWeightRef
{
    /// <summary>
    /// 敲鼓随机BUFF类型（由 DrumMgr/EDrumBuffType 解释）
    /// </summary>
    public int buffType;
    /// <summary>
    /// 参数1：通常用于数值（推荐 /1000 存浮点）
    /// </summary>
    public int para1;
    /// <summary>
    /// 参数2：备用参数（例如区间、额外倍率等；按需解释）
    /// </summary>
    public int para2;
    public string name;
    public string des;
}
[System.Serializable]
public class ItemRef : BaseRef//道具
{
    public string name;
    public string icon;
    /// <summary>道具描述；空则 UI 可用名称作保底。</summary>
    public string des;
    /// <summary>
    /// 稀有度：0/1/2/3（默认0，兼容旧配置）
    /// </summary>
    public int rarity;
    public int type;
    // public int para1;
    // public int para2;
    // public int para3;
    // public int para4;
    // public int para5;

    public int isFragment;
    /// <summary>
    /// 解包类型：0=无效；
    /// 1=随机英雄碎片（unpackPara1=每包碎片数量）；
    /// 2=已解锁英雄碎片池（unpackPara1=每包碎片数量）；
    /// 3=随机宝石（unpackPara1=每包宝石数量，≤0 视为 1；unpackPara2/3=宝石 gemLevel 双闭区间端点，可颠倒）。
    /// </summary>
    public int unpackType;
    /// <summary>类型1/2：每包碎片数。类型3：每包随机宝石个数（≤0 按 1）。</summary>
    public int unpackPara1;
    /// <summary>类型3：等级闭区间一端（与 unpackPara3 组成区间）。类型1/2：预留。</summary>
    public int unpackPara2;
    /// <summary>类型3：等级闭区间另一端。类型1/2：预留。</summary>
    public int unpackPara3;
    public int iconX;//
    public int iconY;
    public int iconPositionX;
    public int iconPositionY;

    /// <summary>宝石类型，0 表示非宝石道具。</summary>
    public int gemType;
    /// <summary>宝石等级。</summary>
    public int gemLevel;
    /// <summary>镶嵌后激活的词缀 ID（AffixRef）。</summary>
    public int affixId;
    /// <summary>分解该道具获得的洗练石数量。</summary>
    public int decomposeWashStone;
    /// <summary>洗炼单次消耗洗练石数量。</summary>
    public int washConsumeWashStone;

}

[System.Serializable]
public class DropRef : BaseRef//掉落
{
    public int failFragmentNum;//失败掉落碎片数
    public int failMoney;//失败掉落金币
    public int money;//金币
    // public int moneyDropChance;//
    // public int dimond;//
    // public int dimondDropChance;//
    // public int fragmentDropChance;//
    public int fragmentNum;//
    public int[] fragments;//掉落
    public int[] fragmentWeights;//权重
    public int fragment1;//
    public int fragmentWeight1;//
    public int fragment2;//
    public int fragmentWeight2;//
    public int fragment3;//
    public int fragmentWeight3;//

    public int firstDropNum;//
    public int firstDropID;//
    public int firstMoneyNum;//
}
[System.Serializable]
public class CubeRef : BaseRef//刷新次数
{
    public int times;//次数
    public int drop;
    public int cube1;
    public int cube1weight;//
    public int cube2;
    public int cube2weight;//
    public int cube3;
    public int cube3weight;//

    public int[] cubes;//
    public int[] cubeWeights;//

}
[System.Serializable]
public class ChoiceTimesRef : BaseRef//经验
{
    public int times;//次数
    public int strategyTeamID;
    public int exp;

}
[System.Serializable]
public class BaseLivingRef : BaseRef//
{
    public int moveSpeed;
    public int hp;
    public int att;//攻击
    public int def;//防御
    public int sputterRange;
    public int sputterAtt;
    public int scale;
    // public int beHitDamage;//受撞击损血(百分比)
    // public int HitDamage;//撞击损血
    // public int backSpeed;//後退速度(/1000)
    // public int backDis;//击退距离
    public int sound;//
    public int type;//攻击类型
    public int bulletType;//弹道类型
    public int frequency;//发射频率(ms)
    public int attackRange;//攻击距离(/1000)
    public int flySpeed;//弹道飞行数独
    public int hitSound;//命中音效
    // public int power;//力度
    public int rotateSpeed;//弹道旋转
    public string bulletLink;//子弹路径
    public string vfx;//受击特效
    public string material;//受击特效

    // public int hpHeight;
    // public int exp;
    public string name;
    public string link;
    public string link01;
    public int targetType;//目标类型

    public string pointNum;//掉落
    public int pointChance;//概率
    public int skill;//技能
    public int skill2;//额外技能（可选）
    public int skill3;//额外技能（可选）
    public int skill4;//额外技能（可选）
}

[System.Serializable]
public class GlobalRef : BaseRef
{
    public int para;
}
[System.Serializable]
public class SoliderRef : BaseLivingRef
{
    public int weight;
    public int firstWeight;
    public string icon;
    public int order;
    public float unitCastNum;//兵种产出系数
    public int fragmentNum;//碎片数量
    public int itemId;//碎片道具
    public int maxNum;//单格子上限
    public int unitNum;//兵种数量
    public bool synergy;//共鸣
    public int seriesType;//羁绊
    public int quality;
    public int level;
    public int soliderType;
    // public int type;
    // public int targetType;
    // public int speed;
    public int baseFrequency;
    public int bornPoint;
    // public int hp;
    // public int att;//攻击
    // public int def;//防御
    // public int scale;
    // public int sound;//
    // public int type;//攻击类型
    // public int bulletType;//弹道类型
    // public int frequency;//发射频率(ms)
    // public int attackRange;//攻击距离(/1000)
    // public int flySpeed;//弹道飞行数独
    // public int power;//力度
    // public int rotateSpeed;//弹道旋转
    // public string bulletLink;//子弹路径
    // public string vfx;//受击特效
    // public string material;//受击特效
    public int critical;//暴击

    // public int hpHeight;
    // public int exp;
    public string des;
    // public string name;
    // public string path;
    // public string drop;//掉落
    // public int dropChance;//概率
    public int coinNum;//目标类型
    /// <summary>
    /// 战力（用于战斗内 AI 决策分估值）。
    /// </summary>
    public int combatPower;
    /// <summary>
    /// 对基地伤害（固定值）。>0 时，攻击基地将使用该值覆盖普通伤害。
    /// </summary>
    public int damageToCamp;
    // -1 表示默认可玩；0 及以上保留给碎片/进度解锁兵种。
    // 配置表 tb_unit_ref 已包含该字段，必须保留在运行时引用中，
    // 否则新增的默认兵种无法同步进玩家的战斗卡池。
    public int baseLevel;

    /// <summary>
    /// 是否“英雄兵种”（用于招募/刷新规则过滤：只出英雄 / 只出普通）。
    /// 默认 false。
    /// </summary>
    public bool isHero;

    /// <summary>
    /// 满级后可镶嵌的宝石槽上限；以该兵种 quality=1 且 level=1 的配置为准，高等级行若与此矛盾以本字段为准。
    /// </summary>
    public int maxGemSlot;
    /// <summary>
    /// 当前等级行下已解锁的宝石槽数量（可镶嵌前 N 个槽）。
    /// </summary>
    public int unlockGemSlot;

    /// <summary>
    /// 达到本行 <see cref="level"/> 且当前品质不低于本行 <see cref="quality"/> 时，额外解锁的词缀 id（对应 tb_affix_ref）。0 表示本等级无词缀解锁。
    /// </summary>
    public int unlockAffixId;

    public string spinePath;
    public float ScaleX;
    public float ScaleY;
    public float ScaleZ;
    public float OffsetY;
}

[System.Serializable]
public class RoundSkillRef : BaseRef
{
    /// <summary>
    /// 第几轮（对应 EnemyData.choiceNums，在每次 OnStartArrange 时 +1）
    /// </summary>
    public int round;

    /// <summary>
    /// 最大数量（从几个中选，如 6选3 的 6）
    /// </summary>
    public int maxNum;

    /// <summary>
    /// 选择数量（需要选几个，如 6选3 的 3）
    /// </summary>
    public int chooseNum;

    /// <summary>
    /// 混池配置：最多 3 个 teamId + 对应权重（带权混池抽取）。
    /// - teamId 与 SkillRef.teamId 对应
    /// - 权重为 0 表示不参与抽取
    /// - 允许配置重复 teamId（权重会叠加）
    /// </summary>
    public int teamId1;
    public int teamW1;
    public int teamId2;
    public int teamW2;
    public int teamId3;
    public int teamW3;
}
[System.Serializable]
public class CardRef : BaseWeightRef
{
    public int bodySize;
    public int skillID;
    public int targetType;
    public int targetID;
    public int type;
    public int speed;
    public int gridType;//格子类型
    public int quality;//品质
    public int exp;//产出经验
    // public int weight;//
    public int triggerType;//触发条件类型 0=无条件触发 1=广告触发

    public int heroType;
    public string name;
    public string link;
    public string icon;
    public string des;
}
[System.Serializable]
public class MonsterRef : BaseLivingRef
{
    // public int speed;
    // public int hp;
    // public int att;//攻击
    // public int def;//防御
    // public int scale;
    // public int beHitDamage;//受撞击损血(百分比)
    // public int HitDamage;//撞击损血
    // public int backSpeed;//後退速度(/1000)
    // public int backDis;//击退距离
    // public int sound;//
    // public int type;//攻击类型
    // public int bulletType;//弹道类型
    // public int frequency;//发射频率(ms)
    // public int attackRange;//攻击距离(/1000)
    // public int flySpeed;//弹道飞行数独
    public int power;//力度
    // public int rotateSpeed;//弹道旋转
    // public string bulletLink;//子弹路径
    // public string vfx;//受击特效
    // public string material;//受击特效

    // public int hpHeight;
    public int exp;
    // public string name;
    // public string path;
    public string drop;//掉落
    public int dropChance;//概率
    // public int targetType;//目标类型

}
[System.Serializable]
public class ChoiceNumsRef : BaseRef//经验
{
    public int reward;//奖励
    public int point;//消耗
    public int petNum;//次数
    public int times;//次数
    public int maxNum;
    public int card1;
    public int card2;
    public int card3;
    public int card4;
    public int[] cards;
    // 额外卡牌配置
    public int extraCardNum;//额外卡牌数量
    public int extraCardMinId;//额外卡牌最小Choice ID（用于指定范围）
    public int extraCardMaxId;//额外卡牌最大Choice ID（用于指定范围）
    public int[] extraCards;//额外卡牌数组（自动生成）

}
[System.Serializable]
public class RelationRef : BaseRef//克制
{
    public int para1;
    public int para2;
    public int para3;
    public int para4;
    public int para5;
    public int para6;
    public int para7;
    public int para8;
    public int para9;
    public int para10;
    // public int[] types;

}
[System.Serializable]
public class RelationTypeGroupRef : BaseRef//兵种类型->分组
{
    public int unitType;
    public int groupId;
    public string displayName;
}
[System.Serializable]
public class RelationGroupRuleRef : BaseRef//分组克制规则
{
    public int atkGroupId;
    public int defGroupId;
    public int valuePermille;
}
[System.Serializable]
public class RelationTypeOverrideRef : BaseRef//兵种特例覆盖
{
    public int atkType;
    public int defType;
    public int valuePermille;
}
[System.Serializable]
public class NameRef : BaseRef//
{
    public string name;
    public string icon;//
}
[System.Serializable]
public class ShopRef : BaseRef//商店配置
{
    public string name;//名称
    public int buyType;//购买方式 0=免费 1=指定货币 2=观看广告
    public int buyTypePara1;//购买方式参数1（购买方式为1时，是货币对应的ItemID）
    public int buyTypePara2;//购买方式参数2（购买方式为1时，是需要的货币数量）
    /// <summary>
    /// 物品刷新规则：0=指定ID；1=随机英雄碎片；2=随机已解锁英雄碎片；3=随机宝石（区间见 refreshRulePara1/2/3，语义同 ShopMgr）。
    /// </summary>
    public int refreshRule;
    /// <summary>规则0：指定 ItemID。规则1/2：填0。规则3：与 2/3 列组合为宝石等级区间。</summary>
    public int refreshRulePara1;
    /// <summary>规则3：宝石 gemLevel。规则0/1/2：填0。</summary>
    public int refreshRulePara2;
    /// <summary>规则3：宝石 gemLevel。para3≠0 时区间为 [para2,para3]；para3=0 且 para1、para2&gt;0 时为 [para1,para2]。</summary>
    public int refreshRulePara3;
    public int minNum;//刷新数量最小值
    public int maxNum;//刷新数量最大值
    public int buyLimit;//购买次数上限
}
[System.Serializable]
public class DailyRewardRef : BaseRef//每日奖励配置
{
    public string name;//名称
    public int round;//所属轮次（从0开始）
    /// <summary>
    /// 物品刷新规则：0=指定ID；1=随机英雄碎片；2=随机已解锁英雄碎片；3=随机宝石（区间见 refreshRulePara1/2/3）。
    /// </summary>
    public int refreshRule;
    /// <summary>规则0：指定 ItemID。规则1/2：填0。规则3：与 2/3 列组合为宝石等级区间。</summary>
    public int refreshRulePara1;
    /// <summary>规则3：宝石 gemLevel。规则0/1/2：填0。</summary>
    public int refreshRulePara2;
    /// <summary>规则3：宝石 gemLevel。para3≠0 时区间为 [para2,para3]；para3=0 且 para1、para2&gt;0 时为 [para1,para2]。</summary>
    public int refreshRulePara3;
    public int minNum;//刷新数量最小值
    public int maxNum;//刷新数量最大值
}

[System.Serializable]
public class AffixRef : BaseRef
{
    public string name;
    /// <summary>
    /// 词缀品质：1绿,2蓝,3紫,4金。
    /// </summary>
    public int quality;
    public int scope; // 1=战斗阶段,2=准备阶段,3=局外
    public int triggerType;
    public int triggerPara1;
    public int triggerPara2;
    public int triggerPara3;
    public int triggerPara4;
    public int triggerPara5;
    public int triggerPara6;
    public int targetType;
    public int targetCamp; // 1=友方,2=敌方,3=自身
    public int targetPara1;
    public int targetPara2;
    public int targetPara3;
    public int targetPara4;
    public int effectType;
    public int effectPara1;
    public int effectPara2;
    public int effectPara3;
    public int effectPara4;
    public int effectPara5;
    public int effectPara6;
    public int effectPara7;
    public int effectPara8;
    public int durationMs;
    public int intervalMs;
    public int maxPerPhase;
    public int maxPerMatch;
    public int stackMode;
    public int maxStack;
    public int priority;
    /// <summary>
    /// 通用触发概率（千分比）；0=必然触发；适用于所有 triggerType。
    /// 在具体触发条件满足之后才做概率判定，不影响 triggerPara1~6 的各自语义。
    /// </summary>
    public int triggerChance;
    public string desc;
}

/// <summary>
/// 难度循环配置：每行=循环中的一个档位（按 id 升序组成循环序列）。
/// - 不配置难度名，只配置“加等级”的规则
/// - 最多 3 组配置：比例 + 加等级（例如 0.3 +1级，0.3 +2级）
/// </summary>
[System.Serializable]
public class DifficultyWaveStepRef : BaseRef
{
    // 组1
    public int ratio1; // 千分比：0~1000（例如 30% = 300）
    public int addLv1;   // >=0

    // 组2
    public int ratio2;
    public int addLv2;

    // 组3
    public int ratio3;
    public int addLv3;
}
