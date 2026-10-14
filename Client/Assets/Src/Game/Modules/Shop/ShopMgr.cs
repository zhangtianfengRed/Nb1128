using System;
using System.Collections.Generic;
using UnityEngine;

public enum ShopDailyRefreshDecision
{
    None = 0,
    Initialize = 1,
    Refresh = 2,
}

/// <summary>
/// 商店管理器
/// 长工
/// 2025-01-XX
/// </summary>
public class ShopMgr : BaseMgr<ShopMgr>, IMgr
{
    /// <summary>
    /// 每日特惠：当天固定展示的已拥有英雄碎片广告商品。
    /// ItemId/buyCount 与其他商品一同保存在 ShopVO，跨重进稳定，并随已有每日商店刷新重置。
    /// </summary>
    public const int DailyOwnedHeroFragmentShopId = 10;
    public const int DailyRandomOwnedHeroFragmentShopId = 11;
    private const string DailyOwnedHeroFragmentEntryType = "daily_owned_hero_fragment_ad";
    private const string DailyRandomOwnedHeroFragmentEntryType = "daily_random_owned_hero_fragments_ad";
    private const string DailyOwnedHeroFragmentPage = "main_shop";

    public ShopVO vo;
    public ShopData data;

    private Dictionary<int, ShopRef> shopRefs;
    private Dictionary<int, DailyRewardRef> dailyRewardRefs;
    private Dictionary<int, List<DailyRewardRef>> dailyRewardRefsByRound;//按轮次分组的奖励配置
    private Dictionary<int, ItemRef> itemRefs;
    private Dictionary<int, int> fragmentItemQualityByItemId;//碎片道具id -> 品质

    public event System.Action RefreshShop;//刷新商店
    public event System.Action<ShopItemData> BuyItem;//购买物品
    public event System.Action RefreshDailyReward;//刷新每日奖励
    public event System.Action<int> ClaimDailyReward;//领取每日奖励（参数：轮次）

    /// <summary>
    /// 最近一次“领取每日奖励”实际发放到背包的物品列表（已包含解包结果）
    /// 仅用于UI展示（通用奖励弹窗）
    /// </summary>
    public List<PopupData.ItemStack> LastDailyRewardGrantedItems { get; private set; }

    public bool IsDailyOwnedHeroFragmentOffer(ShopItemData itemData)
    {
        return itemData != null && itemData.shopId == DailyOwnedHeroFragmentShopId;
    }

    /// <summary>每日特惠的两种已拥有英雄碎片广告入口。</summary>
    public bool IsDailyHeroFragmentAdOffer(ShopItemData itemData)
    {
        return itemData != null && (itemData.shopId == DailyOwnedHeroFragmentShopId || itemData.shopId == DailyRandomOwnedHeroFragmentShopId);
    }

    /// <summary>仅由已经实例化并可见的商城卡调用，避免隐藏入口产生曝光数据。</summary>
    public void TrackDailyOwnedHeroFragmentOfferShown(ShopItemData itemData)
    {
        this.TrackDailyHeroFragmentOffer("show", itemData, null);
    }

    public void TrackDailyOwnedHeroFragmentOfferTriggered(ShopItemData itemData)
    {
        this.TrackDailyHeroFragmentOffer("click", itemData, null);
    }

    private void TrackDailyOwnedHeroFragmentOfferSucceeded(ShopItemData itemData)
    {
        this.TrackDailyHeroFragmentOffer("success", itemData, null);
    }

    private void TrackDailyOwnedHeroFragmentOfferFailed(ShopItemData itemData, string error)
    {
        this.TrackDailyHeroFragmentOffer("failure", itemData, error);
    }

    private void TrackDailyHeroFragmentOffer(string eventPhase, ShopItemData itemData, string error)
    {
        if (!this.IsDailyHeroFragmentAdOffer(itemData) || DataReportMgr.Instance == null)
        {
            return;
        }

        // 已领完的卡仍会保留在每日特惠列表中，但不是可曝光的新商业入口。
        if (eventPhase == "show" && itemData.shopRef != null && itemData.shopRef.buyLimit > 0 && itemData.buyCount >= itemData.shopRef.buyLimit)
        {
            return;
        }

        bool isRandomReward = itemData.shopId == DailyRandomOwnedHeroFragmentShopId;
        string entryType = isRandomReward ? DailyRandomOwnedHeroFragmentEntryType : DailyOwnedHeroFragmentEntryType;
        string eventPrefix = isRandomReward ? "daily_random_owned_hero_fragment_offer" : "daily_owned_hero_fragment_offer";

        Dictionary<string, object> props = new Dictionary<string, object>
        {
            { "entry_type", entryType },
            { "page", DailyOwnedHeroFragmentPage },
            { "shop_id", itemData.shopId },
            { "fragment_item_id", itemData.itemId },
            { "fragment_count", itemData.num },
            { "buy_count", itemData.buyCount },
            { "reward_distribution", isRandomReward ? "independent_owned_hero_fragment_draws" : "daily_fixed_owned_hero_fragment" }
        };
        if (!string.IsNullOrEmpty(error))
        {
            props["error"] = error;
        }

        DataReportMgr.Instance.TrackEvent($"{eventPrefix}_{eventPhase}", props);
    }

    public override void Init()
    {
        base.Init();

        this.vo = GameData.Instance.shopVO;
        this.data = new ShopData();

        // 加载商店配置
        this.shopRefs = RefMgr.Instance.GetShopRefs();
        
        // 加载每日奖励配置
        this.dailyRewardRefs = RefMgr.Instance.GetDailyRewardRefs();
        this.dailyRewardRefsByRound = new Dictionary<int, List<DailyRewardRef>>();
        foreach (var rewardRef in this.dailyRewardRefs.Values)
        {
            if (!this.dailyRewardRefsByRound.ContainsKey(rewardRef.round))
            {
                this.dailyRewardRefsByRound[rewardRef.round] = new List<DailyRewardRef>();
            }
            this.dailyRewardRefsByRound[rewardRef.round].Add(rewardRef);
        }

        // 加载物品配置（用于稀有度/品质展示）
        this.itemRefs = RefMgr.Instance.GetItemRefs();

        this.BuildFragmentItemQualityCache();
    }

