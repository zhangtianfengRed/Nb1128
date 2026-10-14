using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗统计
/// 长工
/// 2023-11-24 19:25
/// </summary>
public class FightStatisticsMgr : BaseMgr<FightStatisticsMgr>, IMgr
{
    // 段位分结算参数（tb_global_ref）
    private const int GLOBAL_SCORE_WIN_BASE = 1000048;      // 胜利基础分 A（默认 14）
    private const int GLOBAL_SCORE_WIN_PER_ROUND = 1000049; // 每回合额外分 B（默认 2）
    private const int GLOBAL_SCORE_WIN_MAX = 1000050;       // 胜利加分上限 Max（默认 30）
    private const int GLOBAL_SCORE_FAIL_LOSS = 1000051;     // 失败扣分 C（默认 20）
    private const int DEFAULT_SCORE_WIN_BASE = 14;
    private const int DEFAULT_SCORE_WIN_PER_ROUND = 2;
    private const int DEFAULT_SCORE_WIN_MAX = 30;
    private const int DEFAULT_SCORE_FAIL_LOSS = 20;

    public MapData data;

    //
    public event System.Action ChangeIntegral;
    public event System.Action ChangeFightMoney;
    public event System.Action ChangeRefreshTimes;
    public event System.Action ChangeRoundDamageStatistics;

    private readonly FightRoundDamageStatistics roundDamageStatistics = new FightRoundDamageStatistics();

