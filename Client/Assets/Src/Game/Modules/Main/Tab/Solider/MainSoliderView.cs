using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 英雄卡池以三列展示全部/已上阵/未解锁；候选编辑沿用独立 changeSoliderUI。
/// 浏览筛选只改变复用卡槽的显隐，不写候选、存档或战斗数据。
/// </summary>
public class MainSoliderView : BaseMainTabView
{
    private const int CandidateSoliderCapacity = 8;
    private static readonly int[] BattleFragmentUnlockTypes = { 1018, 1022, 1023 };
    // 与蓝紫卡组框源图的内边距一致。上下两组卡牌均保留原卡 Prefab，
    // 通过独立布局槽位定位、缩放展示层，避免 Grid 压缩卡牌根节点。
    // 卡牌子节点采用固定像素构图；Grid 负责四列定位，缩放负责让完整卡面落入安全区。
    // 原卡根为 272 x 414。0.56 缩放后可见高约 232 < 245 的 cell 高：
    // 上组两行完整落在编辑队伍按钮之上，下组首行不再因超出 cell 被遮罩裁切。
    private const float SelectedCardScale = 0.56f;
    private const float CollectionCardScale = .91f;
    private sealed class HeroShellSnapshot
    {
        public Image image;
        public Sprite sprite;
        public Material material;
        public Color color;
        public Image.Type type;
    }
    private readonly List<HeroShellSnapshot> heroShellSnapshots = new List<HeroShellSnapshot>();
    private enum CollectionFilter { All, Selected, Locked }
    private CollectionFilter collectionFilter = CollectionFilter.All;
    private Button[] collectionFilterButtons;
    private Sprite collectionFilterNormal;
    private Sprite collectionFilterSelected;

    // 列表首行与卡组框底边保留固定呼吸间距，Content 初始位置不贴顶。
    private const int UnselectedTopPadding = 32;
    private SoliderCenterData data;
    private Dictionary<int, MainSoliderItemData> itemDatas;
    private Dictionary<int, MainSoliderItem> itemUnlocks;
    private List<MainSoliderItem> items;
    private List<MainSoliderItem> selectedItems;
    // Grid 只能控制槽位，不能直接控制卡牌根节点。否则会把原生 272 x 414
    // 的 Button Rect 压到 cellSize，再缩放导致点击范围小于可见卡面。
    private List<GameObject> selectedItemSlots;
    private List<GameObject> itemSlots;
    private Transform itemsRoot;
    private Transform selectedItemsRoot;
    private GameObject itemTemplate;
    private MainUnlockSolider unlockSolider;

    public override void Init()
    {
        base.Init();
        this.data = SoliderMgr.Instance.data;
        this.itemUnlocks = new Dictionary<int, MainSoliderItem>();
        this.InitItems();
        this.InitItemData();
        this.RemoveLegacyDeckSections();
        this.AlignCollectionToToolbar();
        this.InitMask();
        this.BindEditDeckButton();
        this.BindCollectionFilters();
        this.ConfigureCollectionBackplate();
    }

    /// <summary>“编辑队伍”按钮：打开 changeSoliderUI 编辑候选阵容。</summary>
    private void BindEditDeckButton()
    {
        Button editBtn = this.transform.Find("Bg/SelectedDeckFrame/xiny_btn2")?.GetComponent<Button>();
        if (editBtn == null) return;
        editBtn.onClick.RemoveListener(PanelOpen.ChangeSolider);
        editBtn.onClick.AddListener(PanelOpen.ChangeSolider);
    }

    private void BindCollectionFilters()
    {
        string[] names = { "All", "Selected", "Locked" };
        this.collectionFilterButtons = new Button[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Transform node = this.transform.Find("CollectionFilters/" + names[i]);
            Button button = node != null ? node.GetComponent<Button>() : null;
            this.collectionFilterButtons[i] = button;
            if (button == null) continue;
            CollectionFilter filter = (CollectionFilter)i;
            button.onClick.AddListener(() => this.SetCollectionFilter(filter));
        }
        if (this.collectionFilterButtons[0] != null)
            this.collectionFilterSelected = this.collectionFilterButtons[0].image.sprite;
        if (this.collectionFilterButtons[1] != null)
            this.collectionFilterNormal = this.collectionFilterButtons[1].image.sprite;
        this.RefreshFilterButtons();
    }

