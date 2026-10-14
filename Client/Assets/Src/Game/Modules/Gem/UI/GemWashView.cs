using System.Collections.Generic;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全屏洗炼/分解；散装宝石多选（最多5），洗炼仅消耗洗练石。
/// 预制体 Prefab/Gem/GemWashUI。
/// </summary>
public class GemWashView : BaseView
{
    private const string OdinTabRoot = "洗炼界面";

    /// <summary>与 Resources/Ref/tb_item_ref 中「洗练石」条目 id 一致（勿与占位 id 混淆）。</summary>
    public const int WashStoneItemId = 5;
    private const int MaxSelectCount = 5;

    [TabGroup(OdinTabRoot, "功能")]
    [FoldoutGroup(OdinTabRoot + "/功能/导航与洗练石", Expanded = true)]
    [SerializeField]
    private Button closeBtn;

    [TabGroup(OdinTabRoot, "功能")]
    [FoldoutGroup(OdinTabRoot + "/功能/导航与洗练石")]
    [SerializeField]
    private TMP_Text washStoneTxt;

    [TabGroup(OdinTabRoot, "功能")]
    [FoldoutGroup(OdinTabRoot + "/功能/散装宝石背包", Expanded = true)]
    [SerializeField]
    private CanvasGroup bagCanvasGroup;

    [TabGroup(OdinTabRoot, "功能")]
    [FoldoutGroup(OdinTabRoot + "/功能/散装宝石背包")]
    [SerializeField]
    private Transform gemBagGridRoot;

    [TabGroup(OdinTabRoot, "功能")]
    [FoldoutGroup(OdinTabRoot + "/功能/散装宝石背包")]
    [SerializeField]
    private GameObject gemBagItemPrefab;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）", Expanded = true)]
    [SerializeField]
    private Transform selectedSlotsRoot;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private GameObject selectedSlotItemPrefab;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private GameObject actionArea;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private TMP_Text washTipsTxt;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private Button washDoBtn;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private UIGrayGroup washBtnGray;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/选择态（多选与洗炼分解）")]
    [SerializeField]
    private Button decomposeBtn;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态", Expanded = true)]
    [SerializeField]
    private GameObject stateResult;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private GameObject oldAffixPanel;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private GameObject newAffixPanel;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private TMP_Text oldAffixTxt;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private TMP_Text newAffixTxt;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private Button keepBtn;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/洗炼结果态")]
    [SerializeField]
    private Button replaceBtn;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/单选属性预览（可选；未拖则在槽位父节点下生成 SelectedAffixPreview）")]
    [SerializeField]
    private GameObject selectAffixPreviewRoot;

    [TabGroup(OdinTabRoot, "状态")]
    [FoldoutGroup(OdinTabRoot + "/状态/单选属性预览（可选；未拖则在槽位父节点下生成 SelectedAffixPreview）")]
    [SerializeField]
    private TMP_Text selectAffixPreviewTxt;

    private TMP_Text selectAffixPreviewTxtResolved;

    private readonly List<int> selectedUids = new List<int>(MaxSelectCount);
    private readonly List<ItemNodeView> selectedCells = new List<ItemNodeView>(MaxSelectCount);
    private readonly List<ItemNodeView> bagCells = new List<ItemNodeView>(64);

    private int pendingOriginalTypeId;
    private int pendingResultTypeId;
    private int pendingResultGemUid;
    private bool pendingTargetWasSocket;
    private int pendingSockType;
    private int pendingSockIdx;

    private bool inResultState;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.GemWash;
        this.ResolveWashStoneTextFromHierarchy();
        this.ResolveSelectAffixPreviewFromHierarchy();
        this.EnsureRuntimeWashUiIfNeeded();

        if (this.closeBtn != null)
        {
            this.closeBtn.onClick.AddListener(this.OnClose);
        }

        if (this.washDoBtn != null)
        {
            this.washDoBtn.onClick.AddListener(this.OnClickWash);
        }

        if (this.decomposeBtn != null)
        {
            this.decomposeBtn.onClick.AddListener(this.OnClickDecompose);
        }

        if (this.keepBtn != null)
        {
            this.keepBtn.onClick.AddListener(this.OnClickKeep);
        }

        if (this.replaceBtn != null)
        {
            this.replaceBtn.onClick.AddListener(this.OnClickReplace);
        }

