using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 编辑队伍界面（changeSoliderUI）。
/// 上方八张候选卡 + 下方全部已解锁兵种；点击下方卡替换当前选中槽位的候选卡。
/// 编辑全程写入 SoliderMgr 工作副本：btn_back 丢弃，btn_sure 提交存档。
/// </summary>
public class ChangeSoliderView : BaseView
{
    private const int CandidateSoliderCapacity = 8;
    // 与 MainSoliderView 保持一致：0.56 缩放 + 170x235 槽位。
    private const float SelectedCardScale = 0.56f;
    private const int UnselectedTopPadding = 14;

    private Dictionary<int, MainSoliderItemData> itemDatas;
    private readonly List<MainSoliderItem> deckItems = new List<MainSoliderItem>();
    private readonly List<MainSoliderItem> poolItems = new List<MainSoliderItem>();

    private Transform deckRoot;
    private Transform poolRoot;
    private GameObject itemTemplate;
    private Button sureBtn;
    private Button backBtn;

    // 当前替换目标槽位（-1 = 未选）。再次点击同槽取消选择。
    private int selectedSlotIndex = -1;
    // 当前选中的下方列表卡（null = 未选）。点击自己取消。
    private MainSoliderItem selectedPoolItem;

    // 交换动画参数
    private const float SwapJumpDuration = 0.38f;
    // 弧线只是"跳跃感"点缀：按两点距离取比例、封顶 60px。
    // 固定大弧会把屏幕上部的卡顶出屏（表现为"飞出屏幕再垂直落回"）。
    private const float SwapArcRatio = 0.15f;
    private const float SwapArcMax = 60f;
    // 拖尾残影：每隔 TrailInterval 在轨迹上留一张淡出残影
    private const float TrailInterval = 0.05f;
    private const float TrailFadeDuration = 0.35f;
    private const float TrailStartAlpha = 0.38f;
    // 落地压扁回弹
    private const float SquashAmount = 0.22f;
    private const float SquashDuration = 0.16f;
    private const float SelectedPulseScale = 1.12f;
    private Coroutine swapCoroutine;
    private readonly Dictionary<MainSoliderItem, Vector3> restScales = new Dictionary<MainSoliderItem, Vector3>();