    private void BuildFragmentItemQualityCache()
    {
        this.fragmentItemQualityByItemId = new Dictionary<int, int>();
        Dictionary<int, SoliderRef> soliderRefs = RefMgr.Instance.GetSoliderRefs();
        foreach (var soliderRef in soliderRefs.Values)
        {
            if (soliderRef.itemId > 0 && !this.fragmentItemQualityByItemId.ContainsKey(soliderRef.itemId))
            {
                this.fragmentItemQualityByItemId[soliderRef.itemId] = soliderRef.quality;
            }
        }
    }

    /// <summary>
    /// 获取物品品质/稀有度（用于UI展示背景）
    /// - 优先使用 ItemRef.rarity（0/1/2/3）
    /// - 若未配置（rarity<=0），且是“英雄碎片道具”，则回退用 SoliderRef.quality 映射值
    /// </summary>
    public int GetItemQuality(int itemId)
    {
        if (itemId <= 0)
        {
            return 0;
        }

        // 1) Item表显式配置的稀有度
        if (this.itemRefs != null)
        {
            ItemRef itemRef;
            if (this.itemRefs.TryGetValue(itemId, out itemRef) && itemRef != null)
            {
                int r = Mathf.Clamp(itemRef.rarity, 0, 3);
                if (r > 0)
                {
                    return r;
                }
            }
        }

        // 2) 碎片道具回退到英雄品质
        if (this.fragmentItemQualityByItemId != null)
        {
            int q;
            if (this.fragmentItemQualityByItemId.TryGetValue(itemId, out q))
            {
                return q;
            }
        }

        // 3) 其它道具：允许返回0（普通）
        if (this.itemRefs != null)
        {
            ItemRef itemRef;
            if (this.itemRefs.TryGetValue(itemId, out itemRef) && itemRef != null)
            {
                return Mathf.Clamp(itemRef.rarity, 0, 3);
            }
        }
        return 0;
    }

    public override void InitData()
    {
        base.InitData();
        this.InitShopItems();
        this.InitDailyRewardItems();
        this.CheckDailyRefresh();
        this.CheckDailyRewardRefresh();
        
        // 注册定时检查，每秒检查一次是否跨天（游戏运行中过了0点）
        TimeManager.Instance.Loop(1, int.MaxValue, this.OnCheckDailyRefresh);
    }

    /// <summary>
    /// 初始化商店物品
    /// </summary>
    private void InitShopItems()
    {
        string shopItemsStr = this.vo.ShopItemsStr;
        if (shopItemsStr == "")
        {
            // 首次初始化同时落当天日期，避免紧接着的 CheckDailyRefresh 再刷一次。
            this.vo.LastRefreshDate = DateTime.Now.Date.ToString("yyyy-MM-dd");
            this.RefreshAllShopItems();
            return;
        }

        // 从字符串加载商店物品
        string[] itemStrs = StringUtils.SpriteToString(shopItemsStr, ';');
        int length = itemStrs.Length - 1;
        for (int i = 0; i < length; i++)
        {
            int[] values = StringUtils.SpriteToInt(itemStrs[i], ',');
            if (values.Length >= 4)
            {
                int shopId = values[0];
                int itemId = values[1];
                int num = values[2];
                int buyCount = values[3];

                if (this.shopRefs.ContainsKey(shopId))
                {
                    ShopItemData itemData = new ShopItemData();
                    itemData.shopId = shopId;
                    itemData.itemId = itemId;
                    itemData.num = num;
                    itemData.buyCount = buyCount;
                    itemData.shopRef = this.shopRefs[shopId];
                    itemData.Init();

                    this.data.shopItems[shopId] = itemData;
                }
            }
        }

        this.RepairInvalidShopItemsFromSave();
        this.BackfillMissingShopSlotsFromConfig();
    }

    /// <summary>
    /// 导表新增商店行后，旧存档 <see cref="ShopVO.ShopItemsStr"/> 可能缺少对应 shopId；补生成并保存，避免只显示旧条目数量。
    /// </summary>
    private void BackfillMissingShopSlotsFromConfig()
    {
        if (this.shopRefs == null || this.data == null || this.data.shopItems == null)
        {
            return;
        }

        bool changed = false;
        foreach (ShopRef shopRef in this.shopRefs.Values)
        {
            if (shopRef == null)
            {
                continue;
            }

            int id = shopRef.id;
            if (this.data.shopItems.ContainsKey(id))
            {
                continue;
            }

            ShopItemData generated = this.GenerateShopItem(shopRef);
            if (generated != null)
            {
                this.data.shopItems[id] = generated;
                changed = true;
            }
            else
            {
                this.WarnUnexpectedUnavailableShopItem(shopRef, "旧存档补位");
            }
        }

        if (changed)
        {
            this.SaveShopItems();
        }
    }