    private void SetCollectionFilter(CollectionFilter filter)
    {
        if (this.collectionFilter == filter) return;
        this.collectionFilter = filter;
        this.RefreshFilterButtons();
        this.ShowItems();
    }

    private void RefreshFilterButtons()
    {
        if (this.collectionFilterButtons == null) return;
        for (int i = 0; i < this.collectionFilterButtons.Length; i++)
        {
            Button button = this.collectionFilterButtons[i];
            if (button == null) continue;
            bool selected = i == (int)this.collectionFilter;
            button.image.sprite = selected ? this.collectionFilterSelected : this.collectionFilterNormal;
            TMPro.TMP_Text label = button.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (label != null) label.color = selected ? new Color(.10f, .15f, .20f, 1f) : Color.white;
        }
    }

    // This backing is local to the Hero list, beneath its existing masked viewport.
    private void ConfigureCollectionBackplate()
    {
        Transform box = this.transform.Find("SoliderBox");
        if (box == null) return;
        Transform existing = box.Find("CollectionBackplate");
        if (existing == null) return;
        GameObject panel = existing.gameObject;
        panel.layer = box.gameObject.layer;
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(box, false);
        rect.SetAsFirstSibling();
        panel.SetActive(true);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image image = panel.GetComponent<Image>();
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        image.color = Color.white;
        image.SetMaterialDirty();
#if UNITY_EDITOR
        Material boundMaterial = image.material;
        Shader boundShader = boundMaterial != null ? boundMaterial.shader : null;
        Texture flowTexture = boundMaterial != null && boundMaterial.HasProperty("_FlowTex")
            ? boundMaterial.GetTexture("_FlowTex") : null;
        Debug.Log($"[HeroBackdrop] material={boundMaterial?.name}, shader={boundShader?.name}, supported={boundShader != null && boundShader.isSupported}, flow={flowTexture?.name}, rect={rect.rect.size}, active={panel.activeInHierarchy}, alpha={image.color.a}, timeScale={Time.timeScale}, time={Time.time}, unscaledTime={Time.unscaledTime}");
#endif

    }

    // Six exact shared Images only; never recolor characters, icons, labels or another tab.
    private void ApplyHeroShellPalette()
    {
        if (this.heroShellSnapshots.Count != 0) return;
        MainView main = this.GetComponentInParent<MainView>();
        if (main == null) return;
        this.SkinHeroShellImage(main.transform, "top/ScoreBox/bg", "HeroShellScore", Image.Type.Sliced, null);
        this.SkinHeroShellImage(main.transform, "top/MoneyBox/Gold/bg", "HeroShellBar", Image.Type.Sliced, null);
        this.SkinHeroShellImage(main.transform, "top/AdTicketBox/Gold/bg", "HeroShellBar", Image.Type.Sliced, null);
        this.SkinHeroShellImage(main.transform, "top/MoneyBox/Gold/add", "HeroShellAdd", Image.Type.Simple, null);
    }

    private void SkinHeroShellImage(Transform root, string path, string spriteName, Image.Type type, Material material)
    {
        Transform node = root.Find(path);
        Image image = node != null ? node.GetComponent<Image>() : null;
        if (image == null) return;
        Sprite skin = spriteName != null ? Resources.Load<Sprite>("GUI/ElevatedHero/" + spriteName) : null;
        if (spriteName != null && skin == null) return;
        this.heroShellSnapshots.Add(new HeroShellSnapshot
            { image = image, sprite = image.sprite, material = image.material, color = image.color, type = image.type });
        if (skin != null) { image.sprite = skin; image.type = type; }
        if (material != null) image.material = material;
        image.color = new Color(1f, 1f, 1f, image.color.a);
    }

    private void RestoreHeroShellPalette()
    {
        foreach (HeroShellSnapshot state in this.heroShellSnapshots)
        {
            if (state.image == null) continue;
            state.image.sprite = state.sprite;
            state.image.material = state.material;
            state.image.color = state.color;
            state.image.type = state.type;
        }
        this.heroShellSnapshots.Clear();
    }

    private void OnDisable() => this.RestoreHeroShellPalette();
    private void OnDestroy() => this.RestoreHeroShellPalette();