        if (this.washBtnGray == null && this.washDoBtn != null)
        {
            this.washBtnGray = this.washDoBtn.GetComponent<UIGrayGroup>();
            if (this.washBtnGray == null)
            {
                this.washBtnGray = this.washDoBtn.gameObject.AddComponent<UIGrayGroup>();
            }
        }
    }

    private void ResolveWashStoneTextFromHierarchy()
    {
        if (this.washStoneTxt != null)
        {
            return;
        }

        Transform t = this.transform.Find("Top/WashStoneBox/Gold/txt");
        if (t != null)
        {
            this.washStoneTxt = t.GetComponent<TMP_Text>();
        }
    }

    /// <summary>旧预制体未拖引用时，运行时生成洗炼/分解与结果区（与 GemUIPrefabBuilder 布局一致，无 StateSelect 汇总节点）。</summary>
    private void ResolveSelectAffixPreviewFromHierarchy()
    {
        if (this.selectAffixPreviewRoot == null)
        {
            Transform root = this.FindFirstExistingTransform(
                "StateSelect/SelectedAffixPreview",
                "StateSelect/SelectAffixPreview",
                "StateSelect/SelectPreviewPanel",
                "SelectedAffixPreview",
                "SelectAffixPreview",
                "SelectPreviewPanel");
            if (root != null)
            {
                this.selectAffixPreviewRoot = root.gameObject;
            }
        }

        if (this.selectAffixPreviewTxt == null)
        {
            Transform txt = this.FindFirstExistingTransform(
                "StateSelect/SelectedAffixPreview/Txt",
                "StateSelect/SelectedAffixPreview/txt",
                "StateSelect/SelectAffixPreview/Txt",
                "StateSelect/SelectAffixPreview/txt",
                "SelectedAffixPreview/Txt",
                "SelectedAffixPreview/txt",
                "SelectAffixPreview/Txt",
                "SelectAffixPreview/txt");

            if (txt == null && this.selectAffixPreviewRoot != null)
            {
                txt = this.selectAffixPreviewRoot.transform.Find("Txt");
                if (txt == null)
                {
                    txt = this.selectAffixPreviewRoot.transform.Find("txt");
                }
            }

            if (txt != null)
            {
                this.selectAffixPreviewTxt = txt.GetComponent<TMP_Text>();
            }
        }
    }

    private Transform FindFirstExistingTransform(params string[] paths)
    {
        if (paths == null)
        {
            return null;
        }

        for (int i = 0; i < paths.Length; i++)
        {
            string path = paths[i];
            if (string.IsNullOrEmpty(path))
            {
                continue;
            }

            Transform t = this.transform.Find(path);
            if (t != null)
            {
                return t;
            }
        }

        return null;
    }

    private void EnsureRuntimeWashUiIfNeeded()
    {
        if (this.washDoBtn != null && this.selectedSlotsRoot != null && this.stateResult != null && this.decomposeBtn != null
            && this.keepBtn != null && this.replaceBtn != null && this.oldAffixTxt != null && this.newAffixTxt != null)
        {
            return;
        }

        Transform oldRt = this.transform.Find("_WashRuntime");
        if (oldRt != null)
        {
            UnityEngine.Object.Destroy(oldRt.gameObject);
        }

        GameObject rtRoot = new GameObject("_WashRuntime", typeof(RectTransform));
        rtRoot.transform.SetParent(this.transform, false);
        RectTransform rr = rtRoot.GetComponent<RectTransform>();
        GemWashView.StretchRect(rr, 0.05f, 0.42f, 0.95f, 0.74f);

        VerticalLayoutGroup rootV = rtRoot.AddComponent<VerticalLayoutGroup>();
        rootV.spacing = 16;
        rootV.padding = new RectOffset(16, 16, 8, 8);
        rootV.childAlignment = TextAnchor.UpperCenter;
        rootV.childControlWidth = true;
        rootV.childControlHeight = false;
        rootV.childForceExpandWidth = true;
        rootV.childForceExpandHeight = false;

        GameObject slots = new GameObject("SelectedSlotsRoot", typeof(RectTransform));
        slots.transform.SetParent(rtRoot.transform, false);
        RectTransform slotsRt = slots.GetComponent<RectTransform>();
        slotsRt.sizeDelta = new Vector2(640, 120);
        LayoutElement slotsLe = slots.AddComponent<LayoutElement>();
        slotsLe.minHeight = 120;
        HorizontalLayoutGroup slotsH = slots.AddComponent<HorizontalLayoutGroup>();
        slotsH.spacing = 8;
        slotsH.childAlignment = TextAnchor.MiddleCenter;
        this.selectedSlotsRoot = slots.transform;

        GameObject act = new GameObject("ActionArea", typeof(RectTransform));
        act.transform.SetParent(rtRoot.transform, false);
        act.SetActive(false);
        this.actionArea = act;
        VerticalLayoutGroup actV = act.AddComponent<VerticalLayoutGroup>();
        actV.spacing = 12;
        actV.childAlignment = TextAnchor.MiddleCenter;
        actV.childControlWidth = true;
        actV.childControlHeight = false;

        GameObject tipsGo = new GameObject("WashTipsTxt", typeof(RectTransform));
        tipsGo.transform.SetParent(act.transform, false);
        LayoutElement tipsLe = tipsGo.AddComponent<LayoutElement>();
        tipsLe.minHeight = 36;
        TextMeshProUGUI tipsTmp = tipsGo.AddComponent<TextMeshProUGUI>();
        tipsTmp.fontSize = 20;
        tipsTmp.alignment = TextAlignmentOptions.Center;
        tipsTmp.color = Color.white;
        this.washTipsTxt = tipsTmp;

        GameObject btnRow = new GameObject("BtnRow", typeof(RectTransform));
        btnRow.transform.SetParent(act.transform, false);
        btnRow.AddComponent<LayoutElement>().minHeight = 56;
        HorizontalLayoutGroup rowH = btnRow.AddComponent<HorizontalLayoutGroup>();
        rowH.spacing = 24;
        rowH.childAlignment = TextAnchor.MiddleCenter;

        this.washDoBtn = GemWashView.CreateTextButton(btnRow.transform, "WashBtn", "洗炼", 160, 56);
        this.washBtnGray = this.washDoBtn.gameObject.AddComponent<UIGrayGroup>();

        this.decomposeBtn = GemWashView.CreateTextButton(btnRow.transform, "DecomposeBtn", "分解", 160, 56);

        GameObject res = new GameObject("StateResult", typeof(RectTransform));
        res.transform.SetParent(rtRoot.transform, false);
        GemWashView.StretchFull(res.GetComponent<RectTransform>());
        LayoutElement resIgnore = res.AddComponent<LayoutElement>();
        resIgnore.ignoreLayout = true;
        res.SetActive(false);
        this.stateResult = res;
        VerticalLayoutGroup resVg = res.AddComponent<VerticalLayoutGroup>();
        resVg.spacing = 12;
        resVg.padding = new RectOffset(16, 16, 16, 16);
        resVg.childAlignment = TextAnchor.MiddleCenter;

        this.oldAffixPanel = new GameObject("OldAffixPanel", typeof(RectTransform));
        this.oldAffixPanel.transform.SetParent(res.transform, false);
        this.oldAffixPanel.AddComponent<LayoutElement>().minHeight = 64;
        this.oldAffixTxt = GemWashView.CreateCenteredTmp(this.oldAffixPanel.transform, "OldAffixTxt", "原词缀", 20);

        GameObject arrow = new GameObject("Arrow", typeof(RectTransform));
        arrow.transform.SetParent(res.transform, false);
        arrow.AddComponent<LayoutElement>().minHeight = 20;

        this.newAffixPanel = new GameObject("NewAffixPanel", typeof(RectTransform));
        this.newAffixPanel.transform.SetParent(res.transform, false);
        this.newAffixPanel.AddComponent<LayoutElement>().minHeight = 64;
        this.newAffixTxt = GemWashView.CreateCenteredTmp(this.newAffixPanel.transform, "NewAffixTxt", "新词缀", 20);

        GameObject resBtnRow = new GameObject("ResultBtnRow", typeof(RectTransform));
        resBtnRow.transform.SetParent(res.transform, false);
        resBtnRow.AddComponent<LayoutElement>().minHeight = 56;
        HorizontalLayoutGroup resRowH = resBtnRow.AddComponent<HorizontalLayoutGroup>();
        resRowH.spacing = 24;
        resRowH.childAlignment = TextAnchor.MiddleCenter;

        this.keepBtn = GemWashView.CreateTextButton(resBtnRow.transform, "KeepBtn", "保留", 140, 52);
        this.replaceBtn = GemWashView.CreateTextButton(resBtnRow.transform, "ReplaceBtn", "替换", 140, 52);
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void StretchRect(RectTransform rt, float xmin, float ymin, float xmax, float ymax)
    {
        rt.anchorMin = new Vector2(xmin, ymin);
        rt.anchorMax = new Vector2(xmax, ymax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateCenteredTmp(Transform parent, string name, string text, int size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        GemWashView.StretchFull(go.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.enableWordWrapping = true;
        return tmp;
    }

    private static Button CreateTextButton(Transform parent, string name, string label, float minW, float minH)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.minWidth = minW;
        le.minHeight = minH;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.25f, 0.45f, 0.7f, 1f);
        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        GameObject tgo = new GameObject("Text", typeof(RectTransform));
        tgo.transform.SetParent(go.transform, false);
        GemWashView.StretchFull(tgo.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = tgo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 22;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return btn;
    }

    public override void Show()
    {
        base.Show();
        this.ResetSelectState();
        this.RefreshTopCurrency();
        this.RefreshSelectedSlots();
        this.RefreshActionArea();
        this.RefreshBagGrid();
        this.SetResultMode(false);
    }

    private void ResetSelectState()
    {
        this.selectedUids.Clear();
        this.RefreshSelectedSlots();
        this.RefreshActionArea();
    }

    private void RefreshTopCurrency()
    {
        if (this.washStoneTxt != null && PropMgr.Instance != null)
        {
            int n = PropMgr.Instance.GetItemNum(WashStoneItemId);
            this.washStoneTxt.text = n.ToString();
        }
    }

    /// <summary>隐藏多选槽位时优先隐藏 SelectedRow 整行，避免仅隐藏子节点仍占布局高度。</summary>
    private void SetWashSelectSlotsVisible(bool visible)
    {
        if (this.selectedSlotsRoot == null)
        {
            return;
        }

        Transform row = this.selectedSlotsRoot.parent;
        if (row != null && row.name == "SelectedRow")
        {
            row.gameObject.SetActive(visible);
        }
        else
        {
            this.selectedSlotsRoot.gameObject.SetActive(visible);
        }
    }

    private void SetResultMode(bool result)
    {
        this.inResultState = result;

        if (result)
        {
            if (this.washTipsTxt != null)
            {
                this.washTipsTxt.gameObject.SetActive(false);
            }

            if (this.washDoBtn != null)
            {
                this.washDoBtn.gameObject.SetActive(false);
            }

            if (this.decomposeBtn != null)
            {
                this.decomposeBtn.gameObject.SetActive(false);
            }

            if (this.actionArea != null)
            {
                this.actionArea.SetActive(true);
            }

            if (this.stateResult != null)
            {
                this.stateResult.SetActive(true);
            }

            if (this.oldAffixPanel != null)
            {
                this.oldAffixPanel.SetActive(true);
            }

            if (this.newAffixPanel != null)
            {
                this.newAffixPanel.SetActive(true);
            }

            if (this.keepBtn != null)
            {
                this.keepBtn.gameObject.SetActive(true);
            }

            if (this.replaceBtn != null)
            {
                this.replaceBtn.gameObject.SetActive(true);
            }
        }
        else
        {
            this.SetWashSelectSlotsVisible(true);
            this.pendingResultGemUid = 0;
            this.pendingResultTypeId = 0;
            this.pendingOriginalTypeId = 0;

            if (this.stateResult != null)
            {
                this.stateResult.SetActive(false);
            }

            if (this.oldAffixPanel != null)
            {
                this.oldAffixPanel.SetActive(false);
            }

            if (this.newAffixPanel != null)
            {
                this.newAffixPanel.SetActive(false);
            }

            if (this.keepBtn != null)
            {
                this.keepBtn.gameObject.SetActive(false);
            }

            if (this.replaceBtn != null)
            {
                this.replaceBtn.gameObject.SetActive(false);
            }

            // 必须在此刷新槽位：若仅依赖 RefreshBagGrid，其提前 return 时结果态预览格（含 interactable=false）不会清除，表现为无法回到选择态。
            this.RefreshSelectedSlots();
            this.RefreshActionArea();
        }

        if (this.bagCanvasGroup != null)
        {
            this.bagCanvasGroup.interactable = !result;
            this.bagCanvasGroup.blocksRaycasts = !result;
        }

        this.RefreshSelectAffixPreview();
    }

    private void RefreshActionArea()
    {
        if (this.inResultState)
        {
            return;
        }

        bool show = this.selectedUids.Count >= 1;
        if (this.actionArea != null)
        {
            this.actionArea.SetActive(show);
        }

        if (this.washDoBtn != null)
        {
            this.washDoBtn.gameObject.SetActive(show);
        }

        if (this.decomposeBtn != null)
        {
            this.decomposeBtn.gameObject.SetActive(show);
        }

        if (this.washTipsTxt != null)
        {
            this.washTipsTxt.gameObject.SetActive(show);
            if (this.selectedUids.Count == 1 && GemMgr.Instance != null)
            {
                int tid = GemMgr.Instance.GetGemTypeId(this.selectedUids[0]);
                int cost = GemMgr.Instance.GetWashStoneCost(tid);
                this.washTipsTxt.text = $"消耗 {cost} 颗洗练石";
            }
            else
            {
                this.washTipsTxt.text = string.Empty;
            }
        }

        this.RefreshWashBtnGray();
        this.RefreshSelectAffixPreview();
    }

    private void RefreshWashBtnGray()
    {
        bool canWash = false;
        if (this.selectedUids.Count == 1 && GemMgr.Instance != null && PropMgr.Instance != null)
        {
            int uid = this.selectedUids[0];
            int typeId = GemMgr.Instance.GetGemTypeId(uid);
            if (GemMgr.Instance.IsLooseGemUid(uid) && GemMgr.Instance.CanWash(typeId, WashStoneItemId))
            {
                canWash = true;
            }
        }

        if (this.washBtnGray != null)
        {
            this.washBtnGray.IsGray = !canWash;
        }

        if (this.washDoBtn != null)
        {
            this.washDoBtn.interactable = canWash;
        }
    }

    private GameObject SlotPrefab()
    {
        return this.selectedSlotItemPrefab != null ? this.selectedSlotItemPrefab : this.gemBagItemPrefab;
    }

    /// <summary>ItemNodeView 预制体根上往往无 Button；在根或子级解析，必要时在根上补 Button（日志已证实 33/33 无根 Button）。</summary>
    private static Button ResolveItemCellButton(ItemNodeView cell)
    {
        if (cell == null)
        {
            return null;
        }

        GameObject root = cell.gameObject;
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
        Image graphic = cell.GetComponentInChildren<Image>(true);
        if (graphic == null)
        {
            graphic = root.AddComponent<Image>();
            graphic.color = new Color(1f, 1f, 1f, 0.01f);
        }

        btn.targetGraphic = graphic;
        return btn;
    }

    private void RefreshSelectedSlots()
    {
        if (this.selectedSlotsRoot == null || this.SlotPrefab() == null)
        {
            return;
        }

        while (this.selectedCells.Count < MaxSelectCount)
        {
            GameObject go = UnityEngine.Object.Instantiate(this.SlotPrefab(), this.selectedSlotsRoot);
            ItemNodeView cell = go.GetComponent<ItemNodeView>();
            if (cell == null)
            {
                cell = go.AddComponent<ItemNodeView>();
            }

            this.selectedCells.Add(cell);
        }

        if (this.inResultState && this.pendingResultGemUid > 0 && this.pendingResultTypeId > 0)
        {
            for (int i = 0; i < this.selectedCells.Count; i++)
            {
                bool on = i == 0;
                this.selectedCells[i].gameObject.SetActive(on);
                if (!on)
                {
                    continue;
                }

                this.selectedCells[i].SetItem(this.pendingResultTypeId, 0);
                Button btn = ResolveItemCellButton(this.selectedCells[i]);
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.interactable = false;
                }
            }

            return;
        }

        for (int i = 0; i < this.selectedCells.Count; i++)
        {
            bool on = i < this.selectedUids.Count;
            this.selectedCells[i].gameObject.SetActive(on);
            if (!on)
            {
                continue;
            }

            int uid = this.selectedUids[i];
            int typeId = GemMgr.Instance != null ? GemMgr.Instance.GetGemTypeId(uid) : 0;
            this.selectedCells[i].SetItem(typeId, 0);

            Button btn = ResolveItemCellButton(this.selectedCells[i]);
            if (btn != null)
            {
                btn.interactable = true;
                btn.onClick.RemoveAllListeners();
                int capturedUid = uid;
                btn.onClick.AddListener(() => this.OnClickSelectedSlot(capturedUid));
            }
        }
    }

    private void OnClickSelectedSlot(int gemUid)
    {
        if (this.inResultState)
        {
            return;
        }

        this.selectedUids.Remove(gemUid);
        this.RefreshSelectedSlots();
        this.RefreshActionArea();
        this.RefreshBagGrid();
    }

    private void PruneInvalidSelections()
    {
        if (GemMgr.Instance == null)
        {
            this.selectedUids.Clear();
            return;
        }

        for (int i = this.selectedUids.Count - 1; i >= 0; i--)
        {
            int uid = this.selectedUids[i];
            if (!GemMgr.Instance.IsLooseGemUid(uid))
            {
                this.selectedUids.RemoveAt(i);
            }
        }
    }


    /// <summary>外部（如通用道具说明分解）改变散装宝石后，若洗炼界面已打开则刷新背包格与选择。</summary>
    public void RefreshAfterExternalGemChange()
    {
        if (this.gemBagGridRoot == null)
        {
            return;
        }

        this.RefreshBagGrid();
    }
    private void RefreshBagGrid()
    {
        if (this.gemBagGridRoot == null || this.gemBagItemPrefab == null || PropMgr.Instance == null || GemMgr.Instance == null || PropMgr.Instance.data == null || PropMgr.Instance.data.itemDic == null)
        {
            return;
        }

        this.PruneInvalidSelections();
        if (!this.inResultState)
        {
            this.RefreshSelectedSlots();
            this.RefreshActionArea();
        }
        else
        {
            this.RefreshSelectedSlots();
        }

        List<int> ids = GemMgr.Instance.BuildSortedLooseGemInstanceIds();
        if (this.inResultState && this.pendingResultGemUid > 0)
        {
            ids.Remove(this.pendingResultGemUid);
        }

        while (this.bagCells.Count < ids.Count)
        {
            GameObject go = UnityEngine.Object.Instantiate(this.gemBagItemPrefab, this.gemBagGridRoot);
            ItemNodeView cell = go.GetComponent<ItemNodeView>();
            if (cell == null)
            {
                cell = go.AddComponent<ItemNodeView>();
            }

            this.bagCells.Add(cell);
        }

        for (int i = 0; i < this.bagCells.Count; i++)
        {
            bool on = i < ids.Count;
            this.bagCells[i].gameObject.SetActive(on);
            if (!on)
            {
                continue;
            }

            int uid = ids[i];
            int typeId = GemMgr.Instance.GetGemTypeId(uid);
            this.bagCells[i].SetItem(typeId, 0);
            this.SetBagCellSelectedVisual(this.bagCells[i].transform, this.selectedUids.Contains(uid));

            Button btn = ResolveItemCellButton(this.bagCells[i]);
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                int capturedUid = uid;
                btn.onClick.AddListener(() => this.OnClickBagGem(capturedUid));
            }
        }
    }

    private void SetSelectAffixPreviewVisible(bool visible)
    {
        if (this.selectAffixPreviewRoot != null)
        {
            this.selectAffixPreviewRoot.SetActive(visible);
        }
    }

    private void EnsureSelectAffixPreviewResolved()
    {
        if (this.selectAffixPreviewTxt != null)
        {
            this.selectAffixPreviewTxtResolved = this.selectAffixPreviewTxt;
            return;
        }

        if (this.selectAffixPreviewRoot != null)
        {
            this.selectAffixPreviewTxtResolved = this.selectAffixPreviewRoot.GetComponentInChildren<TMP_Text>(true);
            return;
        }
    }

    private void RefreshSelectAffixPreview()
    {
        if (this.inResultState)
        {
            this.SetSelectAffixPreviewVisible(false);
            return;
        }

        if (this.selectedUids.Count != 1 || GemMgr.Instance == null)
        {
            this.SetSelectAffixPreviewVisible(false);
            return;
        }

        int uid = this.selectedUids[0];
        if (!GemMgr.Instance.IsLooseGemUid(uid))
        {
            this.SetSelectAffixPreviewVisible(false);
            return;
        }

        this.EnsureSelectAffixPreviewResolved();
        if (this.selectAffixPreviewTxtResolved == null)
        {
            return;
        }

        int tid = GemMgr.Instance.GetGemTypeId(uid);
        string summary = GemWashView.BuildAffixSummary(tid);
        ItemRef ir = GemMgr.Instance.GetGemRef(tid);
        string nameLine = ir != null && !string.IsNullOrEmpty(ir.name) ? ir.name : $"宝石 #{tid}";
        this.selectAffixPreviewTxtResolved.text = $"{nameLine}\n{summary}";
        this.SetSelectAffixPreviewVisible(true);
    }

    public static int GetDecomposeWashStonePreview(int gemTypeId)
    {
        if (GemMgr.Instance == null)
        {
            return 0;
        }

        ItemRef r = GemMgr.Instance.GetGemRef(gemTypeId);
        if (r == null)
        {
            return 0;
        }

        int g = r.decomposeWashStone;
        return g < 0 ? 0 : g;
    }

    private bool TryBuildDecomposeConfirm(out string doc, out int decomposableCount, out int estWashStone)
    {
        doc = string.Empty;
        decomposableCount = 0;
        estWashStone = 0;
        if (GemMgr.Instance == null)
        {
            return false;
        }

        for (int i = 0; i < this.selectedUids.Count; i++)
        {
            int uid = this.selectedUids[i];
            if (!GemMgr.Instance.CanDecomposeLooseGem(uid))
            {
                continue;
            }

            decomposableCount++;
            int tid = GemMgr.Instance.GetGemTypeId(uid);
            estWashStone += GemWashView.GetDecomposeWashStonePreview(tid);
        }

        if (decomposableCount == 0)
        {
            return false;
        }

        doc = $"将分解 {decomposableCount} 颗宝石，预计获得洗练石 {estWashStone} 颗（以实际为准）。是否继续？";
        return true;
    }

    private void PerformWashAfterConfirm(int snapUid)
    {
        if (GemMgr.Instance == null)
        {
            return;
        }

        if (this.selectedUids.Count != 1 || this.selectedUids[0] != snapUid)
        {
            PromptMgr.Instance.ShowRollPrompt("选择已变化，请重新操作");
            return;
        }

        int uid = snapUid;
        int mainTypeId = GemMgr.Instance.GetGemTypeId(uid);
        if (!GemMgr.Instance.CanWash(mainTypeId, WashStoneItemId))
        {
            PromptMgr.Instance.ShowRollPrompt("洗炼条件不足");
            return;
        }

        this.pendingOriginalTypeId = mainTypeId;
        this.pendingTargetWasSocket = false;
        this.pendingSockType = 0;
        this.pendingSockIdx = 0;

        int resultId = GemMgr.Instance.WashLooseGem(uid, WashStoneItemId, out int resultUid);
        if (resultId <= 0)
        {
            return;
        }

        this.pendingResultTypeId = resultId;
        this.pendingResultGemUid = resultUid;

        if (this.oldAffixTxt != null)
        {
            this.oldAffixTxt.text = GemWashView.BuildAffixSummary(this.pendingOriginalTypeId);
        }

        if (this.newAffixTxt != null)
        {
            this.newAffixTxt.text = GemWashView.BuildAffixSummary(resultId);
        }

        this.selectedUids.Clear();
        this.SetResultMode(true);
        this.RefreshTopCurrency();
        this.RefreshSelectedSlots();
        this.RefreshBagGrid();
    }

    private void PerformDecomposeAfterConfirm(List<int> uids)
    {
        if (GemMgr.Instance == null || PropMgr.Instance == null || uids == null || uids.Count == 0)
        {
            return;
        }

        List<int> work = new List<int>(uids);
        int totalGain = 0;
        int done = 0;
        for (int i = 0; i < work.Count; i++)
        {
            int uid = work[i];
            if (!GemMgr.Instance.CanDecomposeLooseGem(uid))
            {
                continue;
            }

            totalGain += GemMgr.Instance.DecomposeLooseGem(uid, WashStoneItemId);
            done++;
        }

        this.selectedUids.Clear();
        this.RefreshTopCurrency();
        this.RefreshSelectedSlots();
        this.SetResultMode(false);
        this.RefreshBagGrid();

        if (done == 0)
        {
            PromptMgr.Instance.ShowRollPrompt("无法分解所选宝石");
            return;
        }

        PopupData pd = new PopupData();
        pd.tlile = "恭喜获得";
        pd.doc = string.Empty;
        pd.gainItems = new List<PopupData.ItemStack> { new PopupData.ItemStack(WashStoneItemId, totalGain) };
        pd.okStr = "确定";
        PopupRewardView.ShowView(pd);
    }

    private void SetBagCellSelectedVisual(Transform cellRoot, bool selected)
    {
        Transform mark = cellRoot.Find("WashSelectMark");
        if (mark == null)
        {
            GameObject go = new GameObject("WashSelectMark");
            go.transform.SetParent(cellRoot, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.85f, 0.2f, 0.35f);
            img.raycastTarget = false;
            mark = go.transform;
        }

        mark.gameObject.SetActive(selected);
    }

    private void OnClickBagGem(int gemUid)
    {
        if (this.inResultState || GemMgr.Instance == null || PropMgr.Instance == null)
        {
            return;
        }

        int gemTypeId = GemMgr.Instance.GetGemTypeId(gemUid);
        if (!GemMgr.Instance.IsGem(gemTypeId) || !GemMgr.Instance.IsLooseGemUid(gemUid))
        {
            return;
        }

        int idx = this.selectedUids.IndexOf(gemUid);
        if (idx >= 0)
        {
            this.selectedUids.RemoveAt(idx);
        }
        else
        {
            if (this.selectedUids.Count >= MaxSelectCount)
            {
                return;
            }

            this.selectedUids.Add(gemUid);
        }

        this.RefreshSelectedSlots();
        this.RefreshActionArea();
        this.RefreshBagGrid();
    }

    private void OnClickWash()
    {
        if (GemMgr.Instance == null || this.selectedUids.Count != 1)
        {
            return;
        }

        int uid = this.selectedUids[0];
        int mainTypeId = GemMgr.Instance.GetGemTypeId(uid);
        if (!GemMgr.Instance.CanWash(mainTypeId, WashStoneItemId))
        {
            PromptMgr.Instance.ShowRollPrompt("洗炼条件不足");
            return;
        }

        int cost = GemMgr.Instance.GetWashStoneCost(mainTypeId);
        int snapUid = uid;
        PopupData popup = new PopupData();
        popup.tlile = "确认洗炼";
        popup.doc = $"是否消耗 {cost} 颗洗练石对当前宝石进行洗炼？洗炼后将随机获得一颗同级其他类型宝石。";
        popup.okStr = "洗炼";
        popup.cancelStr = "取消";
        popup.okHandler = () => this.PerformWashAfterConfirm(snapUid);
        PopupView.ShowView(popup);
    }

    private static string BuildAffixSummary(int gemItemId)
    {
        if (GemMgr.Instance == null)
        {
            return string.Empty;
        }

        ItemRef g = GemMgr.Instance.GetGemRef(gemItemId);
        if (g == null)
        {
            return string.Empty;
        }

        if (g.affixId <= 0)
        {
            return "(无词缀)";
        }

        Dictionary<int, AffixRef> map = RefMgr.Instance != null ? RefMgr.Instance.GetAffixRefs() : null;
        if (map != null && map.TryGetValue(g.affixId, out AffixRef ar) && ar != null)
        {
            return !string.IsNullOrEmpty(ar.desc) ? ar.desc : ar.name;
        }

        return $"词缀#{g.affixId}";
    }

    private void OnClickDecompose()
    {
        if (GemMgr.Instance == null || PropMgr.Instance == null || this.selectedUids.Count == 0)
        {
            return;
        }

        if (!this.TryBuildDecomposeConfirm(out string doc, out _, out _))
        {
            PromptMgr.Instance.ShowRollPrompt("无法分解所选宝石");
            return;
        }

        List<int> snap = new List<int>(this.selectedUids);
        PopupData popup = new PopupData();
        popup.tlile = "确认分解";
        popup.doc = doc;
        popup.okStr = "分解";
        popup.cancelStr = "取消";
        popup.okHandler = () => this.PerformDecomposeAfterConfirm(snap);
        PopupView.ShowView(popup);
    }

    private void OnClickKeep()
    {
        if (GemMgr.Instance == null)
        {
            return;
        }

        if (this.pendingTargetWasSocket)
        {
            GemMgr.Instance.RevertWashKeepPrimary(
                this.pendingOriginalTypeId,
                this.pendingResultTypeId,
                true,
                this.pendingSockType,
                this.pendingSockIdx);
        }
        else
        {
            GemMgr.Instance.RevertWashKeepPrimaryLoose(this.pendingOriginalTypeId, this.pendingResultGemUid);
        }

        this.SetResultMode(false);
        this.RefreshBagGrid();
        this.RefreshTopCurrency();
    }

    private void OnClickReplace()
    {
        this.SetResultMode(false);
        this.RefreshBagGrid();
        this.RefreshTopCurrency();
    }

    protected override void OnClose()
    {
        PanelMgr.Instance.HidePanel(this.panelId);
    }
}
