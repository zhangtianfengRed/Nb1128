using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 通用奖励弹窗UI（核心：通过 ItemNodeView 展示一组物品）
/// - 完全走 Inspector 拖引用配置，不依赖 transform.Find
/// - 支持：
///   1) 仅展示一组奖励（gain）
///   2) 同时展示 cost + gain（例如“花费X获得Y”）
/// </summary>
public class PopupRewardUI : BaseView
{
    [Serializable]
    public struct RewardItem
    {
        public int itemId;
        public int num;
        [Tooltip("传 -1 表示使用 ItemRef.rarity")]
        public int rarityOverride;

        public RewardItem(int itemId, int num, int rarityOverride = -1)
        {
            this.itemId = itemId;
            this.num = num;
            this.rarityOverride = rarityOverride;
        }
    }

    [Header("Texts (optional)")]
    [SerializeField] private TMP_Text titleTmp;
    [SerializeField] private TMP_Text descTmp;
    [SerializeField] private TMP_Text descMiddleTmp; // 购买场景的“获得”等中间文本
    [SerializeField] private Text titleText;
    [SerializeField] private Text descText;

    [Header("Buttons (optional)")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button okButton;
    [SerializeField] private Button allButton;
    [SerializeField] private TMP_Text okButtonTmpText;
    [SerializeField] private TMP_Text allButtonTmpText;
    [SerializeField] private Text okButtonText;
    [SerializeField] private Text allButtonText;

    [Header("Cost List (optional)")]
    [SerializeField] private GameObject costRoot;
    [SerializeField] private Transform costContent;
    [SerializeField] private ItemNodeView costItemTemplate;

    [Header("Gain List (optional)")]
    [SerializeField] private GameObject gainRoot;
    [SerializeField] private Transform gainContent;
    [SerializeField] private ItemNodeView gainItemTemplate;

    [Header("Single List (optional, if you don't want cost/gain split)")]
    [SerializeField] private GameObject itemsRoot;
    [SerializeField] private Transform itemsContent;
    [SerializeField] private ItemNodeView itemTemplate;

    private readonly List<ItemNodeView> spawnedCost = new List<ItemNodeView>();
    private readonly List<ItemNodeView> spawnedGain = new List<ItemNodeView>();
    private readonly List<ItemNodeView> spawnedSingle = new List<ItemNodeView>();

    private Action onClose;
    private Action onOk;
    private Action onAll;

    private bool listenersBound;

    private void Awake()
    {
        // 注意：UIMgr 只会对根组件调用 Init()，子组件不会自动 Init。
        // 所以这里用 Awake/OnEnable 做一次兜底绑定，确保按钮可点击。
        this.BindListenersOnce();
    }

    private void OnEnable()
    {
        this.BindListenersOnce();
    }

    private void BindListenersOnce()
    {
        if (this.listenersBound)
        {
            return;
        }
        this.listenersBound = true;

        if (this.closeButton != null)
        {
            this.closeButton.onClick.RemoveListener(this.OnClickClose);
            this.closeButton.onClick.AddListener(this.OnClickClose);
        }
        if (this.okButton != null)
        {
            this.okButton.onClick.RemoveListener(this.OnClickOk);
            this.okButton.onClick.AddListener(this.OnClickOk);
        }
        if (this.allButton != null)
        {
            this.allButton.onClick.RemoveListener(this.OnClickAll);
            this.allButton.onClick.AddListener(this.OnClickAll);
        }
    }

    /// <summary>
    /// 仅展示一组奖励（单列表模式）。
    /// </summary>
    public void Setup(string title, string desc, IReadOnlyList<RewardItem> items,
        string okText = "确定", Action ok = null,
        string allText = null, Action all = null,
        Action close = null)
    {
        this.BindListenersOnce();

        this.onOk = ok;
        this.onAll = all;
        this.onClose = close;

        this.SetText(this.titleTmp, this.titleText, title);
        this.SetText(this.descTmp, this.descText, desc);

        this.SetButtonText(this.okButtonTmpText, this.okButtonText, okText);
        this.SetButtonText(this.allButtonTmpText, this.allButtonText, allText);

        if (this.okButton != null) this.okButton.gameObject.SetActive(true);
        if (this.allButton != null) this.allButton.gameObject.SetActive(!string.IsNullOrEmpty(allText) && all != null);

        // 单列表：优先使用 itemsRoot/itemsContent/itemTemplate
        this.SetActiveSafe(this.costRoot, false);
        this.SetActiveSafe(this.gainRoot, false);
        if (this.descMiddleTmp != null) this.descMiddleTmp.gameObject.SetActive(false);

        this.SetActiveSafe(this.itemsRoot, true);
        this.BuildList(this.itemsContent, this.itemTemplate, this.spawnedSingle, items);
    }

    /// <summary>
    /// 展示 cost + gain（双列表模式）。
    /// </summary>
    public void SetupCostGain(string title, string descPrefix, string descMiddle,
        IReadOnlyList<RewardItem> costItems, IReadOnlyList<RewardItem> gainItems,
        string okText = "确定", Action ok = null,
        string allText = null, Action all = null,
        Action close = null)
    {
        this.BindListenersOnce();

        this.onOk = ok;
        this.onAll = all;
        this.onClose = close;

        this.SetText(this.titleTmp, this.titleText, title);
        this.SetText(this.descTmp, this.descText, descPrefix);

        if (this.descMiddleTmp != null)
        {
            bool show = !string.IsNullOrEmpty(descMiddle);
            this.descMiddleTmp.gameObject.SetActive(show);
            if (show) this.descMiddleTmp.text = descMiddle;
        }

        this.SetButtonText(this.okButtonTmpText, this.okButtonText, okText);
        this.SetButtonText(this.allButtonTmpText, this.allButtonText, allText);

        if (this.okButton != null) this.okButton.gameObject.SetActive(true);
        if (this.allButton != null) this.allButton.gameObject.SetActive(!string.IsNullOrEmpty(allText) && all != null);

        // 双列表：优先使用 cost/gain 的引用；若没配则回退到单列表合并展示
        bool hasCostCfg = this.costContent != null && this.costItemTemplate != null;
        bool hasGainCfg = this.gainContent != null && this.gainItemTemplate != null;

        if (hasCostCfg || hasGainCfg)
        {
            this.SetActiveSafe(this.itemsRoot, false);

            bool hasCost = costItems != null && costItems.Count > 0;
            bool hasGain = gainItems != null && gainItems.Count > 0;

            this.SetActiveSafe(this.costRoot, hasCost);
            this.SetActiveSafe(this.gainRoot, hasGain);

            if (hasCost) this.BuildList(this.costContent, this.costItemTemplate, this.spawnedCost, costItems);
            else this.ClearSpawned(this.spawnedCost);

            if (hasGain) this.BuildList(this.gainContent, this.gainItemTemplate, this.spawnedGain, gainItems);
            else this.ClearSpawned(this.spawnedGain);
        }
        else
        {
            // 回退：合并成一个列表展示
            List<RewardItem> merged = new List<RewardItem>();
            if (costItems != null) merged.AddRange(costItems);
            if (gainItems != null) merged.AddRange(gainItems);
            this.Setup(title, descPrefix, merged, okText, ok, allText, all, close);
        }
    }

    public void Close()
    {
        this.Hide();
        this.onClose?.Invoke();
    }

    private void OnClickClose()
    {
        this.Close();
    }

    private void OnClickOk()
    {
        this.onOk?.Invoke();
        this.Close();
    }

    private void OnClickAll()
    {
        this.onAll?.Invoke();
        this.Close();
    }

    private void BuildList(Transform content, ItemNodeView template, List<ItemNodeView> pool, IReadOnlyList<RewardItem> items)
    {
        if (content == null || template == null)
        {
            Debug.LogWarning($"[PopupRewardUI] 未配置列表引用：content 或 template 为空，无法显示 items。view={this.name}", this);
            return;
        }

        template.gameObject.SetActive(false); // template 仅用于克隆

        int count = items != null ? items.Count : 0;
        this.EnsurePool(content, template, pool, count);

        for (int i = 0; i < pool.Count; i++)
        {
            ItemNodeView node = pool[i];
            if (node == null) continue;

            if (i < count)
            {
                RewardItem it = items[i];
                node.gameObject.SetActive(true);
                node.SetItem(it.itemId, it.num, it.rarityOverride);
            }
            else
            {
                node.gameObject.SetActive(false);
            }
        }
    }

    private void EnsurePool(Transform content, ItemNodeView template, List<ItemNodeView> pool, int needCount)
    {
        if (needCount < 0) needCount = 0;
        while (pool.Count < needCount)
        {
            ItemNodeView node = Instantiate(template, content);
            node.gameObject.SetActive(false);
            pool.Add(node);
        }
    }

    private void ClearSpawned(List<ItemNodeView> pool)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
            {
                pool[i].gameObject.SetActive(false);
            }
        }
    }

    private void SetText(TMP_Text tmp, Text uiText, string value)
    {
        if (tmp != null)
        {
            tmp.richText = true; // 支持 <sprite> 图文混排
            tmp.text = value ?? "";
        }
        if (uiText != null)
        {
            uiText.supportRichText = true;
            uiText.text = value ?? "";
        }
    }

    private void SetButtonText(TMP_Text tmp, Text uiText, string value)
    {
        if (tmp != null)
        {
            tmp.richText = true; // 支持 <sprite> 图文混排
            tmp.text = value ?? "";
        }
        if (uiText != null)
        {
            uiText.supportRichText = true;
            uiText.text = value ?? "";
        }
    }

    private void SetActiveSafe(GameObject go, bool active)
    {
        if (go != null) go.SetActive(active);
    }
}