    private void InitItems()
    {
        this.items = new List<MainSoliderItem>();
        this.selectedItems = new List<MainSoliderItem>();
        this.selectedItemSlots = new List<GameObject>();
        this.itemSlots = new List<GameObject>();
        this.itemsRoot = this.transform.Find("SoliderBox/Viewport/Content");
        this.selectedItemsRoot = this.FindSelectedDeckContent();
        MainSoliderItem[] sItems = this.itemsRoot != null
            ? this.itemsRoot.Cast<Transform>().Where(x => x != this.selectedItemsRoot)
                .Select(x => x.GetComponent<MainSoliderItem>()).Where(x => x != null).ToArray()
            : this.transform.Find("SoliderBox").GetComponentsInChildren<MainSoliderItem>(true);

        if (this.itemTemplate == null && sItems.Length > 0 && sItems[0] != null)
        {
            Transform parent = this.itemsRoot != null ? this.itemsRoot : sItems[0].transform.parent;
            this.itemTemplate = GameObject.Instantiate(sItems[0].gameObject, parent, false);
            this.itemTemplate.name = "MainSoliderItemUI_Template";
            this.itemTemplate.SetActive(false);
        }

        for (int i = 0; i < sItems.Length; i++)
        {
            sItems[i].Init();
            this.CreateUnselectedItemSlot(sItems[i]);
            this.items.Add(sItems[i]);
            this.BindItemClick(sItems[i]);
        }

        this.ConfigureDeckLayout();
        if (this.selectedItemsRoot != null) this.selectedItemsRoot.gameObject.SetActive(false);
    }

    private void EnsureItemCount(int need)
    {
        if (need <= 0 || this.items == null) return;
        while (this.items.Count < need)
        {
            MainSoliderItem newItem = null;
            if (this.itemTemplate != null)
            {
                Transform parent = this.itemsRoot != null ? this.itemsRoot : this.itemTemplate.transform.parent;
                GameObject go = GameObject.Instantiate(this.itemTemplate, parent, false);
                go.name = $"MainSoliderItemUI (Auto{this.items.Count + 1})";
                newItem = go.GetComponent<MainSoliderItem>();
            }
            else
            {
                string url = UIMgr.URL_UI + "Main/Unit/MainSoliderItemUI";
                Transform parent = this.itemsRoot != null ? this.itemsRoot : this.transform.Find("SoliderBox");
                if (parent == null) break;
                newItem = UIMgr.Instance.AddPrefab<MainSoliderItem>(url, parent.gameObject);
            }

            if (newItem == null) break;
            newItem.Init();
            this.CreateUnselectedItemSlot(newItem);
            this.items.Add(newItem);
            this.BindItemClick(newItem);
        }
    }

    /// <summary>
    /// 下方列表以三列展示，和上方八卡组使用独立显示缩放。Grid 只排列槽位，卡牌根节点保持
    /// 272 x 414 的原始 RectTransform，再以 CollectionCardScale 缩放，防止三列时
    /// 直接压缩卡牌、Spine 与点击区域。
    /// </summary>
    private void CreateUnselectedItemSlot(MainSoliderItem item)
    {
        if (item == null || this.itemsRoot == null || this.itemSlots == null) return;
        if (item.transform.parent != this.itemsRoot) return;

        int siblingIndex = item.transform.GetSiblingIndex();
        GameObject slot = new GameObject($"UnselectedDeckSlot ({this.itemSlots.Count + 1})", typeof(RectTransform), typeof(LayoutElement));
        slot.layer = this.itemsRoot.gameObject.layer;
        RectTransform slotRect = slot.GetComponent<RectTransform>();
        slotRect.SetParent(this.itemsRoot, false);
        slotRect.SetSiblingIndex(siblingIndex);

        RectTransform itemRect = item.transform as RectTransform;
        item.transform.SetParent(slot.transform, false);
        if (itemRect != null)
        {
            itemRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.anchoredPosition = Vector2.zero;
            itemRect.sizeDelta = new Vector2(320f, 420f);
        }
        item.transform.localScale = Vector3.one * CollectionCardScale;
        item.ConfigureFullCardPresentation();
        this.itemSlots.Add(slot);
    }