    public override void Init()
    {
        base.Init();
        // 关键：本 Prefab 复制自英雄页但所有节点停留在 Layer 0(Default)，
        // 而 UI 相机 cullingMask 只渲染 UI 层——不修正则整界面被相机剔除：
        // 节点在、raycast 正常、唯独不渲染（"看得见节点树看不见画面"）。
        int uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer >= 0 && this.gameObject.layer != uiLayer)
        {
            this.SetLayerRecursive(this.gameObject, uiLayer);
        }
        this.itemDatas = SoliderMgr.Instance.data.itemDatas;
        this.deckRoot = this.transform.Find("Bg/SelectedDeckFrame/SelectedDeckContent");
        this.poolRoot = this.transform.Find("SoliderBox/Viewport/Content");
        this.BindButtons();
        this.InitSoliderInfoCard();
        this.CollectTemplate();
        this.ConfigureLayout();
        this.BuildDeckSlots();
    }

    // ---------------- 内置兵种详情卡（长按弹出） ----------------

    private soliderInfo infoCard;
    private GameObject infoCloseBlocker;

    /// <summary>初始化 prefab 内置的 soliderInfo 详情卡与全屏关闭遮罩。</summary>
    private void InitSoliderInfoCard()
    {
        Transform infoT = this.transform.Find("soliderInfo");
        if (infoT != null)
        {
            this.infoCard = infoT.GetComponent<soliderInfo>() ?? infoT.gameObject.AddComponent<soliderInfo>();
            infoT.gameObject.SetActive(false);
            // 预热宝石槽/词缀行 prefab（Addressables 异步），消除首次长按的加载延迟
            soliderInfo.PreloadSectionPrefabs();
        }

        // 全屏透明遮罩：详情显示时挡住下层交互，点击即关闭
        GameObject blockerObj = new GameObject("InfoCloseBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        blockerObj.layer = this.gameObject.layer;
        RectTransform blockerRect = blockerObj.GetComponent<RectTransform>();
        blockerRect.SetParent(this.transform, false);
        blockerRect.anchorMin = Vector2.zero;
        blockerRect.anchorMax = Vector2.one;
        blockerRect.offsetMin = Vector2.zero;
        blockerRect.offsetMax = Vector2.zero;
        Image blockerImage = blockerObj.GetComponent<Image>();
        blockerImage.color = new Color(0f, 0f, 0f, 0f);
        blockerImage.raycastTarget = true;
        blockerObj.AddComponent<InfoCloseBlockerInput>().Bind(this);
        blockerObj.SetActive(false);
        this.infoCloseBlocker = blockerObj;
    }

    /// <summary>长按回调：显示内置详情卡 + 关闭遮罩（就近显示在 anchor 卡旁）。</summary>
    public void ShowSoliderInfoCard(MainSoliderItemData data, Transform anchor = null)
    {
        if (this.infoCard == null || data == null) return;
        this.infoCloseBlocker.SetActive(true);
        this.infoCloseBlocker.transform.SetAsLastSibling();   // 遮罩在详情之下
        this.infoCard.ShowInfo(data, anchor);                 // ShowInfo 内部会 SetAsLastSibling 到最上
    }

    /// <summary>点击遮罩（详情外任意区域）关闭详情。</summary>
    public void HideSoliderInfoCard()
    {
        if (this.infoCard != null) this.infoCard.HideInfo();
        if (this.infoCloseBlocker != null) this.infoCloseBlocker.SetActive(false);
    }

    private void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
        {
            this.SetLayerRecursive(t.GetChild(i).gameObject, layer);
        }
    }

    public override void Show()
    {
        base.Show();
        // 打开即进入编辑态：快照候选池，此后所有替换只写副本。
        SoliderMgr.Instance.BeginCandidateSoliderEdit();
        this.selectedSlotIndex = -1;
        this.selectedPoolItem = null;
        this.swapCoroutine = null;
        // 几何校准放在 Show：本界面 Prefab 在打开当帧才实例化，
        // Init 时 Canvas 尚未应用到本根节点，提前读 rect/WorldCorners 会拿到
        // 未稳定的值（英雄页 Init 时画布已渲染多帧，无此问题）。
        this.AlignSoliderBoxToSelectedDeckFrame();
        this.InitMask();
        this.ShowItems();
    }

    /// <summary>
    /// 本界面根节点是全拉伸锚点（与 MainSoliderUI 同构）。BaseView.setZise 的
    /// “中心锚点 + sizeDelta=父尺寸”约定会让拉伸根实际尺寸变成两倍屏幕，
    /// 这里改为重置拉伸铺满。
    /// </summary>
    protected override void setZise()
    {
        RectTransform rect = this.GetComponent<RectTransform>();
        if (rect == null) return;
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public override void Hide()
    {
        base.Hide();
        // 收起详情卡，避免界面重开时残留
        this.HideSoliderInfoCard();
        // 兜底：View 被外部隐藏（非按钮路径）时同样要退出编辑态。
        // EndCandidateSoliderEdit(false) 对已结束的编辑是幂等的。
        SoliderMgr.Instance.EndCandidateSoliderEdit(false);
    }

    private void BindButtons()
    {
        Transform bottom = this.transform.Find("bottom");
        if (bottom == null) return;
        this.backBtn = this.ResolveButton(bottom.Find("btn_back"));
        this.sureBtn = this.ResolveButton(bottom.Find("btn_sure"));
        if (this.backBtn != null)
        {
            this.backBtn.onClick.RemoveListener(this.OnBack);
            this.backBtn.onClick.AddListener(this.OnBack);
        }
        if (this.sureBtn != null)
        {
            this.sureBtn.onClick.RemoveListener(this.OnSure);
            this.sureBtn.onClick.AddListener(this.OnSure);
        }
    }

    /// <summary>prefab 中 btn_back 未挂 Button 组件，这里统一兜底补挂。</summary>
    private Button ResolveButton(Transform t)
    {
        if (t == null) return null;
        Button btn = t.GetComponent<Button>();
        if (btn == null)
        {
            btn = t.gameObject.AddComponent<Button>();
            if (btn.targetGraphic == null)
            {
                btn.targetGraphic = t.GetComponent<Graphic>();
            }
        }
        return btn;
    }

    private void OnBack()
    {
        // 不保存：丢弃工作副本并关闭。
        SoliderMgr.Instance.EndCandidateSoliderEdit(false);
        PanelMgr.Instance.HidePanel(PanelId.ChangeSolider);
    }

    private void OnSure()
    {
        // 保存：把工作副本写入正式池与存档，广播刷新英雄页，再关闭。
        SoliderMgr.Instance.EndCandidateSoliderEdit(true);
        PanelMgr.Instance.HidePanel(PanelId.ChangeSolider);
    }

    private void CollectTemplate()
    {
        // Content 下预置的卡实例仅作模板来源；模板本身脱离布局，
        // 其余预置实例直接销毁，显示统一走运行时创建的槽位池。
        if (this.poolRoot == null) return;
        MainSoliderItem[] presets = this.poolRoot.Cast<Transform>()
            .Select(x => x.GetComponent<MainSoliderItem>())
            .Where(x => x != null).ToArray();
        if (presets.Length == 0) return;

        this.itemTemplate = presets[0].gameObject;
        this.itemTemplate.SetActive(false);
        this.itemTemplate.transform.SetParent(this.poolRoot.parent, false);
        for (int i = 1; i < presets.Length; i++)
        {
            GameObject.Destroy(presets[i].gameObject);
        }
    }

    private void ConfigureLayout()
    {
        // 编辑页 Prefab 异步加载后 Init+Show 同帧完成，uGUI 布局系统在这种时序下
        // 不会驱动运行时新建的槽位（实测 slot 停在 Content 正中心）。
        // 因此禁用 Grid/ContentSizeFitter，槽位位置与 Content 高度全部由
        // PositionSlot/SetContentSize 手动计算，布局 100% 确定性。
        this.DisableAutoLayout(this.deckRoot);
        this.DisableAutoLayout(this.poolRoot);
    }

    private void DisableAutoLayout(Transform root)
    {
        if (root == null) return;
        GridLayoutGroup grid = root.GetComponent<GridLayoutGroup>();
        if (grid != null) grid.enabled = false;
        ContentSizeFitter fitter = root.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
    }

    /// <summary>手动网格定位：槽位锚定 Content 顶边中点，按行列算偏移。</summary>
    private void PositionSlot(RectTransform slotRect, int index, int columns,
        float cellW, float cellH, float spacingX, float spacingY, float paddingTop)
    {
        int col = index % columns;
        int row = index / columns;
        float gridW = columns * cellW + (columns - 1) * spacingX;

        slotRect.anchorMin = slotRect.anchorMax = new Vector2(0.5f, 1f);
        slotRect.pivot = new Vector2(0.5f, 1f);
        slotRect.anchoredPosition = new Vector2(
            -gridW / 2f + cellW / 2f + col * (cellW + spacingX),
            -(paddingTop + row * (cellH + spacingY)));
        slotRect.sizeDelta = new Vector2(cellW, cellH);
    }

    /// <summary>按行数手动撑开池 Content 高度，供 ScrollRect 正确滚动。</summary>
    private void SetPoolContentSize(int count)
    {
        if (!(this.poolRoot is RectTransform contentRect)) return;
        int rows = (count + 3) / 4;
        float height = UnselectedTopPadding + rows * 245f + Mathf.Max(0, rows - 1) * 28f + UnselectedTopPadding;
        contentRect.sizeDelta = new Vector2(0f, height);
    }

    private void BuildDeckSlots()
    {
        if (this.deckRoot == null || this.itemTemplate == null) return;
        for (int i = 0; i < CandidateSoliderCapacity; i++)
        {
            GameObject slot = new GameObject($"DeckSlot ({i + 1})", typeof(RectTransform), typeof(LayoutElement));
            slot.layer = this.deckRoot.gameObject.layer;
            RectTransform slotRect = slot.GetComponent<RectTransform>();
            slotRect.SetParent(this.deckRoot, false);
            // 卡组：cell 170x235、列距 36、行距 2、顶部内边距 120（累计下移 90）。
            this.PositionSlot(slotRect, i, 4, 170f, 235f, 36f, 2f, 120f);

            GameObject go = GameObject.Instantiate(this.itemTemplate, slot.transform, false);
            go.name = $"DeckItem ({i + 1})";
            go.SetActive(true);
            MainSoliderItem item = go.GetComponent<MainSoliderItem>() ?? go.AddComponent<MainSoliderItem>();
            RectTransform itemRect = go.transform as RectTransform;
            if (itemRect != null)
            {
                itemRect.anchorMin = itemRect.anchorMax = itemRect.pivot = Vector2.one * 0.5f;
                itemRect.anchoredPosition = Vector2.zero;
                itemRect.sizeDelta = new Vector2(272f, 414f);
            }
            go.transform.localScale = Vector3.one * SelectedCardScale;
            item.Init();
            item.SetSelectedDeckSlotInputMode(true);

            DeckSlotInput input = go.AddComponent<DeckSlotInput>();
            input.Bind(this, item, i);

            go.AddComponent<CardLongPressInfo>();   // 长按弹内置 soliderInfo

            this.deckItems.Add(item);
        }
    }

    private void AlignSoliderBoxToSelectedDeckFrame()
    {
        RectTransform boxRect = this.transform.Find("SoliderBox") as RectTransform;
        RectTransform frameRect = this.transform.Find("Bg/SelectedDeckFrame") as RectTransform;
        RectTransform parentRect = boxRect != null ? boxRect.parent as RectTransform : null;
        if (boxRect == null || frameRect == null || parentRect == null) return;

        Canvas.ForceUpdateCanvases();

        // 显式约束两端：顶 = 卡组框底边，底 = 原 offsetMin（给底部按钮条留的空间）。
        // 不能只压 offsetMax：本界面 frame 底(y=40.4)低于 box 原 offsetMin(y=296.4)，
        // 单压顶会产生负高度 → Viewport 矩形退化 → RectMask2D 把列表全部裁掉
        // （对象还在、raycast 正常，唯独不渲染——即"节点树有但看不见"）。
        Vector3[] corners = new Vector3[4];
        frameRect.GetWorldCorners(corners);
        float frameBottomY = parentRect.InverseTransformPoint(corners[0]).y;
        float parentTopY = parentRect.rect.yMax;

        float topOffset = frameBottomY - parentTopY;   // 负值：距父顶的偏移
        float bottomOffset = boxRect.offsetMin.y;      // 保持原有的底部预留

        // 若 frame 底边反而低于 box 原底边，说明本界面几何与英雄页不同构，
        // 退化为"保持 prefab 原高度、只做顶部微调"，绝不产生负高度。
        if (topOffset > bottomOffset)
        {
            topOffset = bottomOffset;
        }

        boxRect.offsetMax = new Vector2(boxRect.offsetMax.x, topOffset);
        boxRect.offsetMin = new Vector2(boxRect.offsetMin.x, bottomOffset);
    }

    private void InitMask()
    {
        Transform box = this.transform.Find("SoliderBox");
        SpriteMask mask = box != null ? box.GetComponentInChildren<SpriteMask>() : null;
        if (mask == null) return;
        RectTransform boxRect = box.GetComponent<RectTransform>();
        // 每次打开都执行，必须绝对设置（prefab 基准 850 × 比例），
        // 不能在当前值上累乘——否则重复进入时遮罩 Y 逐次塌缩，
        // 列表可视区域越来越小（0.77^n）。
        float bl = boxRect.rect.height / 1180f;
        Vector3 scale = mask.transform.localScale;
        mask.transform.localScale = new Vector3(scale.x, 850f * bl, scale.z);
    }

    /// <summary>刷新两组卡：上方按工作副本候选池，下方与英雄页 SoliderBox 完全一致。</summary>
    private void ShowItems()
    {
        List<int> deck = SoliderMgr.Instance.GetCandidateSoliderTypesForDisplay();

        // 下方池：与英雄页 SoliderBox 同规则——全部兵种中不在候选池的（含锁定卡），
        // 排序复用 MainSoliderView.SortRemainingItemsForHeroPage。
        // 锁定卡点击时由 OnPoolCardClick 拦截（toast），不影响浏览。
        List<MainSoliderItemData> pool = this.itemDatas.Values
            .Where(x => x != null && x.currRef != null && !deck.Contains(x.type))
            .ToList();
        Dictionary<int, int> rankUnlockLevels = MainSoliderView.BuildRankUnlockLevelByFragmentId(
            RefMgr.Instance != null ? RefMgr.Instance.GetLevelRefs().Values : null);
        MainSoliderView.SortRemainingItemsForHeroPage(pool, rankUnlockLevels);

        this.EnsurePoolCount(pool.Count);

        for (int i = 0; i < this.deckItems.Count; i++)
        {
            MainSoliderItem item = this.deckItems[i];
            if (i < deck.Count)
            {
                item.Show(this.itemDatas[deck[i]]);
            }
            else
            {
                item.Hide();
            }
        }

        for (int i = 0; i < this.poolItems.Count; i++)
        {
            MainSoliderItem item = this.poolItems[i];
            if (i < pool.Count)
            {
                item.Show(pool[i]);
                item.ClickItem -= this.OnPoolCardClick;
                item.ClickItem += this.OnPoolCardClick;
            }
            else
            {
                item.Hide();
            }
        }

        this.SetPoolContentSize(this.poolItems.Count);
        Canvas.ForceUpdateCanvases();

        ScrollRect scrollRect = this.transform.Find("SoliderBox")?.GetComponent<ScrollRect>();
        if (scrollRect != null)
        {
            scrollRect.StopMovement();
            scrollRect.velocity = Vector2.zero;
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void EnsurePoolCount(int need)
    {
        if (this.poolRoot == null || this.itemTemplate == null) return;
        while (this.poolItems.Count < need)
        {
            GameObject slot = new GameObject($"PoolSlot ({this.poolItems.Count + 1})", typeof(RectTransform), typeof(LayoutElement));
            slot.layer = this.poolRoot.gameObject.layer;
            RectTransform slotRect = slot.GetComponent<RectTransform>();
            slotRect.SetParent(this.poolRoot, false);
            // 池列表：cell 170x245、列距 55、行距 28、顶部内边距 14。
            this.PositionSlot(slotRect, this.poolItems.Count, 4, 170f, 245f, 55f, 28f, UnselectedTopPadding);

            GameObject go = GameObject.Instantiate(this.itemTemplate, slot.transform, false);
            go.name = $"PoolItem ({this.poolItems.Count + 1})";
            go.SetActive(true);
            MainSoliderItem item = go.GetComponent<MainSoliderItem>() ?? go.AddComponent<MainSoliderItem>();
            RectTransform itemRect = go.transform as RectTransform;
            if (itemRect != null)
            {
                itemRect.anchorMin = itemRect.anchorMax = itemRect.pivot = Vector2.one * 0.5f;
                itemRect.anchoredPosition = Vector2.zero;
                itemRect.sizeDelta = new Vector2(272f, 414f);
            }
            go.transform.localScale = Vector3.one * SelectedCardScale;
            item.Init();

            go.AddComponent<CardLongPressInfo>();   // 长按弹内置 soliderInfo

            this.poolItems.Add(item);
        }
    }

    /// <summary>上方候选槽位被点击。</summary>
    public void OnDeckSlotClick(int slotIndex)
    {
        if (this.swapCoroutine != null) return;
        if (slotIndex < 0 || slotIndex >= this.deckItems.Count) return;
        MainSoliderItem clicked = this.deckItems[slotIndex];
        if (clicked == null || !clicked.gameObject.activeSelf) return;
        // 长按详情刚触发：本次点击吞掉，不当作选中/交换
        if (this.ConsumeLongPress(clicked)) return;

        // 已有选中的池卡 → 跨区域交换
        if (this.selectedPoolItem != null)
        {
            this.TrySwapBetweenRegions(deckSlotIndex: slotIndex, poolItem: this.selectedPoolItem);
            return;
        }
        // 上方↔上方不交换：点自己取消，点其他卡改选
        this.SetSelectedDeckSlot(this.selectedSlotIndex == slotIndex ? -1 : slotIndex);
    }

    /// <summary>下方池卡被点击。</summary>
    private void OnPoolCardClick(MainSoliderItem item)
    {
        if (this.swapCoroutine != null) return;
        if (item?.itemData == null) return;
        // 长按详情刚触发：本次点击吞掉
        if (this.ConsumeLongPress(item)) return;
        if (!item.itemData.IsUnlock())
        {
            PromptMgr.Instance.ShowRollPrompt("武将未解锁");
            return;
        }
        // 已有选中的卡组槽 → 跨区域交换
        if (this.selectedSlotIndex >= 0)
        {
            this.TrySwapBetweenRegions(deckSlotIndex: this.selectedSlotIndex, poolItem: item);
            return;
        }
        // 点自己 → 取消；否则改选
        this.SetSelectedPoolItem(this.selectedPoolItem == item ? null : item);
    }

    /// <summary>该卡是否刚触发过长按详情（是则消费标记并返回 true）。</summary>
    private bool ConsumeLongPress(MainSoliderItem item)
    {
        CardLongPressInfo longPress = item != null ? item.GetComponent<CardLongPressInfo>() : null;
        return longPress != null && longPress.ConsumeLongPress();
    }

    // ---------------- 选中态表现 ----------------

    private void SetSelectedDeckSlot(int slotIndex)
    {
        this.selectedSlotIndex = slotIndex;
        this.SetSelectedPoolItem(null, keepDeck: true);
        this.RefreshSelectionVisual();
    }

    private void SetSelectedPoolItem(MainSoliderItem item, bool keepDeck = false)
    {
        this.selectedPoolItem = item;
        if (!keepDeck) this.selectedSlotIndex = -1;
        this.RefreshSelectionVisual();
    }

    private void RefreshSelectionVisual()
    {
        for (int i = 0; i < this.deckItems.Count; i++)
        {
            MainSoliderItem item = this.deckItems[i];
            if (item == null) continue;
            this.ApplySelectionScale(item, this.selectedSlotIndex == i);
        }
        for (int i = 0; i < this.poolItems.Count; i++)
        {
            MainSoliderItem item = this.poolItems[i];
            if (item == null) continue;
            this.ApplySelectionScale(item, this.selectedPoolItem == item);
        }
    }

    private void ApplySelectionScale(MainSoliderItem item, bool selected)
    {
        if (item == null) return;
        if (!this.restScales.TryGetValue(item, out Vector3 rest))
        {
            rest = Vector3.one * SelectedCardScale;
            this.restScales[item] = rest;
        }
        item.transform.localScale = selected ? rest * SelectedPulseScale : rest;
        // 选中卡提到同层最上，避免放大后压不住相邻卡。
        if (selected) item.transform.SetAsLastSibling();

        // 选中高亮：复用替换态的蓝色轮廓+粒子环绕组件（自动跟随卡框）。
        SelectedDeckReplacementGlow glow = item.GetComponent<SelectedDeckReplacementGlow>();
        if (selected && glow == null) glow = item.gameObject.AddComponent<SelectedDeckReplacementGlow>();
        if (glow != null) glow.SetActive(selected);
    }

    // ---------------- 交换与跳跃动画 ----------------

    /// <summary>卡组槽 ↔ 下方列表卡：数据交换 + 跳跃动画换位。</summary>
    private void TrySwapBetweenRegions(int deckSlotIndex = -1, MainSoliderItem poolItem = null)
    {
        if (poolItem == null || poolItem.itemData == null || deckSlotIndex < 0) return;
        if (deckSlotIndex >= this.deckItems.Count) return;
        MainSoliderItem deckItem = this.deckItems[deckSlotIndex];
        if (deckItem == null) return;

        int poolType = poolItem.itemData.type;
        int deckType = deckItem.itemData != null ? deckItem.itemData.type : 0;
        if (!SoliderMgr.Instance.TryReplaceCandidateSoliderDraft(deckSlotIndex, poolType)) return;

        // 记录列表卡原索引：落地后它顶替卡组槽，原卡组卡回到该列表位置
        int poolIndex = this.poolItems.IndexOf(poolItem);

        this.ClearSelection();
        this.swapCoroutine = this.StartCoroutine(this.SwapJumpCoroutine(deckItem, poolItem, deckSlotIndex, poolIndex, deckType, poolType));
    }

    private void ClearSelection()
    {
        this.selectedSlotIndex = -1;
        this.selectedPoolItem = null;
        this.RefreshSelectionVisual();
    }

    /// <summary>
    /// 跳跃交换动画：两张卡沿抛物线互相飞到对方位置。
    /// 动画期间把卡临时重挂到界面根（脱离 RectMask2D 裁剪），保证跳跃全程可见。
    /// 落地时不做全量刷新：直接交换两张卡的对象引用与父级——各自占据对方
    /// 槽位、保持各自显示的英雄，视觉零跳变（全量刷新会按索引重绑数据，
    /// 造成"飞完又瞬移换脸"的错乱感）。
    /// </summary>
    private IEnumerator SwapJumpCoroutine(MainSoliderItem cardA, MainSoliderItem cardB, int deckSlotIndex, int poolIndex, int deckType, int poolType)
    {
        RectTransform rectA = cardA != null ? cardA.transform as RectTransform : null;
        RectTransform rectB = cardB != null ? cardB.transform as RectTransform : null;
        if (rectA == null || rectB == null)
        {
            this.swapCoroutine = null;
            this.ShowItems();
            yield break;
        }

        Vector3 worldA = rectA.position;
        Vector3 worldB = rectB.position;
        Transform slotA = rectA.parent;   // 卡组槽
        Transform slotB = rectB.parent;   // 列表槽

        // 临时脱离遮罩层，跳跃全程可见
        rectA.SetParent(this.transform, true);
        rectB.SetParent(this.transform, true);
        rectA.SetAsLastSibling();
        rectB.SetAsLastSibling();

        // 还原选中放大，避免带放大态飞行
        if (this.restScales.TryGetValue(cardA, out Vector3 restA)) rectA.localScale = restA;
        if (this.restScales.TryGetValue(cardB, out Vector3 restB)) rectB.localScale = restB;

        float t = 0f;
        float trailTimer = 0f;
        // 弧高按两点距离自适应、封顶 SwapArcMax：主体是朝对方直线飞，
        // 弧线只提供轻微跳跃感，任何位置的卡都不会被顶出屏幕。
        float arcHeight = Mathf.Min(Vector2.Distance(worldA, worldB) * SwapArcRatio, SwapArcMax);
        while (t < SwapJumpDuration)
        {
            float dt = Time.deltaTime;
            t += dt;
            float p = Mathf.Clamp01(t / SwapJumpDuration);
            // 缓入缓出（四阶 smootherstep）：起跳与落地都慢，中段快，
            // 肉眼可分辨轨迹；比原先的平滑插值段差更明显。
            float pe = p * p * p * (p * (p * 6f - 15f) + 10f);
            float arc = arcHeight * 4f * pe * (1f - pe);
            // A、B 弧高略错开：两卡插值中点相同，等弧高会精确重合，
            // 错开后交叉时自然分离。
            rectA.position = Vector3.Lerp(worldA, worldB, pe) + Vector3.up * arc;
            rectB.position = Vector3.Lerp(worldB, worldA, pe) + Vector3.up * (arc * 0.6f);

            // 拖尾残影：按间隔在当前位置留淡出快照
            trailTimer += dt;
            if (trailTimer >= TrailInterval && p < 0.92f)
            {
                trailTimer = 0f;
                this.SpawnTrailGhost(rectA);
                this.SpawnTrailGhost(rectB);
            }
            yield return null;
        }

        // 落地压扁回弹：先压扁（宽+扁），再弹回原比例
        this.restScales.TryGetValue(cardA, out Vector3 restScaleA);
        this.restScales.TryGetValue(cardB, out Vector3 restScaleB);
        if (restScaleA == Vector3.zero) restScaleA = Vector3.one * SelectedCardScale;
        if (restScaleB == Vector3.zero) restScaleB = Vector3.one * SelectedCardScale;
        yield return this.StartCoroutine(this.SquashAndRebound(rectA, restScaleA));
        yield return this.StartCoroutine(this.SquashAndRebound(rectB, restScaleB));

        // 物理换位：A 卡进列表槽（顶替 B 的位置），B 卡进卡组槽。
        // 卡对象各自保持已显示的英雄，仅交换所在容器。
        rectA.SetParent(slotB, false);
        rectA.anchoredPosition = Vector2.zero;
        rectA.localScale = restScaleA;

        rectB.SetParent(slotA, false);
        rectB.anchoredPosition = Vector2.zero;
        rectB.localScale = restScaleB;

        // 更新引用与输入组件：列表卡 ↔ 卡组卡身份互换
        if (deckSlotIndex >= 0 && deckSlotIndex < this.deckItems.Count) this.deckItems[deckSlotIndex] = cardB;
        if (poolIndex >= 0 && poolIndex < this.poolItems.Count) this.poolItems[poolIndex] = cardA;

        // 落地后按槽位真实数据重绑显示：
        // - cardB（飞进卡组的那张）显示 draft 槽位新英雄 = poolType（如骑兵）
        // - cardA（飞进列表的那张）显示原卡组英雄 = deckType
        // 此前 Show(dataA)/Show(dataB) 方向写反，导致骑兵飞进卡组后又显示回旧英雄。
        // 数据直接从 itemDatas 取，不依赖卡对象旧 itemData；两次 Show 隔帧
        // 串行，避免异步模型加载交错。
        if (cardB != null && this.itemDatas.TryGetValue(poolType, out MainSoliderItemData poolData))
        {
            cardB.Show(poolData);
        }
        yield return null;
        if (cardA != null && this.itemDatas.TryGetValue(deckType, out MainSoliderItemData deckData))
        {
            cardA.Show(deckData);
        }

        DeckSlotInput deckInput = cardB != null ? cardB.GetComponent<DeckSlotInput>() : null;
        if (deckInput != null) deckInput.Bind(this, cardB, deckSlotIndex);
        // 原 deck 卡成为列表卡：恢复 Button 交互，解绑槽位代理
        if (cardA != null)
        {
            cardA.SetSelectedDeckSlotInputMode(false);
            DeckSlotInput oldInput = cardA.GetComponent<DeckSlotInput>();
            if (oldInput != null) Object.Destroy(oldInput);
            cardA.ClickItem -= this.OnPoolCardClick;
            cardA.ClickItem += this.OnPoolCardClick;
        }
        // 原 pool 卡成为卡组卡：禁 Button，槽位代理换绑
        if (cardB != null)
        {
            cardB.SetSelectedDeckSlotInputMode(true);
            cardB.ClickItem -= this.OnPoolCardClick;
            if (deckInput == null)
            {
                deckInput = cardB.gameObject.AddComponent<DeckSlotInput>();
                deckInput.Bind(this, cardB, deckSlotIndex);
            }
        }

        this.swapCoroutine = null;
    }

    /// <summary>轨迹残影：克隆卡面底图（Image），淡出后自毁。</summary>
    private void SpawnTrailGhost(RectTransform source)
    {
        Image src = source.GetComponentInChildren<Image>();
        if (src == null || src.sprite == null) return;

        GameObject ghostObj = new GameObject("SwapTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ghostObj.layer = source.gameObject.layer;
        RectTransform ghostRect = ghostObj.GetComponent<RectTransform>();
        ghostRect.SetParent(this.transform, false);
        ghostRect.position = source.position;
        ghostRect.sizeDelta = source.sizeDelta;
        ghostRect.localScale = source.localScale;
        ghostRect.rotation = source.rotation;
        ghostRect.SetAsFirstSibling();   // 残影垫底，不挡卡本体

        Image ghost = ghostObj.GetComponent<Image>();
        ghost.sprite = src.sprite;
        ghost.color = new Color(1f, 1f, 1f, TrailStartAlpha);
        ghost.raycastTarget = false;

        this.StartCoroutine(this.FadeOutAndDestroy(ghostRect, TrailFadeDuration));
    }

    private IEnumerator FadeOutAndDestroy(RectTransform target, float duration)
    {
        Graphic g = target.GetComponent<Graphic>();
        float t = 0f;
        Color c = g != null ? g.color : Color.clear;
        float startA = c.a;
        while (t < duration && target != null)
        {
            t += Time.deltaTime;
            if (g != null) g.color = new Color(c.r, c.g, c.b, startA * (1f - t / duration));
            yield return null;
        }
        if (target != null) Object.Destroy(target.gameObject);
    }

    /// <summary>落地压扁再回弹：宽度增加、高度压低，正弦回落。</summary>
    private IEnumerator SquashAndRebound(RectTransform rect, Vector3 restScale)
    {
        if (rect == null) yield break;
        float t = 0f;
        while (t < SquashDuration)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / SquashDuration);
            // 前半段压扁、后半段弹回
            float k = Mathf.Sin(p * Mathf.PI);
            float sx = 1f + SquashAmount * k;
            float sy = 1f - SquashAmount * k;
            rect.localScale = new Vector3(restScale.x * sx, restScale.y * sy, restScale.z);
            yield return null;
        }
        rect.localScale = restScale;
    }
}
