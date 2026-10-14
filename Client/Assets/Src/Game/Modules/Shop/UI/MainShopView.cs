using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主商城界面（Store页签 / Button_01切换进入）
/// - Top栏：金币、免广告券（与主界面一致）
/// - 每日奖励：3个固定展示位 + 领取按钮（免费/广告）
/// - 每日商城：ScrollView动态列表
/// </summary>
public class MainShopView : MonoBehaviour
{
    private const int GLOBAL_SHOP_CONFIRM_SWITCH = 1000025; // 0=不弹二次确认
    [Header("Top")]
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text ticketText;
    [SerializeField] private Button goldAddButton; // 金币栏加号：观看广告得金币（可不配，自动尝试查找 Top/MoneyBox/Gold/add）

    [Header("Daily Reward (固定3个ItemNode位)")]
    [SerializeField] private ItemNodeView[] dailyRewardSlots = new ItemNodeView[3];
    [SerializeField] private Button dailyClaimButton;
    [SerializeField] private TMP_Text dailyClaimButtonText;
    [SerializeField] private GameObject dailyClaimAdIcon;

    [Header("Daily Shop (ScrollView)")]
    [SerializeField] private Transform shopContent;
    [SerializeField] private ShopItemNodeView shopItemPrefab;

    private readonly List<ShopItemNodeView> spawnedShopItems = new List<ShopItemNodeView>();

    public void InitView()
    {
        if (this.dailyClaimButton != null)
        {
            this.dailyClaimButton.onClick.AddListener(this.OnClickClaimDailyReward);
            TencentAdPlacementVisibility.Bind(this.dailyClaimButton, AdMgr.AdBizSlot.DailyReward,
                () => ShopMgr.Instance.vo.DailyRewardCurrRound > 0);
        }

        this.TryBindGoldAdButton();
    }

    public void ShowView()
    {
        this.gameObject.SetActive(true);

        PlayerMgr.Instance.ChangeMoney += this.RefreshTop;
        PropMgr.Instance.ChangePropRed += this.RefreshTop;

        ShopMgr.Instance.RefreshShop += this.RefreshShop;
        ShopMgr.Instance.BuyItem += this.OnBuyShopItem;
        ShopMgr.Instance.RefreshDailyReward += this.RefreshDailyReward;
        ShopMgr.Instance.ClaimDailyReward += this.OnClaimDailyReward;

        this.RefreshAll();
    }

    public void HideView()
    {
        PlayerMgr.Instance.ChangeMoney -= this.RefreshTop;
        PropMgr.Instance.ChangePropRed -= this.RefreshTop;

        ShopMgr.Instance.RefreshShop -= this.RefreshShop;
        ShopMgr.Instance.BuyItem -= this.OnBuyShopItem;
        ShopMgr.Instance.RefreshDailyReward -= this.RefreshDailyReward;
        ShopMgr.Instance.ClaimDailyReward -= this.OnClaimDailyReward;

        this.gameObject.SetActive(false);
    }

    private void RefreshAll()
    {
        this.RefreshTop();
        this.RefreshDailyReward();
        this.RefreshShop();
    }

