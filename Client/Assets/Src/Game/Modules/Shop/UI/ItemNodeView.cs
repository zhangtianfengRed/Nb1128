using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 通用道具展示节点（用于每日奖励与商城商品展示）
/// 采用拖拽引用方式绑定UI节点
/// </summary>
public class ItemNodeView : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text numText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("State")]
    [SerializeField, Range(0f, 1f)] private float lockedAlpha = 0.5f;

    [Header("Click")]
    [Tooltip("开启后点击格子会打开通用道具说明（Addressables ItemInfo）；洗练等界面请关闭或由业务 RemoveAllListeners 覆盖")]
    [SerializeField] private bool openItemInfoOnClick;

    [Header("Rarity Nodes")]
    [Tooltip("稀有度节点组：按 rarity 索引显示（未命中时全隐藏）。由美术提供一组节点引用，通过显隐控制稀有度表现")]
    [SerializeField] private GameObject[] rarityNodes;


    /// <summary>
    /// 与格子内稀有度显隐规则一致：仅第 <paramref name="rarityIndex"/> 个节点激活，其余非 null 节点关闭。
    /// </summary>
    public static void ApplyRarityNodeVisibility(GameObject[] rarityNodes, int rarityIndex)
    {
        if (rarityNodes == null || rarityNodes.Length == 0)
        {
            return;
        }

        for (int i = 0; i < rarityNodes.Length; i++)
        {
            if (rarityNodes[i] != null)
            {
                rarityNodes[i].SetActive(i == rarityIndex);
            }
        }
    }

    private int lastItemId;
    private int lastNum;
    private int lastLooseGemUid;
    private UnityAction defaultItemInfoClickHandler;
    private bool hasDefaultNumColor;
    private Color defaultNumColor;

    /// <summary>是否点击打开 <see cref="PopupItemInfoUI"/>（Setter 会刷新绑定）。</summary>
    public bool OpenItemInfoOnClick
    {
        get => this.openItemInfoOnClick;
        set
        {
            this.openItemInfoOnClick = value;
            this.SyncDefaultItemInfoClickBinding();
        }
    }

    /// <param name="rarityOverride">传 -1 表示使用 ItemRef.rarity</param>
    public void SetItem(int itemId, int num, int rarityOverride = -1, int looseGemUid = 0)
    {
        ItemRef itemRef = null;
        if (itemId > 0)
        {
            itemRef = PropMgr.Instance.GetItemRef(itemId);
        }

        ShopFragmentPortrait portrait = this.GetComponent<ShopFragmentPortrait>();
        bool hasShopPortrait = portrait != null && portrait.Apply(itemId);
        if (this.iconImage != null && !hasShopPortrait)
        {
            string iconKey = itemRef != null && !string.IsNullOrEmpty(itemRef.icon) ? itemRef.icon : string.Empty;
            SpriteLoader.SetSpriteAsync(this.iconImage, iconKey, toggleEnabled: true);
        }

        if (this.numText != null)
        {
            this.EnsureDefaultNumColor();
            this.numText.text = num != 0 ? num.ToString() : "";
            this.ResetNumColor();
        }

        int rarity = rarityOverride;
        if (rarity < 0)
        {
            rarity = itemRef != null ? itemRef.rarity : 0;
        }

        ApplyRarityNodeVisibility(this.rarityNodes, rarity);

        this.lastItemId = itemId;
        this.lastNum = num;
        this.lastLooseGemUid = looseGemUid;
        this.SyncDefaultItemInfoClickBinding();
    }

    public void SetNumColor(Color color)
    {
        if (this.numText == null)
        {
            return;
        }

        this.EnsureDefaultNumColor();
        this.numText.color = color;
    }

    public void ResetNumColor()
    {
        if (this.numText == null)
        {
            return;
        }

        this.EnsureDefaultNumColor();
        this.numText.color = this.defaultNumColor;
    }

    /// <summary>
    /// 设置锁定状态：通过透明度表现不可用（默认 80% 可见度）。
    /// </summary>
    public void SetLocked(bool locked)
    {
        if (this.canvasGroup == null)
        {
            this.canvasGroup = this.GetComponent<CanvasGroup>();
            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.gameObject.AddComponent<CanvasGroup>();
            }
        }

        this.canvasGroup.alpha = locked ? this.lockedAlpha : 1f;
    }

    private void OnDefaultItemInfoClicked()
    {
        PopupItemInfoUI.Show(this.lastItemId, this.lastNum, this.lastLooseGemUid);
    }

    private void SyncDefaultItemInfoClickBinding()
    {
        Button existing = this.gameObject.GetComponent<Button>();
        if (existing == null)
        {
            existing = this.GetComponentInChildren<Button>(true);
        }

        if (existing != null && this.defaultItemInfoClickHandler != null)
        {
            existing.onClick.RemoveListener(this.defaultItemInfoClickHandler);
        }

        if (!this.openItemInfoOnClick)
        {
            return;
        }

        Button btn = this.EnsureClickableButton();
        if (btn == null)
        {
            return;
        }

        if (this.defaultItemInfoClickHandler == null)
        {
            this.defaultItemInfoClickHandler = this.OnDefaultItemInfoClicked;
        }

        btn.onClick.RemoveListener(this.defaultItemInfoClickHandler);
        if (this.lastItemId > 0)
        {
            btn.onClick.AddListener(this.defaultItemInfoClickHandler);
        }
    }

    /// <summary>与 GemWashView.ResolveItemCellButton 一致：保证格子可点。</summary>
    private Button EnsureClickableButton()
    {
        GameObject root = this.gameObject;
        Button btn = root.GetComponent<Button>();
        if (btn != null)
        {
            return btn;
        }

        btn = root.GetComponentInChildren<Button>(true);
        if (btn != null)
        {
            return btn;
        }

        btn = root.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        Image graphic = this.GetComponentInChildren<Image>(true);
        if (graphic == null)
        {
            graphic = root.AddComponent<Image>();
            graphic.color = new Color(1f, 1f, 1f, 0.01f);
        }

        btn.targetGraphic = graphic;
        return btn;
    }

    private void EnsureDefaultNumColor()
    {
        if (this.hasDefaultNumColor || this.numText == null)
        {
            return;
        }

        this.defaultNumColor = this.numText.color;
        this.hasDefaultNumColor = true;
    }
}
