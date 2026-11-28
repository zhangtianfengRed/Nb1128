using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 每日商城条目节点（prefab）：包含一个 ItemNodeView + 名称 + 限购进度 + 价格展示
/// </summary>
public class ShopItemNodeView : MonoBehaviour
{
    [Header("Item")]
    [SerializeField] private ItemNodeView itemNode;

    [Header("Texts")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text progressText;

    [Header("Buy")]
    [SerializeField] private Button buyButton;
    [SerializeField] private GameObject buyAdIcon;
    [SerializeField] private Image buyCurrencyIcon;
    [SerializeField] private TMP_Text buyButtonText;
    [SerializeField] private TMP_Text buyCurrencyPriceText;

    [Header("Progress Colors (RichText)")]
    [SerializeField] private Color progressOkColor = new Color(0.2f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color progressFullColor = new Color(0.9f, 0.2f, 0.2f, 1f);

    private ShopItemData data;
    private Action<ShopItemData> onBuy;

    public void Bind(ShopItemData data, Action<ShopItemData> onBuy)
    {
        this.Bind(data, onBuy, null);
    }

    public void Bind(ShopItemData data, Action<ShopItemData> onBuy, Func<int, int> getItemQuality)
    {
        this.data = data;
        this.onBuy = onBuy;
        this.Refresh();

        if (this.buyButton != null)
        {
            this.buyButton.onClick.RemoveListener(this.OnClickBuy);
            this.buyButton.onClick.AddListener(this.OnClickBuy);
            TencentAdPlacementVisibility.Bind(this.buyButton, AdMgr.AdBizSlot.BuyItem,
                () => this.data != null && this.data.shopRef != null && this.data.shopRef.buyType == 2);
        }
    }

    public void Refresh()
    {
        if (this.data == null || this.data.shopRef == null)
        {
            return;
        }

        if (this.itemNode != null)
        {
            // 稀有度默认从 ItemRef.rarity 读取
            this.itemNode.SetItem(this.data.itemId, this.data.num);
            this.itemNode.OpenItemInfoOnClick = true;
        }

        if (this.nameText != null)
        {
            // 需求：ItemName 显示 Item 表名字（ItemRef.name），而不是 Shop 配置名
            ItemRef itemRef = null;
            if (this.data.itemId > 0)
            {
                itemRef = PropMgr.Instance.GetItemRef(this.data.itemId);
            }
            this.nameText.text = itemRef != null ? (itemRef.name ?? "") : "";
        }

        if (this.progressText != null)
        {
            int limit = this.data.shopRef.buyLimit;
            if (limit > 0)
            {
                int curr = this.data.buyCount;
                bool isFull = curr >= limit;
                Color color = isFull ? this.progressFullColor : this.progressOkColor;
                string hex = ColorUtility.ToHtmlStringRGBA(color);
                int showCurr = Mathf.Clamp(curr, 0, limit);
                this.progressText.text = $"<color=#{hex}>{showCurr}</color>/{limit}";
            }
            else
            {
                this.progressText.text = $"{this.data.buyCount}/∞";
            }
        }

        bool soldOut = this.data.shopRef.buyLimit > 0 && this.data.buyCount >= this.data.shopRef.buyLimit;
        if (this.buyButton != null)
        {
            this.buyButton.interactable = !soldOut;
        }

        this.RefreshPriceView();
    }

    private void RefreshPriceView()
    {
        if (this.data == null || this.data.shopRef == null)
        {
            return;
        }

        bool soldOut = this.data.shopRef.buyLimit > 0 && this.data.buyCount >= this.data.shopRef.buyLimit;

        // 组装按钮：默认都隐藏（用 SetActive 避免 Layout 占位）
        if (this.buyAdIcon != null) this.buyAdIcon.SetActive(false);
        if (this.buyCurrencyIcon != null) this.buyCurrencyIcon.gameObject.SetActive(false);
        if (this.buyCurrencyPriceText != null) this.buyCurrencyPriceText.gameObject.SetActive(false);
        if (this.buyButtonText != null) this.buyButtonText.gameObject.SetActive(false);

        if (this.buyCurrencyPriceText != null) this.buyCurrencyPriceText.text = "";
        if (this.buyButtonText != null) this.buyButtonText.text = "";

        switch (this.data.shopRef.buyType)
        {
            case 0: // 免费
                if (soldOut)
                {
                    // 免费领取次数用尽：置灰由buyButton.interactable控制，这里只改文案
                    if (this.buyButtonText != null)
                    {
                        this.buyButtonText.gameObject.SetActive(true);
                        this.buyButtonText.text = "明天再来";
                    }
                    break;
                }
                if (this.buyButtonText != null)
                {
                    this.buyButtonText.gameObject.SetActive(true);
                    this.buyButtonText.text = "免费领取";
                }
                break;
            case 2: // 广告
                if (this.buyAdIcon != null) this.buyAdIcon.SetActive(true);
                if (this.buyButtonText != null)
                {
                    this.buyButtonText.gameObject.SetActive(true);
                    this.buyButtonText.text = "广告领取";
                }
                break;
            case 1: // 货币
                int currencyId = this.data.shopRef.buyTypePara1;
                int price = this.data.shopRef.buyTypePara2 > 0 ? this.data.shopRef.buyTypePara2 : 1;

                ItemRef itemRef = PropMgr.Instance.GetItemRef(currencyId);
                string currencyIconKey = itemRef != null && !string.IsNullOrEmpty(itemRef.icon) ? itemRef.icon : string.Empty;
                if (this.buyCurrencyIcon != null)
                {
                    SpriteLoader.SetSpriteAsync(this.buyCurrencyIcon, currencyIconKey, toggleActive: true);
                }
                if (this.buyCurrencyPriceText != null)
                {
                    this.buyCurrencyPriceText.gameObject.SetActive(true);
                    this.buyCurrencyPriceText.text = price.ToString();
                }
                // 货币购买：隐藏按钮文字，只展示价格文本（按需求）
                break;
        }
    }

    private void OnClickBuy()
    {
        if (this.data == null)
        {
            return;
        }
        this.onBuy?.Invoke(this.data);
    }
}
