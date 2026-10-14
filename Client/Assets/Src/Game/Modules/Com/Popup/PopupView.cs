using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 提示弹窗
/// 长工
/// 2023-02-20 10:44
/// </summary>
public class PopupView : BasePopupView
{
    [Header("Item List (TMP) - optional")]
    [SerializeField] private GameObject itemsRoot;
    [SerializeField] private TMP_Text descMiddleText; // 购买场景显示“获得”
    [SerializeField] private GameObject costRoot;
    [SerializeField] private Transform costContent;
    [SerializeField] private GameObject gainRoot;
    [SerializeField] private Transform gainContent;
    [SerializeField] private PopupItemRowView itemRowTemplate;

    private readonly List<GameObject> spawnedRows = new List<GameObject>();
    //
    public override void Init()
    {
        base.Init();
        this.TryBindListRefs();
    }
    public override void Show<T>(T t)
    {
        base.Show(t);
        // this.data = t as PopupData;
        // this.InitText();
        // this.gameObject.SetActive(true);
        
        // 如果同时有okHandler和allHandler，两个按钮都显示（用于免广告券场景）
        if (this.data.allHandler != null && this.data.okHandler != null)
        {
            // 两个按钮都显示，不隐藏任何按钮
            Transform okBtn = this.FindButtonNode("okBtn");
            if (okBtn != null) okBtn.gameObject.SetActive(true);
            Transform allBtn = this.FindButtonNode("allBtn");
            if (allBtn != null) allBtn.gameObject.SetActive(true);
        }
        else if (this.data.allHandler != null)
        {
            // 只有allHandler，隐藏okBtn
            Transform okBtn = this.FindButtonNode("okBtn");
            if (okBtn != null) okBtn.gameObject.SetActive(false);
            Transform allBtn = this.FindButtonNode("allBtn");
            if (allBtn != null) allBtn.gameObject.SetActive(true);
        }
        else
        {
            // 只有okHandler或都没有，隐藏allBtn
            Transform okBtn = this.FindButtonNode("okBtn");
            if (okBtn != null) okBtn.gameObject.SetActive(true);
            Transform allBtn = this.FindButtonNode("allBtn");
            if (allBtn != null) allBtn.gameObject.SetActive(false);
        }

        this.RefreshItemList();
        var rewardedButton = this.FindButtonNode("okBtn");
        if (rewardedButton != null)
            TencentAdPlacementVisibility.Bind(rewardedButton.GetComponent<Button>(), this.data.rewardedSlot, newContext: true);
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void InitText()
    {
        base.InitText();

        // 设置okBtn文本
        Transform okBtnRoot = this.FindButtonNode("okBtn");
        if (okBtnRoot != null && okBtnRoot.gameObject.activeSelf)
        {
            this.SetTextOnChild(okBtnRoot, this.data.okStr);
        }

        // 设置allBtn文本（免广告券按钮）
        Transform allBtnRoot = this.FindButtonNode("allBtn");
        if (allBtnRoot != null && allBtnRoot.gameObject.activeSelf && this.data.allHandler != null)
        {
            this.SetTextOnChild(allBtnRoot, this.data.allStr);
        }

        // 设置 closeBtn 文本（与 okBtn/allBtn 同层级：closeBtn）
        // 注意：closeBtnLit 是永远显示的保底关闭按钮，这里不控制它的显示隐藏。
        Transform closeBtn = this.FindButtonNode("closeBtn");
        if (closeBtn != null)
        {
            bool showClose = !string.IsNullOrEmpty(this.data.cancelStr);
            closeBtn.gameObject.SetActive(showClose);
            if (showClose)
            {
                this.SetTextOnChild(closeBtn, this.data.cancelStr);
            }
        }
        
        // txt = this.transform.Find("cancelBtn").GetComponentInChildren<Text>();
        // txt.text = this.data.cancelStr;
    }

    private void SetTextOnChild(Transform root, string text)
    {
        if (root == null) return;
        TMP_Text tmp = root.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.richText = true; // 支持 <sprite> 等图文混排标签
            tmp.text = text ?? "";
            return;
        }
        Text uiText = root.GetComponentInChildren<Text>(true);
        if (uiText != null)
        {
            uiText.supportRichText = true;
            uiText.text = text ?? "";
        }
    }