    /// <summary>
    /// 旧存档可能写入 itemId=0（如历史配置/刷新 bug），加载后按配置重 Roll 并写回存档，避免商城无图标。
    /// </summary>
    private void RepairInvalidShopItemsFromSave()
    {
        bool changed = false;
        int[] shopIds = new int[this.data.shopItems.Count];
        this.data.shopItems.Keys.CopyTo(shopIds, 0);
        foreach (int shopId in shopIds)
        {
            ShopItemData item;
            if (!this.data.shopItems.TryGetValue(shopId, out item) || item == null || item.shopRef == null)
            {
                continue;
            }

            bool invalidRandomFragment = (IsRandomCharacterFragmentRule(item.shopRef.refreshRule)
                    || item.shopId == DailyRandomOwnedHeroFragmentShopId)
                && (PlayerMgr.Instance == null || !this.IsValidRandomFragmentForShop(item));
            if (item.itemId > 0 && !invalidRandomFragment)
            {
                continue;
            }

            int oldBuy = item.buyCount;
            ShopItemData regenerated = this.GenerateShopItem(item.shopRef);
            if (regenerated != null)
            {
                regenerated.buyCount = oldBuy;
                this.data.shopItems[shopId] = regenerated;
                changed = true;
            }
            else
            {
                this.WarnUnexpectedUnavailableShopItem(item.shopRef, "存档修复");
                this.data.shopItems.Remove(shopId);
                changed = true;
            }
        }

        if (changed)
        {
            this.SaveShopItems();
        }
    }

    /// <summary>
    /// 定时检查每日刷新（用于游戏运行中跨天检测）
    /// </summary>
    private void OnCheckDailyRefresh()
    {
        this.CheckDailyRefresh();
        this.CheckDailyRewardRefresh();
    }

    /// <summary>
    /// 检查每日刷新
    /// </summary>
    private void CheckDailyRefresh()
    {
        string lastRefreshDate = this.vo.LastRefreshDate;
        DateTime today = DateTime.Now.Date;
        ShopDailyRefreshDecision decision = ResolveDailyRefreshDecision(lastRefreshDate, today);
        if (decision == ShopDailyRefreshDecision.Initialize)
        {
            // 首次，设置当前日期
            this.vo.LastRefreshDate = today.ToString("yyyy-MM-dd");
            this.RefreshAllShopItems();
            return;
        }

        if (decision == ShopDailyRefreshDecision.Refresh)
        {
            if (DateTime.TryParse(lastRefreshDate, out DateTime lastDate))
                Debug.Log($"检测到跨天刷新：{lastDate.Date} -> {today}");
            else
                Debug.LogWarning($"[ShopMgr] 商店刷新日期无效，已重置: '{lastRefreshDate}'");

            this.vo.LastRefreshDate = today.ToString("yyyy-MM-dd");
            this.RefreshAllShopItems();
        }
    }

    public static ShopDailyRefreshDecision ResolveDailyRefreshDecision(string storedDate, DateTime today)
    {
        if (string.IsNullOrEmpty(storedDate))
        {
            return ShopDailyRefreshDecision.Initialize;
        }

        if (!DateTime.TryParse(storedDate, out DateTime stored))
        {
            return ShopDailyRefreshDecision.Refresh;
        }

        return today.Date > stored.Date ? ShopDailyRefreshDecision.Refresh : ShopDailyRefreshDecision.None;
    }

    /// <summary>
    /// 刷新所有商店物品
    /// </summary>
    public void RefreshAllShopItems()
    {
        Debug.Log("商店刷新开始");
        this.data.shopItems.Clear();

        foreach (var shopRef in this.shopRefs.Values)
        {
            ShopItemData itemData = this.GenerateShopItem(shopRef);
            if (itemData != null)
            {
                this.data.shopItems[shopRef.id] = itemData;
            }
            else
            {
                this.WarnUnexpectedUnavailableShopItem(shopRef, "全量刷新");
            }
        }

        this.SaveShopItems();
        
        // 派发刷新事件，通知UI更新
        Debug.Log($"商店刷新完成，共{this.data.shopItems.Count}个物品");
        this.RefreshShop?.Invoke();
    }

    /// <summary>规则3：由 refreshRulePara1/2/3 解析宝石 gemLevel 双闭区间。</summary>
    private static void ResolveRule3GemLevelRange(int para1, int para2, int para3, out int lo, out int hi)
    {
        if (para3 != 0)
        {
            lo = para2;
            hi = para3;
            return;
        }

        if (para1 > 0 && para2 > 0)
        {
            lo = para1;
            hi = para2;
            return;
        }

        lo = para2;
        hi = para3;
    }

    /// <summary>
    /// 生成商店物品
    /// </summary>
    private ShopItemData GenerateShopItem(ShopRef shopRef)
    {
        ShopItemData itemData = new ShopItemData();
        itemData.shopId = shopRef.id;
        itemData.shopRef = shopRef;
        itemData.buyCount = 0;
        itemData.Init();

        // 根据刷新规则生成物品
        switch (shopRef.refreshRule)
        {
            case 0: // 指定ID物品
                itemData.itemId = shopRef.refreshRulePara1;
                if (itemData.itemId <= 0)
                {
                    Debug.LogWarning($"[ShopMgr] refreshRule=0 但指定道具 id 无效 shopId={shopRef.id}");
                    return null;
                }

                break;
            case 1: // 随机角色碎片（仅已解锁角色）
                itemData.itemId = this.GetRandomUnlockedCharacterFragmentId();
                if (itemData.itemId <= 0)
                {
                    return null;
                }

                break;
            case 2: // 随机已解锁角色碎片
                itemData.itemId = shopRef.id == DailyOwnedHeroFragmentShopId
                    ? this.GetRandomUnlockedHeroFragmentId()
                    : this.GetRandomUnlockedCharacterFragmentId();
                if (itemData.itemId <= 0)
                {
                    return null;
                }

                break;
            case 3: // 随机宝石（refreshRulePara1/2/3）
                ResolveRule3GemLevelRange(shopRef.refreshRulePara1, shopRef.refreshRulePara2, shopRef.refreshRulePara3, out int gLo, out int gHi);
                itemData.itemId = this.GetRandomGemItemId(gLo, gHi);
                if (itemData.itemId <= 0)
                {
                    return null;
                }

                break;
            default:
                Debug.LogWarning($"未知的刷新规则: {shopRef.refreshRule}");
                return null;
        }

        // 生成数量
        itemData.num = NumberUtils.GetRange(shopRef.minNum, shopRef.maxNum);

        // 通用随机卡没有当日锁定的具体英雄，但仍必须有真实已拥有英雄才允许展示，避免成功广告后空发。
        if (shopRef.id == DailyRandomOwnedHeroFragmentShopId)
        {
            if (PlayerMgr.Instance == null)
            {
                return null;
            }

            int[] heroPool = PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray();
            if (heroPool == null)
            {
                return null;
            }

            if (heroPool.Length == 0)
            {
                return null;
            }
        }

        return itemData;
    }