    public override void Init()
    {
        base.Init();

        this.roundDamageStatistics.Reset();
    }
    public void OnChangeIntegral(int val)
    {
        // this.AddEquipItemEffect("+" + (int)val);
        this.data.fightStatisticsDate.integral += val;
        // this.OnSetDropItems(PropMgr.Instance.data.expId, (int)this.data.fightStatisticsDate.allIntegral);
        this.ChangeIntegral?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool HasIntegral(float val, bool orPrompt = false)
    {
        bool flag = this.data.fightStatisticsDate.allIntegral >= val;
        if (!flag && orPrompt)
        {
            PromptMgr.Instance.ShowRollPrompt("金币不足");
        }
        return flag;
    }
    public void OnChangeRefreshTimes(int val)
    {
        this.data.fightStatisticsDate.refreshTimes += val;
        this.ChangeRefreshTimes?.Invoke();
    }
    public bool HasRefreshTimes(int val, bool orPrompt = false)
    {
        bool flag = this.data.fightStatisticsDate.refreshTimes >= val;
        if (!flag && orPrompt)
        {
            PromptMgr.Instance.ShowRollPrompt("刷新次数不足");
        }
        return flag;
    }

    public void ResetRoundDamageStatistics()
    {
        this.roundDamageStatistics.Reset();
        this.ChangeRoundDamageStatistics?.Invoke();
    }

    public void RecordRoundDamage(BaseLiving sourceLiving, HurtData hurtData)
    {
        if (sourceLiving == null || hurtData == null)
        {
            return;
        }
        if (sourceLiving.Camp != ERoleCamp.A || hurtData.hurtVal <= 0f)
        {
            return;
        }
        if (!(sourceLiving.livingData is SoliderData soliderData) || soliderData.Ref == null)
        {
            return;
        }

        this.roundDamageStatistics.AddDamage(
            soliderData.Ref.soliderType,
            soliderData.Ref.name,
            sourceLiving.GetInstanceID(),
            hurtData.hurtVal);
        this.ChangeRoundDamageStatistics?.Invoke();
    }

    public List<FightRoundDamageTypeStatistics> GetRoundDamageStatistics(EFightDamageStatisticsMode mode)
    {
        return this.roundDamageStatistics.GetSortedList(mode);
    }
    private void AddEquipItemEffect(string str)
    {
        GameObject parent = GameUI.Instance.sceneTip;
        // 
        string url = "Prefab/TD/FloatText_Chest";
        Transform parentTf = parent != null ? parent.transform : null;
        string poolKey = FightPoolMgr.MakeKey(url, nameof(FloatingText3D));
        GameObject obj = FightPoolMgr.Instance.Spawn(
            poolKey,
            url,
            parentTf,
            FightPoolCategory.FloatingText,
            worldPositionStays: false,
            maxCache: -1,
            activate: false
        );
        if (obj == null) return;
        FloatingText3D floatingText = obj.GetComponentInChildren<FloatingText3D>(true);
        if (floatingText != null) floatingText.SetText(str);
        obj.transform.position = this.data.fightStatisticsDate.moneyBox.position;
        obj.SetActive(true);
    }
    /// <summary>
    /// 结算
    /// </summary>
    public void OnSettlement()
    {
        if (this.data.enemyData.levelRef == null) return;

        // 主动退出（与失败区分）：不结算任何奖励/惩罚
        // levelResult: 0无结果,1胜利,2失败,3退出
        if (this.data.fightStatisticsDate.levelResult == 3)
        {
            this.data.fightStatisticsDate.itemDatas.Clear();
            this.data.fightStatisticsDate.gold.num = 0;
            this.data.fightStatisticsDate.score.num = 0;
            this.data.fightStatisticsDate.passRewardItemId = 0;
            this.data.fightStatisticsDate.passRewardNum = 0;
            return;
        }
        // Debug.Log(this.data.enemyData.levelRef.dropId);
        DropRef dropRef = PropMgr.Instance.GetRef(this.data.enemyData.levelRef.dropId);
        // int length = this.data.enemyData.currStrategyNum - 1;
        // if (this.data.fightStatisticsDate.levelResult == 1)
        // {
        //     length = this.data.enemyData.levelRef.num;
        // }
        // Debug.Log(length);

        FightBalanceItemData money = this.data.fightStatisticsDate.gold;
        FightBalanceItemData score = this.data.fightStatisticsDate.score;
        this.data.fightStatisticsDate.passRewardItemId = 0;
        this.data.fightStatisticsDate.passRewardNum = 0;
        // int DropChanceMax = 10000;
        int index;
        int itemId;
        Dictionary<int, BasePropListItemData> itemDatas = this.data.fightStatisticsDate.itemDatas;
        itemDatas.Clear();
        FightBalanceItemData itemData;

        FightAffixSettlementResult settlementAffix = null;
        if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            settlementAffix = FightMgr.Instance.affixMgr.BuildSettlementResult(this.data.fightStatisticsDate.levelResult == 1);
        }
        float rewardMul = settlementAffix != null ? Mathf.Max(0f, settlementAffix.rewardMul) : 1f;
        float scoreMul = settlementAffix != null ? Mathf.Max(0f, settlementAffix.scoreMul) : 1f;

        int length;
        if (this.data.fightStatisticsDate.levelResult == 1)
        {
            int winScore = this.GetWinScoreByRound();
            this.data.enemyData.winScore = winScore;
            this.data.enemyData.failScore = -this.GetFailLossScore();
            money.num = this.ApplySettlementMultiplier(dropRef.money, rewardMul);
            score.num = this.ApplySettlementMultiplier(winScore, scoreMul);
            length = this.ApplySettlementMultiplier(dropRef.fragmentNum, rewardMul);

        }
        else
        {
            int failLoss = this.GetFailLossScore();
            this.data.enemyData.failScore = -failLoss;
            money.num = this.ApplySettlementMultiplier(dropRef.failMoney, rewardMul);
            score.num = -failLoss;
            length = this.ApplySettlementMultiplier(dropRef.failFragmentNum, rewardMul);

        }
        // 战斗随机碎片掉落池：真实已解锁角色 + 三个可通过对局碎片解锁的特殊兵种。
        // 商城、礼包仍使用严格的真实已解锁池，不共享这里的例外。
        int[] fragmentWeights = PlayerMgr.Instance != null
            ? PlayerMgr.Instance.GetBattleEligibleCharacterFragmentIdArray()
            : new int[0];
        if (fragmentWeights == null || fragmentWeights.Length == 0)
        {
            if (length > 0)
            {
                Debug.LogWarning("[FightStatisticsMgr] 未发放随机角色碎片：战斗可掉落角色碎片池为空");
            }
            length = 0;
        }
        for (int i = 0; i < length; i++)
        {
            // if (NumberUtils.GetSuccessProbability(dropRef.moneyDropChance, DropChanceMax))
            //     money.num += dropRef.money;
            // if (NumberUtils.GetSuccessProbability(dropRef.dimondDropChance, DropChanceMax))
            //     dimond.num += dropRef.dimond;
            // if (NumberUtils.GetSuccessProbability(dropRef.fragmentDropChance, DropChanceMax))
            {
                // for (int j = 0; j < dropRef.fragmentNum; j++)
                // {
                index = NumberUtils.GetRange(fragmentWeights.Length);
                itemId = fragmentWeights[index];
                // index = NumberUtils.GetWeightIndex(dropRef.fragmentWeights);
                // itemId = dropRef.fragments[index];

                if (!itemDatas.ContainsKey(itemId))
                {
                    itemData = new FightBalanceItemData();
                    itemData.type = itemId;
                    itemDatas.Add(itemId, itemData);
                    itemData.num = 1;
                    // if (HeroMgr.Instance.HasType(itemId))
                    {
                        itemData.SetRef(PropMgr.Instance.GetItemRef(itemId));
                        // itemData.SetHeroRef(HeroMgr.Instance.GetRefByLv(itemId, 0));
                    }
                    // else if (FrontWeaponMgr.Instance.HasType(fragmentType))
                    // {
                    //     itemData.SetRef(PropMgr.Instance.GetItemRef(FrontWeaponMgr.Instance.GetRefByLv(fragmentType, 0).itemId));
                    // }
                }
                else
                {
                    itemDatas[itemId].num += 1;
                }
                // }
            }
        }

        // 通关（进度满跨段）额外奖励：由 Level 表配置（通常为“正好解锁兵种需要的碎片”）
        if (LevelMgr.Instance.IsUpLv(score.num))
        {
            LevelRef levelRef = this.data.enemyData.levelRef;
            if (levelRef != null && levelRef.passRewardItemId > 0 && levelRef.passRewardNum > 0)
            {
                int passRewardNum = this.ApplySettlementMultiplier(levelRef.passRewardNum, rewardMul);
                if (passRewardNum <= 0)
                {
                    passRewardNum = levelRef.passRewardNum;
                }
                itemId = levelRef.passRewardItemId;
                if (!itemDatas.ContainsKey(itemId))
                {
                    itemData = new FightBalanceItemData();
                    itemData.type = itemId;
                    itemDatas.Add(itemId, itemData);
                    itemData.num = passRewardNum;
                    itemData.SetRef(PropMgr.Instance.GetItemRef(itemId));
                }
                else
                {
                    itemDatas[itemId].num += passRewardNum;
                }
                this.data.fightStatisticsDate.passRewardItemId = itemId;
                this.data.fightStatisticsDate.passRewardNum = passRewardNum;
            }
        }
        if (money.num != 0)
            this.data.fightStatisticsDate.itemDatas.Add(money.Ref.id, money);
        if (score.num != 0)
            this.data.fightStatisticsDate.itemDatas.Add(score.Ref.id, score);



    }