    private void TryBindListRefs()
    {
        if (this.itemsRoot == null)
        {
            Transform t = this.transform.Find("items");
            if (t != null) this.itemsRoot = t.gameObject;
        }
        if (this.descMiddleText == null)
        {
            Transform t = this.transform.Find("des2Txt");
            if (t != null) this.descMiddleText = t.GetComponent<TMP_Text>();
            if (this.descMiddleText == null && t != null) this.descMiddleText = t.GetComponentInChildren<TMP_Text>(true);
        }
        if (this.costRoot == null)
        {
            Transform t = this.transform.Find("items/cost");
            if (t != null) this.costRoot = t.gameObject;
        }
        if (this.costContent == null)
        {
            Transform t = this.transform.Find("items/cost/content");
            if (t != null) this.costContent = t;
        }
        if (this.gainRoot == null)
        {
            Transform t = this.transform.Find("items/gain");
            if (t != null) this.gainRoot = t.gameObject;
        }
        if (this.gainContent == null)
        {
            Transform t = this.transform.Find("items/gain/content");
            if (t != null) this.gainContent = t;
        }
        if (this.itemRowTemplate == null)
        {
            Transform t = this.transform.Find("items/itemRowTemplate");
            if (t != null) this.itemRowTemplate = t.GetComponent<PopupItemRowView>();
        }
    }

    private void RefreshItemList()
    {
        this.TryBindListRefs();
        this.ClearRows();

        bool hasCost = this.data != null && this.data.costItems != null && this.data.costItems.Count > 0;
        bool hasGain = this.data != null && this.data.gainItems != null && this.data.gainItems.Count > 0;

        if (this.itemsRoot == null)
        {
            return; // 未改Prefab就不展示列表（仍会显示纯文本doc）
        }

        this.itemsRoot.SetActive(hasCost || hasGain);

        if (this.costRoot != null) this.costRoot.SetActive(hasCost);
        if (this.gainRoot != null) this.gainRoot.SetActive(hasGain);

        if (this.descMiddleText != null)
        {
            bool showMiddle = !string.IsNullOrEmpty(this.data.doc2) && hasCost && hasGain;
            this.descMiddleText.gameObject.SetActive(showMiddle);
            if (showMiddle) this.descMiddleText.text = this.data.doc2;
        }

        if (hasCost) this.BuildRows(this.costContent, this.data.costItems);
        if (hasGain) this.BuildRows(this.gainContent, this.data.gainItems);
    }

    private void BuildRows(Transform parent, List<PopupData.ItemStack> items)
    {
        if (parent == null || this.itemRowTemplate == null || items == null)
        {
            return;
        }

        // template 保持不显示，只用于克隆
        this.itemRowTemplate.gameObject.SetActive(false);

        for (int i = 0; i < items.Count; i++)
        {
            PopupData.ItemStack s = items[i];
            PopupItemRowView row = Instantiate(this.itemRowTemplate, parent);
            row.gameObject.SetActive(true);
            row.SetItem(s.itemId, s.num);
            this.spawnedRows.Add(row.gameObject);
        }
    }

    private void ClearRows()
    {
        for (int i = 0; i < this.spawnedRows.Count; i++)
        {
            if (this.spawnedRows[i] != null)
            {
                Destroy(this.spawnedRows[i]);
            }
        }
        this.spawnedRows.Clear();
    }

    public static PopupView ins;
    public static void ShowView(PopupData data)
    {
        if (PopupView.ins == null)
        {
            string url = "Prefab/Com/Prompt/View/PopupUI";
            PopupView.ins = UIMgr.Instance.ShowItem<PopupView>(url, GameUI.Instance.tip);
        }
        PopupView.ins.Show(data);
    }
}