    /// <summary>
    /// 刷新规则3：在 gemLevel 双闭区间内随机一个宝石道具 id（与解包类型3的 unpackPara2/3 语义一致）。
    /// </summary>
    private int GetRandomGemItemId(int levelEndpointA, int levelEndpointB)
    {
        List<int> pool = this.BuildGemItemIdsInLevelRange(levelEndpointA, levelEndpointB);
        if (pool == null || pool.Count == 0)
        {
            Debug.LogWarning($"刷新规则3：等级区间内无可用宝石 para2={levelEndpointA} para3={levelEndpointB}");
            return 0;
        }

        int randomIndex = NumberUtils.GetRange(0, pool.Count - 1);
        return pool[randomIndex];
    }

    private List<int> BuildGemItemIdsInLevelRange(int levelEndpointA, int levelEndpointB)
    {
        if (GemMgr.Instance != null)
        {
            return GemMgr.Instance.GetGemItemIdsInLevelRange(levelEndpointA, levelEndpointB);
        }

        GemMgr.NormalizeGemUnpackLevelRange(levelEndpointA, levelEndpointB, out int lo, out int hi);
        List<int> pool = new List<int>(16);
        if (this.itemRefs == null)
        {
            return pool;
        }

        foreach (KeyValuePair<int, ItemRef> kv in this.itemRefs)
        {
            ItemRef r = kv.Value;
            if (r == null || r.gemType <= 0 || r.id <= 0)
            {
                continue;
            }

            if (r.gemLevel >= lo && r.gemLevel <= hi)
            {
                pool.Add(r.id);
            }
        }

        return pool;
    }

    private static bool IsRandomCharacterFragmentRule(int refreshRule)
    {
        return refreshRule == 1 || refreshRule == 2;
    }

    private bool IsExpectedUnavailableShopItem(ShopRef shopRef)
    {
        if (shopRef == null || PlayerMgr.Instance == null)
        {
            return false;
        }

        if (shopRef.id == DailyOwnedHeroFragmentShopId || shopRef.id == DailyRandomOwnedHeroFragmentShopId)
        {
            int[] pool = PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray();
            return pool != null && pool.Length == 0;
        }

        if (!IsRandomCharacterFragmentRule(shopRef.refreshRule))
        {
            return false;
        }

        int[] characterPool = PlayerMgr.Instance.GetUnlockedCharacterFragmentIdArray();
        return characterPool != null && characterPool.Length == 0;
    }

    private static bool IsRandomFragmentShopItem(ShopRef shopRef)
    {
        return shopRef != null
            && (IsRandomCharacterFragmentRule(shopRef.refreshRule)
                || shopRef.id == DailyRandomOwnedHeroFragmentShopId);
    }

    private void WarnUnexpectedUnavailableShopItem(ShopRef shopRef, string context)
    {
        if (!IsRandomFragmentShopItem(shopRef) || this.IsExpectedUnavailableShopItem(shopRef))
        {
            return;
        }

        Debug.LogWarning($"[ShopMgr] {context}未能生成随机碎片商品 shopId={shopRef.id} refreshRule={shopRef.refreshRule}；PlayerMgr 或候选池状态异常");
    }

    private bool IsExpectedUnavailableDailyRewardItem(DailyRewardRef rewardRef)
    {
        if (rewardRef == null || !IsRandomCharacterFragmentRule(rewardRef.refreshRule) || PlayerMgr.Instance == null)
        {
            return false;
        }

        int[] pool = PlayerMgr.Instance.GetUnlockedCharacterFragmentIdArray();
        return pool != null && pool.Length == 0;
    }

    private void WarnUnexpectedUnavailableDailyRewardItem(DailyRewardRef rewardRef, string context)
    {
        if (rewardRef == null || !IsRandomCharacterFragmentRule(rewardRef.refreshRule)
            || this.IsExpectedUnavailableDailyRewardItem(rewardRef))
        {
            return;
        }

        Debug.LogWarning($"[ShopMgr] {context}未能生成随机碎片奖励 rewardId={rewardRef.id} refreshRule={rewardRef.refreshRule}；PlayerMgr 或候选池状态异常");
    }

    private bool IsValidRandomFragmentForShop(ShopItemData itemData)
    {
        if (itemData == null || PlayerMgr.Instance == null)
        {
            return false;
        }

        return itemData.shopId == DailyOwnedHeroFragmentShopId
            ? PlayerMgr.Instance.IsUnlockedHeroFragment(itemData.itemId)
            : itemData.shopId == DailyRandomOwnedHeroFragmentShopId
                ? itemData.itemId == 2003 && PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray().Length > 0
            : PlayerMgr.Instance.IsUnlockedCharacterFragment(itemData.itemId);
    }

    /// <summary>所有随机角色碎片商品/奖励共用同一个“真实已解锁角色”池。</summary>
    private int GetRandomUnlockedCharacterFragmentId()
    {
        if (PlayerMgr.Instance == null)
        {
            return 0;
        }

        int[] pool = PlayerMgr.Instance.GetUnlockedCharacterFragmentIdArray();
        if (pool == null)
        {
            return 0;
        }

        if (pool.Length == 0)
        {
            return 0;
        }

        int randomIndex = NumberUtils.GetRange(0, pool.Length - 1);
        return pool[randomIndex];
    }

