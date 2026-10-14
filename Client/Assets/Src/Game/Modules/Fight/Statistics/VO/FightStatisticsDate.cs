using System.Collections.Generic;
using UnityEngine;

public enum EFightSettlementAdType
{
    None = 0,
    DoubleReward = 1,
    WaiveFailScore = 2,
}

/// <summary>
/// 
/// 长工
/// 2023-11-24 19:10
/// </summary>
public class FightStatisticsDate : BaseData
{
    //关卡结果0没结果,1胜利,2失败,3退出
    public int levelResult;  //关卡结果0没结果,1胜利,2失败,3退出
    /// <summary>
    /// 本场战斗结算奖励是否已经发放（用于防止“结算界面/确定按钮被重复触发”导致重复发奖）
    /// </summary>
    public bool rewardsGranted;
    public bool settlementAdApplied;
    public EFightSettlementAdType settlementAdType;
    public bool hideFailScoreVisual;
    //
    public int allIntegral;//总积分
    public int integral;//积分
    public int multiple;//积分加成
    public int refreshTimes;//三选一刷新次数
    // public bool isFree;//是否免费
    // public bool isWeapon;//是否武器
    //
    // public Dictionary<int, int> dropItems;
    public Transform moneyBox;//货币
    public Transform moneyBoxTopParent;//上面父类
    public Dictionary<int, BasePropListItemData> itemDatas;//
    public Dictionary<int, BasePropListItemData> adBonusItemDatas;
    public FightBalanceItemData gold;//金币
    public FightBalanceItemData score;//积分
    public int passRewardItemId;
    public int passRewardNum;
    public int adPassRewardItemId;
    public int adPassRewardNum;
    public int money;//金币
    // public int moneyB;//金币

    public override void Init()
    {
        base.Init();
        // this.dropItems = new Dictionary<int, int>();
        this.itemDatas = new Dictionary<int, BasePropListItemData>();
        this.adBonusItemDatas = new Dictionary<int, BasePropListItemData>();
        this.rewardsGranted = false;
        this.settlementAdApplied = false;
        this.settlementAdType = EFightSettlementAdType.None;
        this.hideFailScoreVisual = false;

        this.gold = new FightBalanceItemData();
        gold.SetRef(PropMgr.Instance.GetMoneyRef(EPlayerResourseType.Gold));
        this.score = new FightBalanceItemData();
        score.SetRef(PropMgr.Instance.GetMoneyRef(EPlayerResourseType.Score));
        this.passRewardItemId = 0;
        this.passRewardNum = 0;
        this.adPassRewardItemId = 0;
        this.adPassRewardNum = 0;
    }
    public void OnPrepare()
    {
        // this.allIntegral = 0;
        // this.dropItems.Clear();
    }
    public void OnStartNextLevelStep()
    {
        this.allIntegral = 0;
        this.integral = 0;
        this.refreshTimes = 4;

    }
    public override void OnReset()
    {
        base.OnReset();

        this.allIntegral = 0;
        this.levelResult = 0;
        this.rewardsGranted = false;
        this.settlementAdApplied = false;
        this.settlementAdType = EFightSettlementAdType.None;
        this.hideFailScoreVisual = false;
        // this.eliteNum = 0;
        // this.bossNum = 0;
        // this.cellNum = 0;
        this.integral = 0;
        this.money = 0;
        // this.moneyB = 0;
        this.refreshTimes = 4;
        this.passRewardItemId = 0;
        this.passRewardNum = 0;
        this.adPassRewardItemId = 0;
        this.adPassRewardNum = 0;
        // this.isFree = false;
        // this.isWeapon = false;
        // this.dropItems.Clear();
        this.itemDatas.Clear();
        this.adBonusItemDatas.Clear();
        // this.gold.OnReset();
        // this.dimond.OnReset();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartScore()
    {
        this.allIntegral += this.integral * this.multiple;
        this.integral = 0;

    }

}