    private void EnsureSelectedItemCount(int need)
    {
        if (this.selectedItemsRoot == null || this.itemTemplate == null) return;
        while (this.selectedItems.Count < need)
        {
            GameObject slot = new GameObject($"SelectedDeckSlot ({this.selectedItemSlots.Count + 1})", typeof(RectTransform), typeof(LayoutElement));
            slot.layer = this.selectedItemsRoot.gameObject.layer;
            RectTransform slotRect = slot.GetComponent<RectTransform>();
            slotRect.SetParent(this.selectedItemsRoot, false);
            slotRect.anchorMin = new Vector2(0.5f, 0.5f);
            slotRect.anchorMax = new Vector2(0.5f, 0.5f);
            slotRect.pivot = new Vector2(0.5f, 0.5f);

            // 让卡牌根保留原生 RectTransform；缩放后的 Button 与可见卡面等大。
            GameObject go = GameObject.Instantiate(this.itemTemplate, slot.transform, false);
            go.name = $"SelectedDeckItem ({this.selectedItems.Count + 1})";
            MainSoliderItem item = go.GetComponent<MainSoliderItem>();
            if (item == null)
            {
                GameObject.Destroy(go);
                GameObject.Destroy(slot);
                break;
            }
            RectTransform itemRect = item.transform as RectTransform;
            itemRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.anchoredPosition = Vector2.zero;
            itemRect.sizeDelta = new Vector2(272f, 414f);
            item.transform.localScale = Vector3.one * SelectedCardScale;
            item.Init();
            item.SetSelectedDeckSlotInputMode(true);
            SelectedDeckSlotInput slotInput = go.AddComponent<SelectedDeckSlotInput>();
            slotInput.Bind(item, slotRect);
            this.selectedItems.Add(item);
            this.selectedItemSlots.Add(slot);
            this.BindItemClick(item);
        }
    }

    private void ConfigureDeckLayout()
    {
        if (this.itemsRoot == null) return;
        GridLayoutGroup unselectedGrid = this.itemsRoot.GetComponent<GridLayoutGroup>();
        if (unselectedGrid != null)
        {
            // 下方列表与上方卡组已经分离，首行直接从 ScrollRect 顶部开始。
            unselectedGrid.padding.top = UnselectedTopPadding;
            unselectedGrid.padding.left = 0;
            unselectedGrid.padding.right = 0;
            unselectedGrid.padding.bottom = 64;
            unselectedGrid.cellSize = new Vector2(291.2f, 382.2f);
            unselectedGrid.spacing = new Vector2(48f, 48f);
            unselectedGrid.childAlignment = TextAnchor.UpperCenter;
            unselectedGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            unselectedGrid.constraintCount = 3;
        }
        if (this.selectedItemsRoot == null) return;
        GridLayoutGroup selectedGrid = this.selectedItemsRoot.GetComponent<GridLayoutGroup>();
        if (selectedGrid == null) return;
        // 卡组避开编辑队伍按钮（按钮顶边在框中心下方约 196.8）：
        // 0.56 缩放卡面高约 231.8，cell 高 235、padding.top 30、行距 2 时，
        // 卡顶距框顶约 20，第二行卡底落在框中心上方约 165，与按钮净空约 32。
        selectedGrid.padding.left = 0;
        selectedGrid.padding.right = 0;
        selectedGrid.padding.top = 30;
        selectedGrid.padding.bottom = 0;
        selectedGrid.cellSize = new Vector2(170f, 235f);
        // 0.56 缩放后卡面宽约 152；列距 36（中心距 206）保持四列
        // 在蓝紫框内紧凑排布，可视间隔约 54。
        selectedGrid.spacing = new Vector2(36f, 2f);
        selectedGrid.childAlignment = TextAnchor.UpperCenter;
        selectedGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        selectedGrid.constraintCount = 4;
    }

    private void BindItemClick(MainSoliderItem item)
    {
        if (item == null) return;
        item.ClickItem -= this.OnClickItem;
        item.ClickItem += this.OnClickItem;
    }

    private void RemoveLegacyDeckSections()
    {
        if (this.itemsRoot == null) return;
        this.RemoveChildIfPresent("SelectedDeckPanel");
        this.RemoveChildIfPresent("UnselectedDeckMarker");
        this.RemoveChildIfPresent("SelectedDeckHelpButton");
    }

    private void RemoveChildIfPresent(string childName)
    {
        Transform child = this.itemsRoot.Find(childName);
        if (child != null) GameObject.Destroy(child.gameObject);
    }