    /// <summary>每日特惠只随机真实已拥有英雄，普通兵不可进入该卡。</summary>
    private int GetRandomUnlockedHeroFragmentId()
    {
        if (PlayerMgr.Instance == null)
        {
            return 0;
        }

        int[] pool = PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray();
        if (pool == null)
        {
            return 0;
        }

        if (pool.Length == 0)
        {
            return 0;
        }

        int randomIndex = NumberUtils.GetRange(0, pool.Length - 1);
        return pool[randomIndex];
    }

    /// <summary>
    /// 保存商店物品
    /// </summary>
    private void SaveShopItems()
    {
        string list = "";
        foreach (var item in this.data.shopItems.Values)
        {
            list += item.shopId.ToString() + "," + item.itemId.ToString() + "," + item.num.ToString() + "," + item.buyCount.ToString() + ";";
        }
        this.vo.ShopItemsStr = list;
    }

    /// <summary>
    /// 购买物品
    /// </summary>
    public bool BuyShopItem(int shopId)
    {
        if (!this.data.shopItems.ContainsKey(shopId))
        {
            Debug.LogWarning($"商店物品不存在: {shopId}");
            return false;
        }

        ShopItemData itemData = this.data.shopItems[shopId];
        ShopRef shopRef = itemData.shopRef;
        int trackedGoldSpend = 0;

        // 检查购买次数上限
        if (shopRef.buyLimit > 0 && itemData.buyCount >= shopRef.buyLimit)
        {
            PromptMgr.Instance.ShowRollPrompt("购买次数已达上限");
            return false;
        }

        if (itemData.itemId <= 0)
        {
            Debug.LogWarning($"[ShopMgr] BuyShopItem 商品未配置有效道具 shopId={shopId} refreshRule={shopRef.refreshRule} refreshRulePara1={shopRef.refreshRulePara1}");
            PromptMgr.Instance.ShowRollPrompt("商品配置错误");
            return false;
        }

        // 检查购买方式
        switch (shopRef.buyType)
        {
            case 0: // 免费
                // 直接购买
                break;
            case 1: // 指定货币
                int currencyId = shopRef.buyTypePara1;
                int price = shopRef.buyTypePara2 > 0 ? shopRef.buyTypePara2 : 1; // 货币数量，默认为1

                // 说明：部分“货币”属于玩家资源（金币/钻石/积分），不在Prop背包里
                if (currencyId == (int)EPlayerResourseType.Gold)
                {
                    if (PlayerMgr.Instance.vo.Money < price)
                    {
                        PromptMgr.Instance.ShowRollPrompt("金币不足");
                        return false;
                    }
                    PlayerMgr.Instance.UpdataMoney(-price);
                    trackedGoldSpend = price;
                }
                else if (currencyId == (int)EPlayerResourseType.Score)
                {
                    if (PlayerMgr.Instance.vo.Score < price)
                    {
                        PromptMgr.Instance.ShowRollPrompt("积分不足");
                        return false;
                    }
                    PlayerMgr.Instance.OnChangeScore(-price);
                    PlayerMgr.Instance.OnChangeScore();
                }
                else if (currencyId == (int)EPlayerResourseType.Dimond)
                {
                    if (PlayerMgr.Instance.vo.Diamond < price)
                    {
                        PromptMgr.Instance.ShowRollPrompt("钻石不足");
                        return false;
                    }
                    PlayerMgr.Instance.ChangeDiamond(-price);
                }
                else
                {
                    // 默认按背包道具处理
                    if (!PropMgr.Instance.HasItem(currencyId, price))
                    {
                        PromptMgr.Instance.ShowRollPrompt("货币不足");
                        return false;
                    }
                    PropMgr.Instance.OnChangeItemNum(currencyId, -price);
                }
                break;
            case 2: // 观看广告
                // 广告购买是异步流程，请使用 BuyShopItemByAd
                PromptMgr.Instance.ShowRollPrompt("请通过广告领取");
                return false;
            default:
                Debug.LogWarning($"未知的购买方式: {shopRef.buyType}");
                return false;
        }

        bool granted = this.GrantShopItem(itemData);
        if (granted && trackedGoldSpend > 0)
        {
            TencentAdsMgr.Instance.TrackShopGoldPurchase(trackedGoldSpend);
        }
        return granted;
    }

