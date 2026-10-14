using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class TencentAdsMgr : BaseMgr<TencentAdsMgr>, IMgr
{
    private const string GameMode = "main_mode";
    private const int ItemTypeGold = 4;
    private const int ItemTypeAdFreeCard = 11;
    private const int ItemTypeCompose = 50;
    private const int ItemTypeOther = 68;

    private readonly Dictionary<int, int> loopItemUsage = new Dictionary<int, int>();

    private bool lifecyclePrepared;
    private bool pendingRegister;
    private bool pendingReactive;
    private bool sessionTutorialStarted;
    private bool sessionTutorialFinished;
    private bool loadFinished;
    private int reactiveBackflowDay;
    private Dictionary<string, object> enteredLevelProps;
    public int CurrentBattleToken { get; private set; }
    private bool levelEntered;
    private bool resultReported;
    private bool openIdReady;
    private int loopRewardedVideoCount;
    private float fightEnterRealtime;

    public override void Init()
    {
    }

    public override void InitData()
    {
        this.PrepareLaunchLifecycle();
    }

    public void PrepareLaunchLifecycle()
    {
        if (this.lifecyclePrepared)
        {
            return;
        }

        this.lifecyclePrepared = true;
        // Local saves are not authoritative for registration or reactivation.
        // Login must supply server decisions through OnServerUserLifecycle.
    }

    public void OnServerUserLifecycle(bool isNewUser, int backFlowDays)
    {
        if (backFlowDays != 0 && backFlowDays != 7 && backFlowDays != 14 && backFlowDays != 30)
            throw new ArgumentOutOfRangeException(nameof(backFlowDays));
        if (serverLifecycleReceived) return;
        serverLifecycleReceived = true;
        pendingRegister = isNewUser;
        pendingReactive = !isNewUser && backFlowDays > 0;
        reactiveBackflowDay = backFlowDays;
        TryFlushPendingUserLifecycle();
    }
    private bool serverLifecycleReceived;

    public void OnOpenIdReady(string openId)
    {
        if (string.IsNullOrEmpty(openId))
        {
            return;
        }

        this.openIdReady = true;
        if (TencentAdsBridge.IsSupportedRuntime)
        {
            TencentAdsBridge.SetOpenId(openId);
        }
        else if (Application.isEditor)
        {
            Debug.Log("[TencentAdsMock] identity ready");
        }

        this.TryFlushPendingUserLifecycle();
    }

    public void TrackLoadFinish()
    {
        if (loadFinished) return;
        loadFinished = true;
        this.TrackEvent("LOAD_FINISH");
    }

    public void TrackTutorialStart()
    {
        if (this.sessionTutorialStarted)
        {
            return;
        }

        this.sessionTutorialStarted = true;
        this.TrackEvent("TUTORIAL_START");
    }

    public void TrackTutorialFinish()
    {
        if (!sessionTutorialStarted || sessionTutorialFinished) return;
        sessionTutorialFinished = true;
        if (TencentAdsBridge.IsSupportedRuntime)
        {
            TencentAdsBridge.OnTutorialFinish();
            return;
        }

        if (Application.isEditor)
        {
            Debug.Log("[TencentAdsMock] TUTORIAL_FINISH");
        }
    }

    public void TrackLevelEnter()
    {
        if (levelEntered) return;
        LevelRef levelRef = this.ResolveCurrentLevelRef();
        if (levelRef == null)
        {
            return;
        }

        this.levelEntered = true;
        CurrentBattleToken++;
        this.resultReported = false;
        this.fightEnterRealtime = Time.realtimeSinceStartup;
        this.loopRewardedVideoCount = 0;
        this.loopItemUsage.Clear();
        this.enteredLevelProps = this.BuildLevelBaseProps(levelRef);
        this.TrackEvent("LEVEL_ENTER", new Dictionary<string, object>(enteredLevelProps));
    }

    public void TrackLevelResult(EFightBalanceType balanceType)
    {
        if (!this.levelEntered || this.resultReported)
        {
            return;
        }

        string eventName;
        switch (balanceType)
        {
            case EFightBalanceType.Win:
                eventName = "LEVEL_PASS";
                break;
            case EFightBalanceType.Fail:
                eventName = "LEVEL_LOSE";
                break;
            default:
                eventName = "LEVEL_EXIT";
                break;
        }

        Dictionary<string, object> props = new Dictionary<string, object>(enteredLevelProps);
        props["ad_cnt"] = this.loopRewardedVideoCount;
        props["duration"] = this.GetFightDurationSeconds();
        props["items"] = this.BuildItemsPayload();

        this.TrackEvent(eventName, props);

        this.resultReported = true;
        this.levelEntered = false;
        this.fightEnterRealtime = 0f;
        this.loopRewardedVideoCount = 0;
        this.loopItemUsage.Clear();
    }

    public void TrackRewardedAdClick(AdMgr.AdBizSlot slot)
    {
        this.TrackAdPlacementEvent("AD_CLICK", slot);
        TrackRewardedBusiness("click", slot);
    }

    public void TrackRewardedPlacementShown(AdMgr.AdBizSlot slot)
    {
        this.TrackAdPlacementEvent("AD_PLACEMENT_SHOW", slot);
        TrackRewardedBusiness("show", slot);
    }

    public void TrackRewardedVideoFinished(AdMgr.AdBizSlot slot, int battleToken = -1)
    {
        this.TrackAdPlacementEvent("AD_VIDEO_FINISH", slot);
        TrackRewardedBusiness("success", slot);
        if (levelEntered && !resultReported && battleToken == CurrentBattleToken) this.loopRewardedVideoCount++;
    }

    public void TrackRewardedBusiness(string outcome, AdMgr.AdBizSlot slot, string error = null)
    {
        if (!TencentAdsBridge.IsSupportedRuntime && !Application.isEditor) return;
        try
        {
            DataReportMgr.Instance.TrackEvent("rewarded_entry_" + outcome, new Dictionary<string, object>
            {
                { "entry_type", slot.ToString() }, { "battle_token", CurrentBattleToken },
                { "in_battle", levelEntered }, { "error", error ?? string.Empty }
            });
        }
        catch (Exception) { Debug.LogWarning("[TencentAds] business analytics unavailable"); }
    }

    public void TrackSoldierUpgrade(int goldCost, int fragmentCost)
    {
        this.AddLoopItemUsage(ItemTypeGold, goldCost);
        this.AddLoopItemUsage(ItemTypeOther, fragmentCost);
    }

    public void TrackShopGoldPurchase(int goldCost)
    {
        this.AddLoopItemUsage(ItemTypeGold, goldCost);
    }

    public void TrackAdFreeTicketUse()
    {
        this.AddLoopItemUsage(ItemTypeAdFreeCard, 1);
    }

    public void TrackGemCompose()
    {
        this.AddLoopItemUsage(ItemTypeCompose, 1);
    }

    public void TrackGemDecompose()
    {
        this.AddLoopItemUsage(ItemTypeOther, 1);
    }

    private void TryFlushPendingUserLifecycle()
    {
        if (!this.serverLifecycleReceived || !this.openIdReady)
        {
            return;
        }

        if (this.pendingRegister)
        {
            if (TencentAdsBridge.IsSupportedRuntime)
            {
                TencentAdsBridge.OnRegister();
            }
            else if (Application.isEditor)
            {
                Debug.Log("[TencentAdsMock] REGISTER");
            }

            this.pendingRegister = false;
        }
        else if (this.pendingReactive)
        {
            this.TrackEvent(
                "RE_ACTIVE",
                new Dictionary<string, object>
                {
                    { "backFlowDay", reactiveBackflowDay }
                });
            this.pendingReactive = false;
        }

    }

    private void TrackAdPlacementEvent(string eventName, AdMgr.AdBizSlot slot)
    {
        this.TrackEvent(
            eventName,
            new Dictionary<string, object>
            {
                { "ad_placement_name", this.GetAdPlacementName(slot) }
            });
    }

    private void TrackEvent(string eventName, Dictionary<string, object> props = null)
    {
        if (string.IsNullOrEmpty(eventName))
        {
            return;
        }

        if (TencentAdsBridge.IsSupportedRuntime)
        {
            TencentAdsBridge.Track(eventName, props);
            return;
        }

        if (Application.isEditor)
        {
            string detail = props == null ? string.Empty : JsonConvert.SerializeObject(props);
            Debug.Log($"[TencentAdsMock] {eventName} {detail}");
        }
    }

    private Dictionary<string, object> BuildLevelBaseProps(LevelRef levelRef)
    {
        string levelName = string.IsNullOrEmpty(levelRef.scoreName) ? levelRef.name : levelRef.scoreName;
        if (string.IsNullOrEmpty(levelName))
        {
            levelName = levelRef.id.ToString();
        }

        return new Dictionary<string, object>
        {
            { "enter_level_id", this.ResolveEnterLevelProgress(levelRef) },
            { "enter_level_name", levelName },
            { "game_mode", GameMode },
            { "level_id", levelRef.id },
            { "coin_amount", PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null ? PlayerMgr.Instance.vo.Money : 0 },
            { "level_value", PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null ? PlayerMgr.Instance.vo.Lv : 0 },
        };
    }

    private List<Dictionary<string, int>> BuildItemsPayload()
    {
        List<Dictionary<string, int>> payload = new List<Dictionary<string, int>>();
        if (this.loopItemUsage.Count <= 0)
        {
            return payload;
        }

        List<int> itemTypes = new List<int>(this.loopItemUsage.Keys);
        itemTypes.Sort();
        for (int i = 0; i < itemTypes.Count; i++)
        {
            int itemType = itemTypes[i];
            int itemNum = this.loopItemUsage[itemType];
            if (itemNum <= 0)
            {
                continue;
            }

            payload.Add(
                new Dictionary<string, int>
                {
                    { "item_type", itemType },
                    { "item_num", itemNum }
                });
        }

        return payload;
    }

    private void AddLoopItemUsage(int itemType, int itemNum)
    {
        if (!levelEntered || resultReported || itemType <= 0 || itemNum <= 0)
        {
            return;
        }

        if (this.loopItemUsage.ContainsKey(itemType))
        {
            this.loopItemUsage[itemType] += itemNum;
        }
        else
        {
            this.loopItemUsage[itemType] = itemNum;
        }
    }

    private float ResolveEnterLevelProgress(LevelRef levelRef)
    {
        if (levelRef == null || levelRef.currPoint <= 0 || LevelMgr.Instance == null || LevelMgr.Instance.vo == null)
        {
            return 0f;
        }

        float progress = Mathf.Clamp01(LevelMgr.Instance.vo.LevelStep / (float)levelRef.currPoint);
        return (float)Math.Round(progress, 2, MidpointRounding.AwayFromZero);
    }

    private int GetFightDurationSeconds()
    {
        if (this.fightEnterRealtime <= 0f)
        {
            return 0;
        }

        return Mathf.Max(0, Mathf.RoundToInt(Time.realtimeSinceStartup - this.fightEnterRealtime));
    }

    private LevelRef ResolveCurrentLevelRef()
    {
        if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
        {
            return LevelMgr.Instance.data.levelRef;
        }

        if (FightMgr.Instance != null &&
            FightMgr.Instance.data != null &&
            FightMgr.Instance.data.enemyData != null)
        {
            return FightMgr.Instance.data.enemyData.levelRef;
        }

        return null;
    }

    private int GetAdPlacementName(AdMgr.AdBizSlot slot)
    {
        switch (slot)
        {
            case AdMgr.AdBizSlot.MainGetGold:
                return 4;
            case AdMgr.AdBizSlot.DailyReward:
                return 13;
            case AdMgr.AdBizSlot.FightSpeedUp:
                return 9;
            case AdMgr.AdBizSlot.FightSettlementDoubleReward:
                return 10;
            case AdMgr.AdBizSlot.BuyItem:
            case AdMgr.AdBizSlot.FightBuff:
            case AdMgr.AdBizSlot.FightSettlementWaiveFailScore:
            default:
                return 68;
        }
    }

}
