using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PopupItemInfoUI : MonoBehaviour
{
    public static PopupItemInfoUI Instance { get; private set; }

    [SerializeField] private ItemNodeView itemNode;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button headerCloseButton;
    [SerializeField] private Button decomposeButton;
    [SerializeField] private Button socketButton;

    [Header("Rarity Nodes")]
    [SerializeField] private GameObject[] rarityNodes;

    private bool refsResolved;
    private Button rootCloseButton;
    private int contextLooseGemUid;
    private Action contextSocketHandler;
    private bool buttonsBound;

    private void Awake()
    {
        Instance = this;
        this.ResolveRefsIfNeeded();
        this.EnsureRootCloseButton();
        this.BindButtonsOnce();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BindButtonsOnce()
    {
        if (this.buttonsBound) return;
        this.buttonsBound = true;
        Transform panel = this.transform.Find("Panel");
        if (this.closeButton == null && panel != null)
        {
            Transform t = panel.Find("CloseBtn") ?? panel.Find("BtnClose") ?? panel.Find("closeBtn");
            if (t != null) this.closeButton = t.GetComponent<Button>();
        }
        if (this.decomposeButton == null && panel != null)
        {
            Transform t = panel.Find("DecomposeBtn") ?? panel.Find("BtnDecompose");
            if (t != null) this.decomposeButton = t.GetComponent<Button>();
        }
        if (this.socketButton == null && panel != null)
        {
            Transform t = panel.Find("SocketBtn")
                ?? panel.Find("BtnSocket")
                ?? panel.Find("Btns/Btn_Yellow (1)")
                ?? panel.Find("Btns/Btn_Yellow");
            if (t != null) this.socketButton = t.GetComponent<Button>();
        }
        if (this.closeButton != null)
        {
            this.closeButton.onClick.RemoveListener(this.Hide);
            this.closeButton.onClick.AddListener(this.Hide);
        }
        if (this.headerCloseButton != null)
        {
            this.headerCloseButton.onClick.AddListener(this.Hide);
        }
        if (this.decomposeButton != null)
        {
            this.decomposeButton.onClick.RemoveListener(this.OnClickDecompose);
            this.decomposeButton.onClick.AddListener(this.OnClickDecompose);
        }
        if (this.socketButton != null)
        {
            this.socketButton.onClick.RemoveListener(this.OnClickSocket);
            this.socketButton.onClick.AddListener(this.OnClickSocket);
        }
    }

    private void ResolveRefsIfNeeded()
    {
        if (this.refsResolved) return;
        this.refsResolved = true;
        Transform panel = this.transform.Find("Panel");
        if (this.nameText == null && panel != null)
        {
            Transform t = panel.Find("Title");
            if (t != null) this.nameText = t.GetComponent<TMP_Text>();
        }
        if (this.itemNode == null)
            this.itemNode = this.GetComponentInChildren<ItemNodeView>(true);
        this.EnsureDescText(panel);
        this.BindButtonsOnce();
    }

    private void EnsureDescText(Transform panel)
    {
        if (this.descText != null || panel == null) return;
        Transform descTr = panel.Find("Desc");
        if (descTr != null)
        {
            this.descText = descTr.GetComponent<TMP_Text>();
            if (this.descText != null) return;
        }
        GameObject go = new GameObject("Desc");
        go.layer = panel.gameObject.layer;
        go.transform.SetParent(panel, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -480f);
        rt.sizeDelta = new Vector2(-160f, 400f);
        TMP_Text src = this.nameText;
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (src != null)
        {
            tmp.font = src.font;
            tmp.fontSharedMaterials = src.fontSharedMaterials;
            tmp.fontSize = src.fontSize * 0.65f;
            tmp.color = src.color;
            tmp.alignment = TextAlignmentOptions.TopLeft;
        }
        tmp.enableWordWrapping = true;
        tmp.richText = true;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        this.descText = tmp;
    }

    private void EnsureRootCloseButton()
    {
        if (this.rootCloseButton != null) return;
        Image img = this.GetComponent<Image>();
        if (img == null) return;
        this.rootCloseButton = this.gameObject.GetComponent<Button>() ?? this.gameObject.AddComponent<Button>();
        this.rootCloseButton.targetGraphic = img;
        this.rootCloseButton.onClick.RemoveListener(this.Hide);
        this.rootCloseButton.onClick.AddListener(this.Hide);
    }

    public static async void Show(int itemId, int num, int looseGemUid = 0, Action onSocket = null)
    {
        try { await ShowAsync(itemId, num, looseGemUid, onSocket); }
        catch (System.Exception e) { Debug.LogError("[PopupItemInfoUI] Show failed: " + e.Message); }
    }

    public static async Task ShowAsync(int itemId, int num, int looseGemUid = 0, Action onSocket = null)
    {
        if (itemId <= 0) return;
        GameObject tip = GameUI.Instance != null ? GameUI.Instance.tip : null;
        if (tip == null || UIMgr.Instance == null)
        {
            Debug.LogWarning("[PopupItemInfoUI] GameUI.tip or UIMgr not ready");
            return;
        }
        PopupItemInfoUI ui = Instance;
        if (ui == null)
        {
            GameObject go = await UIMgr.Instance.AddPrefabAsync(GemAddressables.ItemInfoUI, tip, false);
            if (go == null) return;
            ui = go.GetComponent<PopupItemInfoUI>();
            if (ui == null) ui = go.AddComponent<PopupItemInfoUI>();
        }
        ui.gameObject.SetActive(true);
        ui.Setup(itemId, num, looseGemUid, onSocket);
    }

    public void Setup(int itemId, int num, int looseGemUid = 0, Action onSocket = null)
    {
        this.ResolveRefsIfNeeded();
        this.contextLooseGemUid = looseGemUid;
        this.contextSocketHandler = onSocket;
        ItemRef r = PropMgr.Instance != null ? PropMgr.Instance.GetItemRef(itemId) : null;
        string name = r != null ? (r.name ?? "") : "";
        string rawDes = r != null ? (r.des ?? "") : "";
        string desc = string.IsNullOrWhiteSpace(rawDes) ? name : rawDes.Trim();
        if (string.IsNullOrWhiteSpace(rawDes) && itemId == 2002)
        {
            desc = "开启后获得已解锁角色的碎片。";
        }
        if (this.nameText != null) this.nameText.text = num != 0 ? $"{name}*{num}" : name;
        if (this.descText != null) this.descText.text = desc;
        int quality = 0;
        if (ShopMgr.Instance != null) quality = ShopMgr.Instance.GetItemQuality(itemId);
        else if (r != null) quality = r.rarity;
        ItemNodeView.ApplyRarityNodeVisibility(this.rarityNodes, quality);
        if (this.itemNode != null) this.itemNode.SetItem(itemId, num, quality, looseGemUid);
        this.RefreshActionButtons(itemId, looseGemUid, onSocket != null);
    }

    private void RefreshActionButtons(int itemId, int looseGemUid, bool hasSocketAction)
    {
        bool showDecompose = !hasSocketAction
            && GemMgr.Instance != null
            && GemMgr.Instance.IsGem(itemId)
            && looseGemUid > 0
            && GemMgr.Instance.IsLooseGemUid(looseGemUid)
            && GemMgr.Instance.CanDecomposeLooseGem(looseGemUid);
        if (this.decomposeButton != null)
        {
            this.decomposeButton.gameObject.SetActive(showDecompose);
        }

        if (this.socketButton != null)
        {
            this.socketButton.gameObject.SetActive(hasSocketAction);
        }
    }

    private void OnClickDecompose()
    {
        if (GemMgr.Instance == null || PropMgr.Instance == null) return;
        int uid = this.contextLooseGemUid;
        if (uid <= 0 || !GemMgr.Instance.CanDecomposeLooseGem(uid))
        {
            PromptMgr.Instance.ShowRollPrompt("无法分解所选宝石");
            return;
        }
        int typeId = GemMgr.Instance.GetGemTypeId(uid);
        int est = GemWashView.GetDecomposeWashStonePreview(typeId);
        string doc = "将分解 1 颗宝石，预计获得洗练石 " + est + " 颗。是否继续？";
        PopupData popup = new PopupData();
        popup.tlile = "确认分解";
        popup.doc = doc;
        popup.okStr = "分解";
        popup.cancelStr = "取消";
        int snapUid = uid;
        popup.okHandler = () => this.PerformDecomposeAfterConfirm(snapUid);
        PopupView.ShowView(popup);
    }

    private void PerformDecomposeAfterConfirm(int uid)
    {
        if (GemMgr.Instance == null || PropMgr.Instance == null) return;
        if (!GemMgr.Instance.CanDecomposeLooseGem(uid))
        {
            PromptMgr.Instance.ShowRollPrompt("无法分解所选宝石");
            return;
        }
        int gain = GemMgr.Instance.DecomposeLooseGem(uid, GemWashView.WashStoneItemId);
        this.Hide();
        TryRefreshGemRelatedPanels();
        PopupData pd = new PopupData();
        pd.tlile = "恭喜获得";
        pd.doc = string.Empty;
        pd.gainItems = new List<PopupData.ItemStack> { new PopupData.ItemStack(GemWashView.WashStoneItemId, gain) };
        pd.okStr = "确定";
        PopupRewardView.ShowView(pd);
    }

    private static void TryRefreshGemRelatedPanels()
    {
        try
        {
            var panels = PanelMgr.Instance != null ? PanelMgr.Instance.GetPanelList() : null;
            if (panels == null) return;
            if (panels.TryGetValue(PanelId.Bag, out BasePanel bagP) && bagP != null && bagP.View is BagView bv)
            {
                bv.RefreshContent();
            }
            if (panels.TryGetValue(PanelId.GemWash, out BasePanel washP) && washP != null && washP.View is GemWashView wv)
            {
                wv.RefreshAfterExternalGemChange();
            }
        }
        catch
        {
        }
    }

    private void OnClickSocket()
    {
        Action handler = this.contextSocketHandler;
        this.Hide();
        handler?.Invoke();
    }

    public void Hide()
    {
        this.contextSocketHandler = null;
        this.gameObject.SetActive(false);
    }
}