    /// <summary>
    /// 广告购买（异步）：观看广告成功后发放奖励并计入购买次数
    /// </summary>
    public void BuyShopItemByAd(int shopId, Action<bool> onComplete = null)
    {
        if (!this.data.shopItems.ContainsKey(shopId))
        {
            Debug.LogWarning($"商店物品不存在: {shopId}");
            onComplete?.Invoke(false);
            return;
        }

        ShopItemData itemData = this.data.shopItems[shopId];
        ShopRef shopRef = itemData.shopRef;

        if (shopRef.buyType != 2)
        {
            Debug.LogWarning($"BuyShopItemByAd 仅支持 buyType=2，当前: {shopRef.buyType}");
            onComplete?.Invoke(false);
            return;
        }

        if (itemData.itemId <= 0)
        {
            Debug.LogWarning($"[ShopMgr] BuyShopItemByAd 无效道具 shopId={shopId}");
            PromptMgr.Instance.ShowRollPrompt("商品配置错误");
            this.TrackDailyOwnedHeroFragmentOfferFailed(itemData, "invalid_item");
            onComplete?.Invoke(false);
            return;
        }

        if (shopRef.buyLimit > 0 && itemData.buyCount >= shopRef.buyLimit)
        {
            PromptMgr.Instance.ShowRollPrompt("购买次数已达上限");
            this.TrackDailyOwnedHeroFragmentOfferFailed(itemData, "daily_limit_reached");
            onComplete?.Invoke(false);
            return;
        }

        // 统一走 AdMgr 激励视频广告
        if (AdMgr.Instance == null)
        {
            PromptMgr.Instance.ShowRollPrompt("广告功能不可用");
            this.TrackDailyOwnedHeroFragmentOfferFailed(itemData, "ad_unavailable");
            onComplete?.Invoke(false);
            return;
        }
        bool rewardApplied = false;
        AdMgr.Instance.ShowRewardedAd(
            AdMgr.AdBizSlot.BuyItem,
            () =>
            {
                bool ok = this.GrantShopItem(itemData);
                rewardApplied = ok;
                if (!ok)
                {
                    this.TrackDailyOwnedHeroFragmentOfferFailed(itemData, "grant_failed");
                }
                onComplete?.Invoke(ok);
            },
            (error) =>
            {
                Debug.LogWarning($"[ShopMgr] 广告购买失败 shopId={shopId} err={error}");
                PromptMgr.Instance.ShowRollPrompt("广告观看失败");
                this.TrackDailyOwnedHeroFragmentOfferFailed(itemData, error);
                onComplete?.Invoke(false);
            },
            rewardWasApplied: () => rewardApplied
        );
    }

    private bool GrantShopItem(ShopItemData itemData)
    {
        if (itemData == null)
        {
            return false;
        }

        if (itemData.itemId <= 0)
        {
            Debug.LogWarning($"[ShopMgr] GrantShopItem 无效 itemId shopId={itemData.shopId}");
            if (PromptMgr.Instance != null)
            {
                PromptMgr.Instance.ShowRollPrompt("商品配置错误");
            }

            return false;
        }

        // 购买成功，添加物品
        // 若为解包类物品：记录“实际获得”用于弹窗展示
        itemData.lastGrantedItems = PropMgr.Instance.OnChangeItemNumCollectGains(itemData.itemId, itemData.num);
        if (itemData.shopId == DailyRandomOwnedHeroFragmentShopId
            && (itemData.lastGrantedItems == null || itemData.lastGrantedItems.Count == 0))
        {
            Debug.LogWarning("[ShopMgr] 每日随机已拥有英雄碎片发放失败：英雄碎片池为空");
            if (PromptMgr.Instance != null)
            {
                PromptMgr.Instance.ShowRollPrompt("暂无已拥有英雄可发放");
            }

            return false;
        }
        itemData.buyCount++;
        this.SaveShopItems();

        this.TrackDailyOwnedHeroFragmentOfferSucceeded(itemData);
        this.BuyItem?.Invoke(itemData);
        return true;
    }

    /// <summary>
    /// 获取商店物品
    /// </summary>
    public ShopItemData GetShopItem(int shopId)
    {
        if (this.data.shopItems.ContainsKey(shopId))
        {
            return this.data.shopItems[shopId];
        }
        return null;
    }

    /// <summary>
    /// 获取所有商店物品
    /// </summary>
    public Dictionary<int, ShopItemData> GetAllShopItems()
    {
        return this.data.shopItems;
    }

    #region 每日奖励功能

    /// <summary>
    /// 初始化每日奖励物品
    /// </summary>
    private void InitDailyRewardItems()
    {
        string rewardItemsStr = this.vo.DailyRewardItemsStr;
        if (rewardItemsStr == "")
        {
            // 首次初始化同时落当天日期，避免紧接着的 CheckDailyRewardRefresh 再刷一次。
            this.vo.DailyRewardDate = DateTime.Now.Date.ToString("yyyy-MM-dd");
            this.vo.DailyRewardCurrRound = 0;
            this.RefreshAllDailyRewardItems();
            return;
        }

        // 从字符串加载每日奖励物品
        string[] itemStrs = StringUtils.SpriteToString(rewardItemsStr, ';');
        int length = itemStrs.Length - 1;
        for (int i = 0; i < length; i++)
        {
            int[] values = StringUtils.SpriteToInt(itemStrs[i], ',');
            if (values.Length >= 3)
            {
                int rewardId = values[0];
                int itemId = values[1];
                int num = values[2];

                if (this.dailyRewardRefs.ContainsKey(rewardId))
                {
                    DailyRewardItemData itemData = new DailyRewardItemData();
                    itemData.rewardId = rewardId;
                    itemData.itemId = itemId;
                    itemData.num = num;
                    itemData.rewardRef = this.dailyRewardRefs[rewardId];
                    itemData.Init();

                    this.data.dailyRewardItems[rewardId] = itemData;
                }
            }
        }

        this.RepairInvalidDailyRewardItemsFromSave();
    }

    private void RepairInvalidDailyRewardItemsFromSave()
    {
        bool changed = false;
        int[] rewardIds = new int[this.data.dailyRewardItems.Count];
        this.data.dailyRewardItems.Keys.CopyTo(rewardIds, 0);
        foreach (int rewardId in rewardIds)
        {
            if (!this.data.dailyRewardItems.TryGetValue(rewardId, out DailyRewardItemData item)
                || item == null
                || item.rewardRef == null)
            {
                continue;
            }

            bool invalidRandomFragment = IsRandomCharacterFragmentRule(item.rewardRef.refreshRule)
                && (PlayerMgr.Instance == null || !PlayerMgr.Instance.IsUnlockedCharacterFragment(item.itemId));
            if (item.itemId > 0 && !invalidRandomFragment)
            {
                continue;
            }

            DailyRewardItemData regenerated = this.GenerateDailyRewardItem(item.rewardRef);
            if (regenerated != null)
            {
                this.data.dailyRewardItems[rewardId] = regenerated;
            }
            else
            {
                this.data.dailyRewardItems.Remove(rewardId);
            }
            changed = true;
        }

        if (changed)
        {
            this.SaveDailyRewardItems();
        }
    }