    private void InitMask()
    {
        Transform box = this.transform.Find("SoliderBox");
        SpriteMask mask = box.GetComponentInChildren<SpriteMask>();
        float currH = box.GetComponent<RectTransform>().rect.height;
        float oldH = 1180;
        float bl = currH / oldH;
        Vector3 scale = mask.transform.localScale;
        scale.y *= bl;
        mask.transform.localScale = scale;
    }

    private void AlignCollectionToToolbar()
    {
        RectTransform boxRect = this.transform.Find("SoliderBox") as RectTransform;
        RectTransform filterRect = this.transform.Find("CollectionFilters") as RectTransform;
        RectTransform frameRect = filterRect != null ? filterRect
            : this.transform.Find("Bg/SelectedDeckFrame") as RectTransform;
        if (boxRect == null || frameRect == null) return;

        RectTransform parentRect = boxRect.parent as RectTransform;
        if (parentRect == null) return;

        Canvas.ForceUpdateCanvases();

        Vector3[] corners = new Vector3[4];
        frameRect.GetWorldCorners(corners);
        float frameBottomY = parentRect.InverseTransformPoint(corners[0]).y;
        float parentTopY = parentRect.rect.yMax;

        Vector2 offsetMax = boxRect.offsetMax;
        offsetMax.y = frameBottomY - parentTopY - (filterRect != null ? 24f : 0f);
        boxRect.offsetMax = offsetMax;

        // 列表顶边已对齐卡组框底边，卡组内容保持 Prefab 调好的锚点位置即可，
        // 无需再叠加旧架构遗留的强制位移。
    }

    private Transform FindSelectedDeckContent()
    {
        return this.transform.Find("Bg/SelectedDeckFrame/SelectedDeckContent")
            ?? this.transform.Find("Bg/SelectedDeckContent")
            ?? this.transform.Find("SoliderBox/Viewport/Content/SelectedDeckContent")
            ?? this.transform.Find("SoliderBox/SelectedDeckContent");
    }

    private void InitItemData() => this.itemDatas = this.data.itemDatas;