    private void RefreshTop()
    {
        if (this.goldText != null)
        {
            this.goldText.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Money);
        }
        if (this.ticketText != null)
        {
            this.ticketText.text = FightAdHelper.GetAdFreeTicketCount().ToString();
        }
    }

    private void TryBindGoldAdButton()
    {
        if (this.goldAddButton == null)
        {
            Transform t = this.transform.Find("Top/MoneyBox/Gold/add");
            if (t != null)
            {
                this.goldAddButton = t.GetComponent<Button>();
            }
        }

        if (this.goldAddButton != null)
        {
            this.goldAddButton.onClick.RemoveListener(this.OnClickGoldAdd);
            this.goldAddButton.onClick.AddListener(this.OnClickGoldAdd);
        }
    }

    private void OnClickGoldAdd()
    {
        this.ShowGoldAdPopup();
    }

    private void ShowGoldAdPopup()
    {
        int goldAmount = this.CalculateGoldReward();

        PopupData data = new PopupData();
        data.tlile = "提示";
        data.doc = $"观看广告可以获得 <sprite name=\"GUI/Icon/Com/Gold\"><color=#8FE46B>x{NumberUtils.FormatNumber(goldAmount)}</color>金币";
        data.rewardedSlot = AdMgr.AdBizSlot.MainGetGold;
        data.okStr = "<sprite name=\"GUI/Icon/Com/img_icon_ad\">观看广告";
        data.cancelStr = "我再想想"; // 通过 closeBtn 显示
        data.allHandler = null; // 不显示 allBtn
        data.allStr = "";
        data.okHandler = () =>
        {
            this.WatchGoldAd(goldAmount);
        };
        PopupView.ShowView(data);
    }

    /// <summary>
    /// 计算金币广告奖励数量（与主界面一致）
    /// 公式：总金币数量 = 参数1 × (1 + 参数2 / 10000 × 卡牌等级总和)
    /// </summary>
    private int CalculateGoldReward()
    {
        int param1 = PlayerMgr.Instance.GetGlobalVal(1000021);
        int param2 = PlayerMgr.Instance.GetGlobalVal(1000022);

        int totalCardLevel = this.GetTotalCardLevel();
        float multiplier = 1f + (param2 / 10000f) * totalCardLevel;
        int goldAmount = (int)(param1 * multiplier);
        return goldAmount;
    }

    private int GetTotalCardLevel()
    {
        int totalLevel = 0;
        if (SoliderMgr.Instance != null && SoliderMgr.Instance.data != null && SoliderMgr.Instance.data.itemDatas != null)
        {
            foreach (var itemData in SoliderMgr.Instance.data.itemDatas.Values)
            {
                if (itemData != null && itemData.currRef != null)
                {
                    totalLevel += itemData.currRef.level;
                }
            }
        }
        return totalLevel;
    }

    private void WatchGoldAd(int goldAmount)
    {
        AdMgr.Instance.ShowRewardedAd(
            AdMgr.AdBizSlot.MainGetGold,
            () =>
            {
                PlayerMgr.Instance.UpdataMoney(goldAmount);

                PopupData successData = new PopupData();
                successData.okStr = "确定";
                successData.gainItems = new List<PopupData.ItemStack>()
                {
                    new PopupData.ItemStack((int)EPlayerResourseType.Gold, goldAmount)
                };
                PopupRewardView.ShowView(successData);
            },
            (error) =>
            {
                PopupData failData = new PopupData();
                failData.doc = "广告观看失败，请稍后重试";
                failData.okStr = "确定";
                PopupView.ShowView(failData);
            }
        );
    }

    private void RefreshDailyReward()
    {
        int currRound = ShopMgr.Instance.GetCurrentRound();
        bool hasReward = ShopMgr.Instance.HasAvailableReward();

        // 已领完最后一轮时：不要隐藏最后一天奖励，展示上一轮内容并置为不可用
        int displayRound = currRound;
        if (!hasReward)
        {
            displayRound = ShopMgr.Instance.GetMaxDailyRewardRound();
        }
        List<DailyRewardItemData> rewards = ShopMgr.Instance.GetRoundRewards(displayRound);

        for (int i = 0; i < this.dailyRewardSlots.Length; i++)
        {
            ItemNodeView slot = this.dailyRewardSlots[i];
            if (slot == null)
            {
                continue;
            }

            if (rewards != null && i < rewards.Count)
            {
                DailyRewardItemData item = rewards[i];
                slot.gameObject.SetActive(true);
                // 稀有度默认从 ItemRef.rarity 读取
                slot.SetItem(item.itemId, item.num);
                slot.OpenItemInfoOnClick = true;
                slot.SetLocked(!hasReward);
            }
            else
            {
                // 没有该位置奖励时仍隐藏（只有“已领完最后一轮”才保留有内容的那些槽位）
                slot.gameObject.SetActive(false);
            }
        }

        if (this.dailyClaimButton != null)
        {
            this.dailyClaimButton.interactable = hasReward;
        }

        if (this.dailyClaimButtonText != null)
        {
            if (!hasReward)
            {
                // 当天已领完（或没有可领取轮次） -> 置灰，提示明天再来
                this.dailyClaimButtonText.text = "明天再来";
            }
            else
            {
                this.dailyClaimButtonText.text = currRound == 0 ? "免费领取" : "广告领取";
            }
        }

        if (this.dailyClaimAdIcon != null)
        {
            this.dailyClaimAdIcon.SetActive(hasReward && currRound != 0);
        }
    }

    private void OnClickClaimDailyReward()
    {
        int currRound = ShopMgr.Instance.GetCurrentRound();
        bool hasReward = ShopMgr.Instance.HasAvailableReward();
        if (!hasReward)
        {
            return;
        }

        // 首轮免费直接领取；后续轮次（广告）需要二次确认
        if (currRound == 0)
        {
            // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.ClaimDailyReward 事件统一处理
            ShopMgr.Instance.ClaimCurrentRoundReward();
            return;
        }

        // Global开关：0则不弹确认，直接看广告领取
        if (!this.NeedConfirm())
        {
            ShopMgr.Instance.ClaimCurrentRoundReward();
            return;
        }

        List<DailyRewardItemData> rewards = ShopMgr.Instance.GetRoundRewards(currRound);
        PopupData popup = new PopupData();
        popup.tlile = "观看广告";
        popup.doc = "观看广告可获得";
        popup.okStr = "观看广告";
        popup.cancelStr = "取消";
        popup.okHandler = () => { ShopMgr.Instance.ClaimCurrentRoundReward(); };
        popup.rewardedSlot = AdMgr.AdBizSlot.DailyReward;
        popup.gainItems = new List<PopupData.ItemStack>();
        if (rewards != null)
        {
            for (int i = 0; i < rewards.Count; i++)
            {
                popup.gainItems.Add(new PopupData.ItemStack(rewards[i].itemId, rewards[i].num));
            }
        }
        PopupView.ShowView(popup);
    }

    private void RefreshShop()
    {
        if (this.shopContent == null || this.shopItemPrefab == null)
        {
            return;
        }

        // 清空旧节点
        for (int i = 0; i < this.spawnedShopItems.Count; i++)
        {
            if (this.spawnedShopItems[i] != null)
            {
                Destroy(this.spawnedShopItems[i].gameObject);
            }
        }
        this.spawnedShopItems.Clear();

        Dictionary<int, ShopItemData> items = ShopMgr.Instance.GetAllShopItems();
        if (items == null || items.Count == 0)
        {
            return;
        }

        foreach (var kv in items.OrderBy(k => k.Key))
        {
            ShopItemData itemData = kv.Value;
            ShopItemNodeView node = Instantiate(this.shopItemPrefab, this.shopContent);
            node.Bind(itemData, this.TryBuyShopItem);
            this.spawnedShopItems.Add(node);

            // 仅在卡面已创建并会显示时记录该商业入口曝光；刷新后每次真实重现均可形成一次曝光。
            if (ShopMgr.Instance.IsDailyHeroFragmentAdOffer(itemData))
            {
                ShopMgr.Instance.TrackDailyOwnedHeroFragmentOfferShown(itemData);
            }
        }
    }

    private void TryBuyShopItem(ShopItemData itemData)
    {
        if (itemData == null || itemData.shopRef == null)
        {
            return;
        }

        if (ShopMgr.Instance.IsDailyHeroFragmentAdOffer(itemData))
        {
            ShopMgr.Instance.TrackDailyOwnedHeroFragmentOfferTriggered(itemData);
        }

        if (itemData.shopRef.buyType == 2)
        {
            // Global开关：0则不弹确认，直接看广告购买
            if (!this.NeedConfirm())
            {
                ShopMgr.Instance.BuyShopItemByAd(itemData.shopId, (ok) =>
                {
                    // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.BuyItem 事件统一处理
                });
                return;
            }

            // 广告购买二次确认
            PopupData popup = new PopupData();
            popup.rewardedSlot = AdMgr.AdBizSlot.BuyItem;
            popup.tlile = "观看广告";
            popup.doc = "观看广告可获得";
            popup.okStr = "观看广告";
            popup.cancelStr = "取消";
            // 解包类物品：确认弹窗无法提前知道具体开出哪些碎片，避免误导展示“包本体”
            // 这里改为纯文案提示数量（实际结果在购买成功后的奖励弹窗展示）
            ItemRef previewRef = PropMgr.Instance.GetItemRef(itemData.itemId);
            if (previewRef != null && previewRef.unpackType > 0)
            {
                popup.doc = $"观看广告可获得{GetUnpackShopConfirmSummary(previewRef, itemData.num)}";
                popup.gainItems = null;
            }
            else
            {
                popup.gainItems = new List<PopupData.ItemStack>() { new PopupData.ItemStack(itemData.itemId, itemData.num) };
            }
            popup.okHandler = () =>
            {
                ShopMgr.Instance.BuyShopItemByAd(itemData.shopId, (ok) =>
                {
                    // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.BuyItem 事件统一处理
                });
            };
            PopupView.ShowView(popup);
            return;
        }

        if (itemData.shopRef.buyType == 1)
        {
            // Global开关：0则不弹确认，直接扣货币购买
            if (!this.NeedConfirm())
            {
                // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.BuyItem 事件统一处理
                ShopMgr.Instance.BuyShopItem(itemData.shopId);
                return;
            }

            // 货币购买二次确认：是否花费[货币]获得[奖励]
            int currencyId = itemData.shopRef.buyTypePara1;
            int price = itemData.shopRef.buyTypePara2 > 0 ? itemData.shopRef.buyTypePara2 : 1;

            PopupData popup = new PopupData();
            popup.tlile = "确认购买";
            popup.doc = "是否花费";
            popup.doc2 = "获得";
            popup.okStr = "确定";
            popup.cancelStr = "取消";
            popup.costItems = new List<PopupData.ItemStack>() { new PopupData.ItemStack(currencyId, price) };
            // 解包类物品：确认弹窗用文案提示，避免展示“包本体”造成误解
            ItemRef previewRef2 = PropMgr.Instance.GetItemRef(itemData.itemId);
            if (previewRef2 != null && previewRef2.unpackType > 0)
            {
                popup.doc2 = $"获得{GetUnpackShopConfirmSummary(previewRef2, itemData.num)}";
                popup.gainItems = null;
            }
            else
            {
                popup.gainItems = new List<PopupData.ItemStack>() { new PopupData.ItemStack(itemData.itemId, itemData.num) };
            }
            popup.okHandler = () =>
            {
                // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.BuyItem 事件统一处理
                ShopMgr.Instance.BuyShopItem(itemData.shopId);
            };
            PopupView.ShowView(popup);
            return;
        }

        // 免费直接购买
        // 成功回调（弹奖励/刷新）由 ShopMgr.Instance.BuyItem 事件统一处理
        ShopMgr.Instance.BuyShopItem(itemData.shopId);
    }

    /// <summary>商城二次确认：解包类物品摘要（与 PropMgr 解包规则一致）。</summary>
    private static string GetUnpackShopConfirmSummary(ItemRef r, int shopItemNum)
    {
        if (r == null)
        {
            return string.Empty;
        }

        int n = Mathf.Max(0, shopItemNum);
        switch (r.unpackType)
        {
            case 1:
            case 2:
            {
                int perPack = r.unpackPara1 > 0 ? r.unpackPara1 : 1;
                return $"随机碎片 x{n * perPack}";
            }
            case 4:
            {
                int perPack = r.unpackPara1 > 0 ? r.unpackPara1 : 1;
                return $"随机已拥有英雄碎片 x{n * perPack}";
            }
            case 3:
            {
                int perPack = r.unpackPara1 > 0 ? r.unpackPara1 : 1;
                GemMgr.NormalizeGemUnpackLevelRange(r.unpackPara2, r.unpackPara3, out int lo, out int hi);
                return $"随机宝石（Lv{lo}-{hi}）x{n * perPack}";
            }
            default:
            {
                int perPack = r.unpackPara1 > 0 ? r.unpackPara1 : 1;
                return $"随机碎片 x{n * perPack}";
            }
        }
    }

    private bool NeedConfirm()
    {
        // Global表配置：1000025==0 时不需要二次确认
        // 默认返回true（保持安全：不误删确认）
        try
        {
            int val = PlayerMgr.Instance.GetGlobalVal(GLOBAL_SHOP_CONFIRM_SWITCH);
            return val != 0;
        }
        catch
        {
            return true;
        }
    }

    private void OnBuyShopItem(ShopItemData itemData)
    {
        // 购买成功：弹出奖励 + 刷新
        if (itemData != null)
        {
            PopupData popup = new PopupData();
            popup.okStr = "确定";
            // 解包类物品：优先展示“实际获得”
            if (itemData.lastGrantedItems != null && itemData.lastGrantedItems.Count > 0)
            {
                popup.gainItems = itemData.lastGrantedItems;
            }
            else if (PropMgr.Instance.LastCollectedGains != null && PropMgr.Instance.LastCollectedGains.Count > 0)
            {
                // 兜底：若数据未透传到 ShopItemData，则用 PropMgr 最近一次实际获得列表
                popup.gainItems = PropMgr.Instance.LastCollectedGains;
            }
            else
            {
                popup.gainItems = new List<PopupData.ItemStack>() { new PopupData.ItemStack(itemData.itemId, itemData.num) };
            }
            PopupRewardView.ShowView(popup);
        }
        this.RefreshShop();
    }

    private void OnClaimDailyReward(int round)
    {
        // 领取成功：弹出奖励 + 刷新
        // 优先展示“实际获得”（包含解包结果）
        List<PopupData.ItemStack> granted = ShopMgr.Instance.LastDailyRewardGrantedItems;
        if (granted != null && granted.Count > 0)
        {
            PopupData popup = new PopupData();
            popup.okStr = "确定";
            popup.gainItems = granted;
            PopupRewardView.ShowView(popup);
        }
        else
        {
            // 兜底：展示配置列表
            List<DailyRewardItemData> rewards = ShopMgr.Instance.GetRoundRewards(round);
            if (rewards != null && rewards.Count > 0)
            {
                PopupData popup = new PopupData();
                popup.okStr = "确定";
                popup.gainItems = new List<PopupData.ItemStack>();
                for (int i = 0; i < rewards.Count; i++)
                {
                    DailyRewardItemData r = rewards[i];
                    popup.gainItems.Add(new PopupData.ItemStack(r.itemId, r.num));
                }
                PopupRewardView.ShowView(popup);
            }
        }
        this.RefreshDailyReward();
    }
}