    /// <summary>
    /// 检查每日奖励刷新
    /// </summary>
    private void CheckDailyRewardRefresh()
    {
        string lastRewardDate = this.vo.DailyRewardDate;
        DateTime today = DateTime.Now.Date;
        ShopDailyRefreshDecision decision = ResolveDailyRefreshDecision(lastRewardDate, today);
        if (decision == ShopDailyRefreshDecision.Initialize)
        {
            // 首次，设置当前日期
            this.vo.DailyRewardDate = today.ToString("yyyy-MM-dd");
            this.vo.DailyRewardCurrRound = 0;
            this.RefreshAllDailyRewardItems();
            return;
        }

        if (decision == ShopDailyRefreshDecision.Refresh)
        {
            if (DateTime.TryParse(lastRewardDate, out DateTime lastDate))
                Debug.Log($"检测到每日奖励跨天刷新：{lastDate.Date} -> {today}");
            else
                Debug.LogWarning($"[ShopMgr] 每日奖励刷新日期无效，已重置: '{lastRewardDate}'");

            this.vo.DailyRewardDate = today.ToString("yyyy-MM-dd");
            this.vo.DailyRewardCurrRound = 0;
            this.RefreshAllDailyRewardItems();
        }
    }

    /// <summary>
    /// 刷新所有每日奖励物品
    /// </summary>
    public void RefreshAllDailyRewardItems()
    {
        Debug.Log("每日奖励刷新开始");
        this.data.dailyRewardItems.Clear();

        // 刷新所有轮次的奖励
        foreach (var roundRewards in this.dailyRewardRefsByRound.Values)
        {
            foreach (var rewardRef in roundRewards)
            {
                DailyRewardItemData itemData = this.GenerateDailyRewardItem(rewardRef);
                if (itemData != null)
                {
                    this.data.dailyRewardItems[rewardRef.id] = itemData;
                }
                else
                {
                    this.WarnUnexpectedUnavailableDailyRewardItem(rewardRef, "每日奖励全量刷新");
                }
            }
        }

        this.SaveDailyRewardItems();
        
        // 派发刷新事件，通知UI更新
        Debug.Log($"每日奖励刷新完成，共{this.data.dailyRewardItems.Count}个奖励");
        this.RefreshDailyReward?.Invoke();
    }

    /// <summary>
    /// 生成每日奖励物品
    /// </summary>
    private DailyRewardItemData GenerateDailyRewardItem(DailyRewardRef rewardRef)
    {
        DailyRewardItemData itemData = new DailyRewardItemData();
        itemData.rewardId = rewardRef.id;
        itemData.rewardRef = rewardRef;
        itemData.Init();

        // 根据刷新规则生成物品
        switch (rewardRef.refreshRule)
        {
            case 0: // 指定ID物品
                itemData.itemId = rewardRef.refreshRulePara1;
                break;
            case 1: // 随机角色碎片（仅已解锁角色）
                itemData.itemId = this.GetRandomUnlockedCharacterFragmentId();
                if (itemData.itemId <= 0) return null;
                break;
            case 2: // 随机已解锁角色碎片
                itemData.itemId = this.GetRandomUnlockedCharacterFragmentId();
                if (itemData.itemId <= 0) return null;
                break;
            case 3: // 随机宝石（与商店规则3 相同语义）
            {
                ResolveRule3GemLevelRange(rewardRef.refreshRulePara1, rewardRef.refreshRulePara2, rewardRef.refreshRulePara3, out int gLo, out int gHi);
                itemData.itemId = this.GetRandomGemItemId(gLo, gHi);
                if (itemData.itemId <= 0)
                {
                    return null;
                }

                break;
            }
            default:
                Debug.LogWarning($"未知的刷新规则: {rewardRef.refreshRule}");
                return null;
        }

        // 生成数量
        itemData.num = NumberUtils.GetRange(rewardRef.minNum, rewardRef.maxNum);

        return itemData;
    }

    /// <summary>
    /// 保存每日奖励物品
    /// </summary>
    private void SaveDailyRewardItems()
    {
        string list = "";
        foreach (var item in this.data.dailyRewardItems.Values)
        {
            list += item.rewardId.ToString() + "," + item.itemId.ToString() + "," + item.num.ToString() + ";";
        }
        this.vo.DailyRewardItemsStr = list;
    }

    /// <summary>
    /// 领取每日奖励（当前轮次）
    /// </summary>
    public bool ClaimCurrentRoundReward()
    {
        this.NormalizeDailyRewardCurrRound();
        int currRound = this.vo.DailyRewardCurrRound;
        
        // 检查是否有当前轮次的奖励
        if (!this.dailyRewardRefsByRound.ContainsKey(currRound))
        {
            PromptMgr.Instance.ShowRollPrompt("没有可领取的奖励");
            return false;
        }

        List<DailyRewardRef> roundRewards = this.dailyRewardRefsByRound[currRound];
        
        // 首次奖励免费，后续需要看广告
        if (currRound == 0)
        {
            // 第一轮免费领取
            return this.ClaimRoundRewards(currRound, roundRewards);
        }
        else
        {
            // 后续轮次需要看广告（统一走 AdMgr 激励视频广告）
            if (AdMgr.Instance == null)
            {
                PromptMgr.Instance.ShowRollPrompt("广告功能不可用");
                return false;
            }
            bool rewardApplied = false;
            AdMgr.Instance.ShowRewardedAd(
                AdMgr.AdBizSlot.DailyReward,
                () => { rewardApplied = this.ClaimRoundRewards(currRound, roundRewards); },
                (error) =>
                {
                    Debug.LogWarning($"[ShopMgr] 每日奖励广告失败 round={currRound} err={error}");
                    PromptMgr.Instance.ShowRollPrompt("广告观看失败");
                },
                rewardWasApplied: () => rewardApplied
            );
            return true; // 已触发广告，等待回调
        }
    }