    public override void Show()
    {
        base.Show();
        this.ApplyHeroShellPalette();
        this.ConfigureCollectionBackplate();
        this.collectionFilter = CollectionFilter.All;
        this.RefreshFilterButtons();
        this.ShowItems();
        SoliderMgr.Instance.UpSolider += this.OnUpSolider;
        SoliderMgr.Instance.ShowUnlockSolider += this.OnShowUnlockSolider;
        GuideMgr.Instance.ChangeGuide += this.OnChangeGuide;
        SoliderMgr.Instance.ChangeSoliderByRef += this.OnChangeSoliderByRef;
        SoliderMgr.Instance.ChangeRed += this.OnChangeSoliderRed;
        SoliderMgr.Instance.ShowSoliderInfo += this.OnShowSoliderInfo;
        PlayerMgr.Instance.ChangeMoney += this.OnChangeRed;

        // Resolve/scroll a target only when the existing guide is eligible to start.
        if (GuideMgr.Instance.IsGuideById(EGuideId.ID_20002)
            || GuideMgr.Instance.IsGuideById(EGuideId.ID_20005))
        {
            MainSoliderItem guidePrimary = this.GetGuideItem(3);
            if (guidePrimary != null
                && !GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20002, guidePrimary.gameObject)
                && GuideMgr.Instance.IsGuideById(EGuideId.ID_20005))
            {
                MainSoliderItem guideFallback = this.GetGuideItem(2);
                if (guideFallback != null)
                    GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20005, guideFallback.gameObject);
            }
        }
        this.OnChangeSoliderRed();
    }

    public override void Hide()
    {
        this.RestoreHeroShellPalette();
        base.Hide();
        SoliderInfoOverlay.HideIfOpen();
        SoliderMgr.Instance.ChangeSoliderByRef -= this.OnChangeSoliderByRef;
        SoliderMgr.Instance.UpSolider -= this.OnUpSolider;
        SoliderMgr.Instance.ShowUnlockSolider -= this.OnShowUnlockSolider;
        GuideMgr.Instance.ChangeGuide -= this.OnChangeGuide;
        SoliderMgr.Instance.ChangeRed -= this.OnChangeSoliderRed;
        PlayerMgr.Instance.ChangeMoney -= this.OnChangeRed;
        SoliderMgr.Instance.ShowSoliderInfo -= this.OnShowSoliderInfo;
    }

    private async void OnShowUnlockSolider(List<SoliderRef> list)
    {
        if (this.unlockSolider == null)
        {
            string url = UIMgr.URL_UI + "Main/Unit/MainUnlockSoliderUI";
            this.unlockSolider = await UIMgr.Instance.AddPrefabAsync<MainUnlockSolider>(url, GameUI.Instance.ui);
        }
        if (this.unlockSolider != null) this.unlockSolider.Show(list);
    }

    private void RefreshCollectionCount()
    {
        TMPro.TMP_Text count = this.transform.Find("CollectedCount/Text")?.GetComponent<TMPro.TMP_Text>();
        if (count == null || this.itemDatas == null) return;
        int total = this.itemDatas.Values.Count(x => x != null);
        int unlocked = this.itemDatas.Values.Count(x => x != null && x.IsUnlock());
        count.text = "已收集 " + unlocked + "/" + total;
    }

    private void ShowItems()
    {
        this.RefreshCollectionCount();
        this.itemUnlocks.Clear();
        List<int> candidates = SoliderMgr.Instance.GetCandidateSoliderTypes();
        List<MainSoliderItemData> all = this.itemDatas.Values.Where(x => x != null
            && (this.collectionFilter == CollectionFilter.All
                || this.collectionFilter == CollectionFilter.Selected && candidates.Contains(x.type)
                || this.collectionFilter == CollectionFilter.Locked && !x.IsUnlock())).ToList();
        Dictionary<int, int> rankUnlockLevels = BuildRankUnlockLevelByFragmentId(
            RefMgr.Instance != null ? RefMgr.Instance.GetLevelRefs().Values : null);
        SortRemainingItemsForHeroPage(all, rankUnlockLevels);
        this.EnsureItemCount(all.Count);
        for (int i = 0; i < this.items.Count; i++)
        {
            MainSoliderItem item = this.items[i];
            if (item == null) continue;
            if (i < all.Count)
            {
                if (i < this.itemSlots.Count) this.itemSlots[i].SetActive(true);
                item.SetSelectedDeckSlotInputMode(false);
                item.Show(all[i]);
                item.OnChangeRed();
                this.itemUnlocks[all[i].type] = item;
            }
            else
            {
                item.Hide();
                if (i < this.itemSlots.Count) this.itemSlots[i].SetActive(false);
            }
        }
        Canvas.ForceUpdateCanvases();
        if (this.itemsRoot is RectTransform rect) LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        ScrollRect scrollRect = this.transform.Find("SoliderBox")?.GetComponent<ScrollRect>();
        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.velocity = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public static Dictionary<int, int> BuildRankUnlockLevelByFragmentId(IEnumerable<LevelRef> levelRefs)
    {
        Dictionary<int, int> result = new Dictionary<int, int>();
        if (levelRefs == null) return result;
        foreach (LevelRef levelRef in levelRefs)
        {
            if (levelRef == null || levelRef.unlockFragmentId <= 0) continue;
            if (!result.TryGetValue(levelRef.unlockFragmentId, out int level) || levelRef.level < level)
            {
                result[levelRef.unlockFragmentId] = levelRef.level;
            }
        }
        return result;
    }

    public static void SortRemainingItemsForHeroPage(
        List<MainSoliderItemData> items,
        IDictionary<int, int> rankUnlockLevels)
    {
        if (items == null) return;
        items.Sort((a, b) =>
        {
            // 下方候选列表优先展示已解锁卡牌，方便玩家查看。
            bool aUnlocked = a != null && a.currRef != null && a.IsUnlock();
            bool bUnlocked = b != null && b.currRef != null && b.IsUnlock();
            if (aUnlocked != bUnlocked) return aUnlocked ? -1 : 1;

            int aSpecial = System.Array.IndexOf(BattleFragmentUnlockTypes, a.type);
            int bSpecial = System.Array.IndexOf(BattleFragmentUnlockTypes, b.type);
            if (aSpecial >= 0 || bSpecial >= 0)
            {
                if (aSpecial < 0) return 1;
                if (bSpecial < 0) return -1;
                return aSpecial.CompareTo(bSpecial);
            }

            int aLevel = 0;
            int bLevel = 0;
            bool aRanked = rankUnlockLevels != null && rankUnlockLevels.TryGetValue(a.itemId, out aLevel);
            bool bRanked = rankUnlockLevels != null && rankUnlockLevels.TryGetValue(b.itemId, out bLevel);
            if (aRanked || bRanked)
            {
                if (!aRanked) return 1;
                if (!bRanked) return -1;
                int levelOrder = aLevel.CompareTo(bLevel);
                if (levelOrder != 0) return levelOrder;
            }

            int aOrder = a.currRef != null ? a.currRef.order : int.MinValue;
            int bOrder = b.currRef != null ? b.currRef.order : int.MinValue;
            int order = bOrder.CompareTo(aOrder);
            return order != 0 ? order : a.type.CompareTo(b.type);
        });
    }

    private void OnClickItem(MainSoliderItem item)
    {
        if (item == null || item.itemData == null) return;
        SoliderMgr.Instance.OnShowSoliderInfo(item.itemData);
    }

    private void OnUpSolider(MainSoliderItemData item)
    {
        this.RefreshCollectionCount();
        if (this.collectionFilter != CollectionFilter.All)
        {
            this.ShowItems();
            return;
        }
        if (item != null && this.itemUnlocks.TryGetValue(item.type, out MainSoliderItem itemView) && itemView != null)
        {
            itemView.InitData();
        }
        this.OnChangeMoney();
    }

    private void OnShowSoliderInfo(MainSoliderItemData item) => SoliderInfoOverlay.Show(item);
    private void OnChangeSoliderByRef(SoliderRef soliderRef)
    {
        this.ShowItems();
    }

    private void OnChangeMoney()
    {
        foreach (MainSoliderItem item in this.itemUnlocks.Values)
        {
            if (item != null) item.OnChangeMoney();
        }
    }

    private void OnChangeSoliderRed()
    {
        foreach (MainSoliderItem item in this.itemUnlocks.Values)
        {
            if (item != null)
            {
                item.OnChangeRed();
                item.OnChangeUpgrade();
            }
        }
    }

    private void OnChangeRed() => this.OnChangeSoliderRed();

    private void OnChangeGuide(EGuideId id)
    {
        if (id == EGuideId.ID_20005)
        {
            TimeManager.Instance.Once(0.2f, () =>
            {
                if (!GuideMgr.Instance.IsGuideById(id)) return;
                MainSoliderItem guideItem = this.GetGuideItem(2);
                if (guideItem != null)
                {
                    GuideMgr.Instance.OnStartGuideById(id, guideItem.gameObject);
                }
            });
        }
    }

    private MainSoliderItem GetGuideItem(int index)
    {
        this.SetCollectionFilter(CollectionFilter.All);
        List<int> candidates = SoliderMgr.Instance.GetCandidateSoliderTypes();
        if (index >= 0 && index < candidates.Count && this.itemUnlocks != null
            && this.itemUnlocks.TryGetValue(candidates[index], out MainSoliderItem candidate))
        {
            this.EnsureGuideItemVisible(candidate);
            return candidate;
        }
        if (this.items != null && index >= 0 && index < this.items.Count)
        {
            MainSoliderItem fallback = this.items[index];
            this.EnsureGuideItemVisible(fallback);
            return fallback;
        }
        return null;
    }
    // Move only the existing ScrollRect when the actual card root is outside its mask.
    // Do not measure child world-model Rects: legacy Body has a deliberately huge200x scale.
    private void EnsureGuideItemVisible(MainSoliderItem item)
    {
        if (item == null || !item.gameObject.activeInHierarchy) return;
        ScrollRect scroll = this.transform.Find("SoliderBox")?.GetComponent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        RectTransform card = item.transform as RectTransform;
        if (card == null) return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
        float range = scroll.content.rect.height - scroll.viewport.rect.height;
        if (range <= 0f) return;
        Vector3[] corners = new Vector3[4];
        card.GetWorldCorners(corners);
        Bounds bounds = new Bounds(scroll.viewport.InverseTransformPoint(corners[0]), Vector3.zero);
        for (int i = 1; i < corners.Length; i++)
            bounds.Encapsulate(scroll.viewport.InverseTransformPoint(corners[i]));
        Rect view = scroll.viewport.rect;
        float move = bounds.min.y < view.yMin ? view.yMin - bounds.min.y
            : bounds.max.y > view.yMax ? view.yMax - bounds.max.y : 0f;
        if (Mathf.Abs(move) < .01f) return;
        scroll.StopMovement();
        scroll.velocity = Vector2.zero;
        scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - move / range);
    }

}