    private int ApplySettlementMultiplier(int baseValue, float mul)
    {
        if (baseValue <= 0)
        {
            return baseValue;
        }
        if (mul <= 0f)
        {
            return 0;
        }
        if (Mathf.Approximately(mul, 1f))
        {
            return baseValue;
        }
        int v = Mathf.RoundToInt(baseValue * mul);
        return Mathf.Max(0, v);
    }

    private int GetWinScoreByRound()
    {
        int baseScore = this.GetGlobalIntOrDefault(GLOBAL_SCORE_WIN_BASE, DEFAULT_SCORE_WIN_BASE);
        int perRound = this.GetGlobalIntOrDefault(GLOBAL_SCORE_WIN_PER_ROUND, DEFAULT_SCORE_WIN_PER_ROUND);
        int maxScore = this.GetGlobalIntOrDefault(GLOBAL_SCORE_WIN_MAX, DEFAULT_SCORE_WIN_MAX);

        if (baseScore < 0) baseScore = 0;
        if (perRound < 0) perRound = 0;
        if (maxScore < 0) maxScore = 0;

        int roundCount = this.GetRoundCountForSettlement();
        int score = baseScore + perRound * roundCount;
        if (maxScore > 0 && score > maxScore)
        {
            score = maxScore;
        }
        return score;
    }

    private int GetFailLossScore()
    {
        int loss = this.GetGlobalIntOrDefault(GLOBAL_SCORE_FAIL_LOSS, DEFAULT_SCORE_FAIL_LOSS);
        if (loss < 0) loss = 0;
        return loss;
    }

    private int GetRoundCountForSettlement()
    {
        if (this.data == null || this.data.enemyData == null)
        {
            return 0;
        }

        // EnemyData.choiceNums：每次 OnStartArrange() 递增 1，可作为“已进行回合数”。
        int round = this.data.enemyData.choiceNums;
        if (round < 0) round = 0;
        return round;
    }

    private int GetGlobalIntOrDefault(int globalId, int defaultValue)
    {
        if (PlayerMgr.Instance == null)
        {
            return defaultValue;
        }
        try
        {
            int v = PlayerMgr.Instance.GetGlobalVal(globalId);
            return v > 0 ? v : defaultValue;
        }
        catch
        {
            return defaultValue;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    // public void OnChangeFightMoneyB(int val)
    // {
    //     this.data.fightStatisticsDate.moneyB += val;
    // }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeFightMoney(int val)
    {
        this.data.fightStatisticsDate.money += val;
        this.ChangeFightMoney?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool HasFightMoney(int val, bool orPrompt = true)
    {
        bool flag = this.data.fightStatisticsDate.money >= val;
        if (flag)
        {
            return true;
        }
        if (orPrompt)
        {
            PromptMgr.Instance.ShowRollPrompt("金币不足");
        }
        return false;
    }
    /// <summary>
    /// 获取利息
    /// </summary>
    public int GetInterest()
    {
        int val = this.data.fightStatisticsDate.money / 5;
        return val;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartScore()
    {
        this.data.fightStatisticsDate.OnStartScore();
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnChangeDropItems(int id, int val)
    // {
    //     int currVal = val;
    //     if (this.data.fightStatisticsDate.dropItems.ContainsKey(id))
    //     {
    //         currVal += this.data.fightStatisticsDate.dropItems[id];
    //     }
    //     this.data.fightStatisticsDate.dropItems[id] = currVal;
    // }
    // public void OnSetDropItems(int id, int val)
    // {
    //     this.data.fightStatisticsDate.dropItems[id] = val;
    // }
    // public int GetDropItemNum(int id)
    // {
    //     return this.data.fightStatisticsDate.dropItems[id];
    // }
}