    /// <summary>
    /// 领取指定轮次的奖励
    /// </summary>
    private bool ClaimRoundRewards(int round, List<DailyRewardRef> roundRewards)
    {
        bool hasReward = false;
        // 聚合“实际获得”（包含解包结果）
        Dictionary<int, int> acc = new Dictionary<int, int>();
        
        foreach (var rewardRef in roundRewards)
        {
            if (this.data.dailyRewardItems.ContainsKey(rewardRef.id))
            {
                DailyRewardItemData itemData = this.data.dailyRewardItems[rewardRef.id];
                // 添加物品到背包
                List<PopupData.ItemStack> gains = PropMgr.Instance.OnChangeItemNumCollectGains(itemData.itemId, itemData.num);
                if (gains != null)
                {
                    for (int i = 0; i < gains.Count; i++)
                    {
                        PopupData.ItemStack g = gains[i];
                        if (g.num == 0) continue;
                        if (acc.ContainsKey(g.itemId)) acc[g.itemId] += g.num;
                        else acc[g.itemId] = g.num;
                    }
                }
                hasReward = true;
            }
        }

        if (hasReward)
        {
            // 缓存用于UI展示（包含解包结果）
            this.LastDailyRewardGrantedItems = new List<PopupData.ItemStack>();
            foreach (var kv in acc)
            {
                if (kv.Value != 0) this.LastDailyRewardGrantedItems.Add(new PopupData.ItemStack(kv.Key, kv.Value));
            }

            // 进入下一轮
            this.vo.DailyRewardCurrRound = round + 1;
            this.ClaimDailyReward?.Invoke(round);
            Debug.Log($"领取第{round}轮奖励成功，进入第{this.vo.DailyRewardCurrRound}轮");
        }

        return hasReward;
    }

    /// <summary>
    /// 获取当前奖励轮次
    /// </summary>
    public int GetCurrentRound()
    {
        this.NormalizeDailyRewardCurrRound();
        return this.vo.DailyRewardCurrRound;
    }

    /// <summary>
    /// 检查是否有可领取的奖励
    /// </summary>
    public bool HasAvailableReward()
    {
        this.NormalizeDailyRewardCurrRound();
        int currRound = this.vo.DailyRewardCurrRound;
        return this.dailyRewardRefsByRound.ContainsKey(currRound);
    }

    /// <summary>
    /// 是否有“免费可领取”的每日奖励（主界面商店红点用）
    /// </summary>
    public bool HasFreeDailyReward()
    {
        this.NormalizeDailyRewardCurrRound();
        return this.HasAvailableReward() && this.vo.DailyRewardCurrRound == 0;
    }

    /// <summary>
    /// 是否有“免费可购买/可领取”的商店物品（主界面商店红点用）
    /// </summary>
    public bool HasFreeShopItem()
    {
        if (this.data == null || this.data.shopItems == null || this.data.shopItems.Count == 0)
        {
            return false;
        }
        foreach (var kv in this.data.shopItems)
        {
            ShopItemData itemData = kv.Value;
            if (itemData == null || itemData.shopRef == null) continue;
            if (itemData.shopRef.buyType != 0) continue; // 0=免费

            bool soldOut = itemData.shopRef.buyLimit > 0 && itemData.buyCount >= itemData.shopRef.buyLimit;
            if (!soldOut)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// 获取最大配置轮次（用于“领完后展示最后一天”）
    /// </summary>
    public int GetMaxDailyRewardRound()
    {
        if (this.dailyRewardRefsByRound == null || this.dailyRewardRefsByRound.Count == 0)
        {
            return 0;
        }
        int max = int.MinValue;
        foreach (var k in this.dailyRewardRefsByRound.Keys)
        {
            if (k > max) max = k;
        }
        return max == int.MinValue ? 0 : max;
    }

    /// <summary>
    /// 修正当前轮次：
    /// - 若当前轮次没有配置，但后面还有配置轮次，则自动跳到下一个有配置的轮次（避免“永远明天再来”）
    /// - 若后面也没有配置，则认为当天已领完
    /// </summary>
    private void NormalizeDailyRewardCurrRound()
    {
        if (this.dailyRewardRefsByRound == null || this.dailyRewardRefsByRound.Count == 0)
        {
            return;
        }

        int curr = this.vo.DailyRewardCurrRound;
        if (this.dailyRewardRefsByRound.ContainsKey(curr))
        {
            return;
        }

        // 找到 >= curr 的下一个存在轮次
        int next = int.MaxValue;
        foreach (var k in this.dailyRewardRefsByRound.Keys)
        {
            if (k >= curr && k < next)
            {
                next = k;
            }
        }
        if (next != int.MaxValue)
        {
            this.vo.DailyRewardCurrRound = next;
        }
    }

    /// <summary>
    /// 获取指定轮次的所有奖励
    /// </summary>
    public List<DailyRewardItemData> GetRoundRewards(int round)
    {
        List<DailyRewardItemData> rewards = new List<DailyRewardItemData>();
        
        if (this.dailyRewardRefsByRound.ContainsKey(round))
        {
            foreach (var rewardRef in this.dailyRewardRefsByRound[round])
            {
                if (this.data.dailyRewardItems.ContainsKey(rewardRef.id))
                {
                    rewards.Add(this.data.dailyRewardItems[rewardRef.id]);
                }
            }
        }
        
        return rewards;
    }

    /// <summary>
    /// 获取所有每日奖励物品
    /// </summary>
    public Dictionary<int, DailyRewardItemData> GetAllDailyRewardItems()
    {
        return this.data.dailyRewardItems;
    }

    #endregion
}
