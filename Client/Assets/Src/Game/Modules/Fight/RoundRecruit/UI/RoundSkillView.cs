using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 回合招募选择 UI（独立组件）：
/// - 列表展示候选项
/// - 支持多选（pickNum）
/// - 确认后回调 RoundRecruitContext.onConfirm
/// 说明：此 UI 依赖 Prefab 上拖拽好的引用（不再运行时自动创建/Find 节点）。
/// </summary>
public class RoundSkillView : BaseView
{
    [SerializeField] private Transform contentRoot;
    [SerializeField] private RoundSkillOptionItem optionItemPrefab;
    [SerializeField] private Button refreshBtn;
    [SerializeField] private TMP_Text refreshTipsTxt;
    [SerializeField] private Button confirmBtn;
    [SerializeField] private TMP_Text confirmTxt;

    [Header("Main Content Toggle")]
    [Tooltip("主内容根节点（隐藏/显示用）。例如 Prefab 里的 MainContent。")]
    [SerializeField] private GameObject mainContentRoot;
    [Tooltip("切换显示/隐藏的按钮。注意：隐藏时会让 maskImage 拦截点击，所以该按钮需要放在 Mask 之上才能点击到。")]
    [SerializeField] private Button toggleMainContentBtn;
    [Tooltip("切换按钮上用于显示状态的 Image（不填则默认取 toggleMainContentBtn 自身的 Image）。")]
    [SerializeField] private Image toggleMainContentBtnImage;
    [Tooltip("主内容“显示”状态下按钮显示的 Sprite。")]
    [SerializeField] private Sprite toggleShownSprite;
    [Tooltip("主内容“隐藏”状态下按钮显示的 Sprite。")]
    [SerializeField] private Sprite toggleHiddenSprite;
    [Tooltip("遮罩 Image：隐藏主内容时会把它设为全透明但保持可拦截点击；显示时会恢复其颜色。")]
    [SerializeField] private Image maskImage;

    [Header("Option Appear Anim")]
    [SerializeField] private bool playAppearAnim = true;
    // true：所有选项同时出现（统一动画）；false：按顺序错峰出现
    [SerializeField] private bool appearUnified = true;
    [SerializeField] private float appearStartScale = 0.85f;
    [SerializeField] private float appearDuration = 0.18f;
    [SerializeField] private float appearStagger = 0.04f;

    // Global：是否允许不选满也能确认（默认 1=允许）
    private const int GLOBAL_ROUND_SKILL_ALLOW_NOT_FULL_CONFIRM = 1000037;

    private readonly List<RoundSkillOptionItem> optionItems = new List<RoundSkillOptionItem>(8);
    private readonly HashSet<int> selected = new HashSet<int>();

    private int pickNum;
    private List<RoundSkillOption> options;
    private float timeoutSeconds;
    private Coroutine timeoutRoutine;
    private bool confirmed;
    private bool isSingleMode;
    private bool isMainContentShown = true;
    private bool hasCachedMaskColor;
    private Color cachedMaskColor;
    private RoundSkillContext shownContext;
    private readonly RoundSkillRefreshOperation refreshOperation = new RoundSkillRefreshOperation();
    private readonly RoundSkillSelectionClock selectionClock = new RoundSkillSelectionClock();
    private MapData refreshPauseOwner;
    private int refreshPauseRound;
    private bool refreshWasPaused;


    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.RoundRecruit;
        BindEvents();
    }

    public override void Show()
    {
        base.Show();

        RoundSkillContext ctx = RoundSkillContext.Current;
        CancelRefreshOperation();
        shownContext = ctx;
        if (ctx == null)
        {
            // 没有上下文就直接关闭，避免卡死
            PanelMgr.Instance.HidePanel(PanelId.RoundRecruit);
            return;
        }

        this.pickNum = Mathf.Max(1, ctx.pickNum);
        this.options = ctx.options ?? new List<RoundSkillOption>();
        this.timeoutSeconds = ctx.timeoutSeconds;
        selectionClock.Reset(timeoutSeconds, Time.realtimeSinceStartup);
        this.selected.Clear();
        this.confirmed = false;
        this.isSingleMode = (this.pickNum <= 1);

        // 每次显示都重置为“显示主内容”，避免上次折叠状态污染
        ResetMainContentShownState();

        if (!ValidateRefs())
        {
            // Prefab 引用未绑定：为了避免卡死，直接走一次自动随机确认
            AutoPickAndConfirm();
            return;
        }

        // 单选：点击 item 即确认，所以无需确认按钮
        if (confirmBtn != null) confirmBtn.gameObject.SetActive(!isSingleMode);

        BuildOptionsUI(this.options);
        RefreshTexts();
        RefreshRefreshUI();

        // 选择计时排除广告和战斗暂停占用的时间。
        if (timeoutRoutine != null)
        {
            StopCoroutine(timeoutRoutine);
            timeoutRoutine = null;
        }
        if (timeoutSeconds > 0)
        {
            timeoutRoutine = StartCoroutine(TimeoutAutoPick(timeoutSeconds));
        }

        // “本轮战斗开始还未选择，则随机选择”
        // 防重复订阅：避免 Show() 被重复调用导致 StartAttack 叠加触发多次自动选择
        FightMgr.Instance.StartAttack -= OnStartAttackAutoPick;
        FightMgr.Instance.StartAttack += OnStartAttackAutoPick;
    }

    public override void Hide()
    {
        CancelRefreshOperation();
        base.Hide();
        if (timeoutRoutine != null)
        {
            StopCoroutine(timeoutRoutine);
            timeoutRoutine = null;
        }
        FightMgr.Instance.StartAttack -= OnStartAttackAutoPick;
        // 清空选择，避免复用 panel 时污染
        this.selected.Clear();
        if (ReferenceEquals(RoundSkillContext.Current, shownContext)) RoundSkillContext.Current = null;
        shownContext = null;
    }

    private void BindEvents()
    {
        if (toggleMainContentBtn != null)
        {
            toggleMainContentBtn.onClick.RemoveListener(OnClickToggleMainContent);
            toggleMainContentBtn.onClick.AddListener(OnClickToggleMainContent);
        }
        if (confirmBtn != null)
        {
            confirmBtn.onClick.RemoveListener(OnConfirm);
            confirmBtn.onClick.AddListener(OnConfirm);
        }
        if (refreshBtn != null)
        {
            refreshBtn.onClick.RemoveListener(OnClickRefresh);
            refreshBtn.onClick.AddListener(OnClickRefresh);
            TencentAdPlacementVisibility.Bind(refreshBtn, AdMgr.AdBizSlot.FightRecruitRefresh,
                () => !FightAdHelper.HasAdFreeTicket());
        }
    }

    private void OnClickToggleMainContent()
    {
        SetMainContentShown(!isMainContentShown);
    }

    private void ResetMainContentShownState()
    {
        CacheMaskColorIfNeeded();
        SetMainContentShown(true);
    }

    private void CacheMaskColorIfNeeded()
    {
        if (hasCachedMaskColor) return;
        if (maskImage == null) return;
        cachedMaskColor = maskImage.color;
        hasCachedMaskColor = true;
    }

    private void SetMainContentShown(bool shown)
    {
        isMainContentShown = shown;

        if (mainContentRoot != null)
        {
            mainContentRoot.SetActive(shown);
        }

        // Mask：隐藏时设置为原来透明度的一半但可拦截；显示时恢复颜色（默认使用第一次缓存的颜色）
        if (maskImage != null)
        {
            if (shown)
            {
                if (!hasCachedMaskColor)
                {
                    cachedMaskColor = maskImage.color;
                    hasCachedMaskColor = true;
                }
                maskImage.color = cachedMaskColor;
                // 显示主内容时，Mask 是否拦截点击由你的 prefab 设置决定，这里不强行改 raycastTarget。
            }
            else
            {
                // 确保已缓存原始颜色
                if (!hasCachedMaskColor)
                {
                    cachedMaskColor = maskImage.color;
                    hasCachedMaskColor = true;
                }
                Color c = cachedMaskColor;
                c.a = cachedMaskColor.a * 0.5f;
                maskImage.color = c;
                // 必须拦截点击，保证"看得清但不能操作"
                maskImage.raycastTarget = true;
            }
        }

        RefreshToggleMainContentBtnVisual();
    }

    private void RefreshToggleMainContentBtnVisual()
    {
        if (toggleMainContentBtn != null && toggleMainContentBtnImage == null)
        {
            toggleMainContentBtnImage = toggleMainContentBtn.GetComponent<Image>();
        }
        if (toggleMainContentBtnImage == null) return;

        if (isMainContentShown)
        {
            if (toggleShownSprite != null) toggleMainContentBtnImage.sprite = toggleShownSprite;
        }
        else
        {
            if (toggleHiddenSprite != null) toggleMainContentBtnImage.sprite = toggleHiddenSprite;
        }
    }

    private bool ValidateRefs()
    {
        // 文本可选，但容器必须有；多选模式下确认按钮也必须有
        bool ok = true;
        if (contentRoot == null) ok = false;
        if (optionItemPrefab == null) ok = false;
        if (!isSingleMode && confirmBtn == null) ok = false;

        if (!ok)
        {
            Debug.LogError("[RoundSkillView] Prefab refs missing. Please bind contentRoot + optionItemPrefab (+ confirmBtn for multi) in inspector.", this);
        }
        return ok;
    }

    private void BuildOptionsUI(List<RoundSkillOption> opts)
    {
        // 复用已有 item（简单做法：隐藏多余，补齐不足）
        for (int i = 0; i < optionItems.Count; i++)
        {
            if (optionItems[i] != null) optionItems[i].gameObject.SetActive(false);
        }

        int count = opts == null ? 0 : opts.Count;
        for (int i = 0; i < count; i++)
        {
            RoundSkillOptionItem item = GetOrCreateItem(i);
            if (item == null) continue;
            item.gameObject.SetActive(true);
            item.SetData(i, opts[i], OnToggleSelect);
            item.SetSelected(false);

            if (playAppearAnim)
            {
                float delay = appearUnified ? 0f : (appearStagger > 0 ? i * appearStagger : 0f);
                item.PlayAppearAnim(delay, appearDuration, appearStartScale);
            }
        }
    }

    private RoundSkillOptionItem GetOrCreateItem(int index)
    {
        if (index < optionItems.Count && optionItems[index] != null)
        {
            return optionItems[index];
        }

        if (optionItemPrefab == null)
        {
            Debug.LogError("[RoundSkillView] optionItemPrefab not bound.", this);
            return null;
        }

        GameObject go = GameObject.Instantiate(optionItemPrefab.gameObject, contentRoot, false);
        RoundSkillOptionItem itemComp = go.GetComponent<RoundSkillOptionItem>();
        if (itemComp == null)
        {
            Debug.LogError("[RoundSkillView] RoundSkillOptionItem component missing on prefab.", go);
            return null;
        }
        itemComp.Init();

        while (optionItems.Count <= index) optionItems.Add(null);
        optionItems[index] = itemComp;
        return itemComp;
    }

    private void OnToggleSelect(int index, bool isOn)
    {
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        if (this.options == null) return;
        if (index < 0 || index >= this.options.Count) return;

        if (!isOn)
        {
            if (selected.Remove(index))
            {
                optionItems[index].SetSelected(false);
                RefreshTexts();
            }
            return;
        }

        // 单选：不使用 ToggleGroup，手动保证只选中一个
        if (isSingleMode)
        {
            selected.Clear();
            for (int i = 0; i < optionItems.Count; i++)
            {
                if (optionItems[i] != null && optionItems[i].gameObject.activeSelf && i != index)
                {
                    optionItems[i].SetToggleOn(false);
                    optionItems[i].SetSelected(false);
                }
            }

            selected.Add(index);
            optionItems[index].SetSelected(true);
            RefreshTexts();

            // 直接生效
            ConfirmPickedNoPrompt();
            return;
        }

        if (selected.Count >= pickNum)
        {
            PromptMgr.Instance.ShowRollPrompt($"最多选择{pickNum}个");
            optionItems[index].SetToggleOn(false);
            return;
        }

        selected.Add(index);
        optionItems[index].SetSelected(true);
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        // 进度显示放在按钮上：{0}没选够为绿色，选够后为红色；{1}永远绿色
        int curr = selected.Count;
        int total = pickNum;
        string currColor = curr < total ? "#00FF00" : "#FF0000";
        string totalColor = "#00FF00";

        if (confirmTxt != null)
        {
            confirmTxt.text = $"确认(<color={currColor}>{curr}</color>/<color={totalColor}>{total}</color>)";
        }

        RefreshConfirmInteractable();
    }

    private bool IsAllowNotFullConfirm()
    {
        try
        {
            return PlayerMgr.Instance != null && PlayerMgr.Instance.GetGlobalVal(GLOBAL_ROUND_SKILL_ALLOW_NOT_FULL_CONFIRM) != 0;
        }
        catch
        {
            return true;
        }
    }

    private void RefreshConfirmInteractable()
    {
        if (confirmBtn == null) return;
        if (isSingleMode)
        {
            confirmBtn.interactable = false;
            return;
        }

        int curr = selected.Count;
        int total = pickNum;
        bool allowNotFull = IsAllowNotFullConfirm();

        // 多选确认按钮：
        // - 允许不选满：选了 >=1 就能确认
        // - 不允许不选满：必须选满 total 才能确认
        bool canConfirm = allowNotFull ? (curr >= 1) : (curr >= total);
        confirmBtn.interactable = canConfirm && !confirmed && !refreshOperation.Pending;
    }

    private void RefreshRefreshUI()
    {
        bool allowRefresh = RoundSkillContext.Current != null && RoundSkillContext.Current.allowRefresh;
        if (!allowRefresh)
        {
            if (refreshBtn != null) refreshBtn.interactable = false;
            if (refreshTipsTxt != null) refreshTipsTxt.text = "当前阶段不可刷新";
            return;
        }

        // tips 文案：本局战斗剩余刷新次数：{0}次
        int remain = 0;
        try
        {
            remain = FightMgr.Instance != null && FightMgr.Instance.roundSkillMgr != null
                ? FightMgr.Instance.roundSkillMgr.RefreshRemain
                : 0;
        }
        catch { remain = 0; }

        if (refreshTipsTxt != null)
        {
            string color = remain > 0 ? "#00FF00" : "#FF0000";
            refreshTipsTxt.text = $"本局战斗剩余刷新次数：<color={color}>{remain}</color>次";
            if (remain > 0 && FightAdHelper.IsInFight() && FightAdHelper.HasAdFreeTicket())
                refreshTipsTxt.text += "（优先使用免广告券）";
        }

        if (refreshBtn != null)
        {
            refreshBtn.interactable = (remain > 0) && !confirmed && !refreshOperation.Pending;
        }
    }

    private void OnClickRefresh()
    {
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        if (RoundSkillContext.Current == null || !RoundSkillContext.Current.allowRefresh)
        {
            return;
        }
        var mgr = FightMgr.Instance != null ? FightMgr.Instance.roundSkillMgr : null;
        if (mgr == null)
        {
            PromptMgr.Instance.ShowRollPrompt("刷新失败");
            return;
        }
        if (mgr.RefreshRemain <= 0)
        {
            RefreshRefreshUI();
            PromptMgr.Instance.ShowRollPrompt("刷新次数不足");
            return;
        }

        RoundSkillContext owner = shownContext;
        int operation = refreshOperation.Begin();
        selectionClock.Tick(Time.realtimeSinceStartup, false);
        RefreshRefreshUI();
        RefreshConfirmInteractable();

        // 广告期间暂停战斗（如果广告前已暂停，则广告后不恢复）
        bool wasPausedBeforeAd = FightAdHelper.PauseFightForAd();
        refreshPauseOwner = FightMgr.Instance.data;
        refreshPauseRound = refreshPauseOwner?.enemyData?.choiceNums ?? 0;
        refreshWasPaused = wasPausedBeforeAd;

        bool refreshApplied = false;
        bool usingTicket = FightAdHelper.IsInFight() && FightAdHelper.HasAdFreeTicket();
        try
        {
        FightAdHelper.ShowFightAd(
            onSuccess: () =>
            {
                if (!FinishRefreshOperation(owner, operation)) return;

                List<RoundSkillOption> newOptions = null;
                string msg = "刷新失败";
                bool ok = false;
                try { ok = mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out newOptions, out msg); }
                catch (System.Exception) { Debug.LogWarning("[RoundSkillView] Refresh generation failed; keeping current choices."); }
                if (ok && newOptions != null && newOptions.Count > 0)
                {
                    ApplyNewOptions(newOptions);
                    refreshApplied = true;
                    PromptMgr.Instance.ShowRollPrompt(usingTicket ? "已使用免广告券，刷新成功" : "刷新成功");
                }
                else
                {
                    PromptMgr.Instance.ShowRollPrompt(string.IsNullOrEmpty(msg) ? "刷新失败" : msg);
                }

                RefreshRefreshUI();
            },
            onFailed: (err) =>
            {
                if (!FinishRefreshOperation(owner, operation)) return;
                Debug.LogWarning("[RoundSkillView] Recruit refresh ad failed: " + err);
                PromptMgr.Instance.ShowRollPrompt(GetRefreshAdFailurePrompt(err));
                RefreshRefreshUI();
            },
            showPopup: false,
            popupData: null,
            rewardWasApplied: () => refreshApplied
        );
        }
        catch (System.Exception)
        {
            if (FinishRefreshOperation(owner, operation))
            {
                PromptMgr.Instance.ShowRollPrompt("观看失败，未刷新");
                RefreshRefreshUI();
            }
        }
    }

    public static string GetRefreshAdFailurePrompt(string error)
    {
        return error == WXRewardedRequest.IncompleteCloseMessage
            ? "未完整观看，未刷新"
            : "广告暂时加载失败，请重试";
    }

    private void ReleaseRefreshPause()
    {
        var owner = refreshPauseOwner;
        refreshPauseOwner = null;
        if (owner != null && ReferenceEquals(FightMgr.Instance.data, owner) &&
            (owner.enemyData?.choiceNums ?? 0) == refreshPauseRound)
            FightAdHelper.ResumeFightAfterAd(refreshWasPaused);
    }

    private void CancelRefreshOperation()
    {
        refreshOperation.Cancel();
        ReleaseRefreshPause();
    }

    private void OnDisable() { CancelRefreshOperation(); }

    private bool IsShownContextCurrent()
    {
        return shownContext != null && ReferenceEquals(shownContext, RoundSkillContext.Current);
    }

    private bool FinishRefreshOperation(RoundSkillContext owner, int operation)
    {
        if (!ReferenceEquals(owner, shownContext) || !IsShownContextCurrent() || confirmed ||
            !refreshOperation.TryComplete(operation)) return false;
        // 广告占用的真实时间不属于玩家选择时间；先复位采样点，再恢复战斗。
        selectionClock.Resume(Time.realtimeSinceStartup);
        ReleaseRefreshPause();
        RefreshConfirmInteractable();
        return true;
    }

    private void ApplyNewOptions(List<RoundSkillOption> newOptions)
    {
        this.options = newOptions ?? new List<RoundSkillOption>();
        this.selected.Clear();

        // 候选变少时，避免 pickNum 大于候选导致无法确认
        int newPickNum = Mathf.Clamp(this.pickNum, 1, Mathf.Max(1, this.options.Count));
        this.pickNum = newPickNum;
        this.isSingleMode = (this.pickNum <= 1);

        if (confirmBtn != null) confirmBtn.gameObject.SetActive(!isSingleMode);

        BuildOptionsUI(this.options);
        RefreshTexts();
    }

    private void OnConfirm()
    {
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        RoundSkillContext ctx = RoundSkillContext.Current;
        if (ctx == null) return;

        if (isSingleMode) return;

        // 不允许不选满：此时按钮本身会置灰不可点，这里做一次兜底提示
        if (!IsAllowNotFullConfirm() && selected.Count < pickNum)
        {
            PromptMgr.Instance.ShowRollPrompt($"请选择{pickNum}个");
            return;
        }

        if (selected.Count <= 0)
        {
            PromptMgr.Instance.ShowRollPrompt($"请选择{pickNum}个");
            return;
        }

        ConfirmPickedNoPrompt();
    }

    private void ConfirmPickedNoPrompt()
    {
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        RoundSkillContext ctx = RoundSkillContext.Current;
        if (ctx == null) return;
        if (options == null || options.Count == 0) return;
        if (selected.Count <= 0) return;

        int need = Mathf.Min(pickNum, selected.Count);
        List<RoundSkillOption> picked = new List<RoundSkillOption>(need);
        foreach (int idx in selected)
        {
            if (idx >= 0 && idx < options.Count)
            {
                var opt = options[idx];
                if (opt != null)
                {
                    // 记录起跳点（仅 RoundSkill 表现用）
                    if (idx < optionItems.Count && optionItems[idx] != null)
                    {
                        opt.flyFromWorldPos = optionItems[idx].GetSpawnFromWorldPos();
                        opt.hasFlyFromWorldPos = true;
                    }
                    else
                    {
                        opt.hasFlyFromWorldPos = false;
                    }
                }
                picked.Add(opt);
            }
            if (picked.Count >= need) break;
        }

        confirmed = true;
        RefreshRefreshUI();
        RefreshConfirmInteractable();
        ctx.onConfirm?.Invoke(picked);
    }

    private void OnStartAttackAutoPick()
    {
        // 战斗已开始但仍未确认：自动随机
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        AutoPickAndConfirm();
    }

    private System.Collections.IEnumerator TimeoutAutoPick(float seconds)
    {
        while (!confirmed && IsShownContextCurrent())
        {
            if (selectionClock.Tick(Time.realtimeSinceStartup, refreshOperation.Pending || Time.timeScale <= 0f)) break;
            yield return null;
        }
        if (!confirmed && !refreshOperation.Pending && IsShownContextCurrent())
        {
            AutoPickAndConfirm();
        }
    }

    private void AutoPickAndConfirm()
    {
        if (confirmed || refreshOperation.Pending || !IsShownContextCurrent()) return;
        RoundSkillContext ctx = RoundSkillContext.Current;
        if (ctx == null) return;
        if (options == null || options.Count == 0) return;

        // 随机补齐到 pickNum
        selected.Clear();
        int need = Mathf.Min(pickNum, options.Count);
        // 洗牌索引
        List<int> idxs = new List<int>(options.Count);
        for (int i = 0; i < options.Count; i++) idxs.Add(i);
        for (int i = 0; i < idxs.Count; i++)
        {
            int j = Random.Range(i, idxs.Count);
            (idxs[i], idxs[j]) = (idxs[j], idxs[i]);
        }
        for (int i = 0; i < need; i++)
        {
            selected.Add(idxs[i]);
        }

        // 刷新选中态显示
        for (int i = 0; i < optionItems.Count; i++)
        {
            if (optionItems[i] != null && optionItems[i].gameObject.activeSelf)
            {
                optionItems[i].SetSelected(selected.Contains(i));
                optionItems[i].SetToggleOn(selected.Contains(i));
            }
        }
        RefreshTexts();

        // 直接确认（不弹提示）
        confirmed = true;
        List<RoundSkillOption> picked = new List<RoundSkillOption>(need);
        foreach (var idx in selected)
        {
            var opt = options[idx];
            if (opt != null)
            {
                if (idx < optionItems.Count && optionItems[idx] != null)
                {
                    opt.flyFromWorldPos = optionItems[idx].GetSpawnFromWorldPos();
                    opt.hasFlyFromWorldPos = true;
                }
                else
                {
                    opt.hasFlyFromWorldPos = false;
                }
            }
            picked.Add(opt);
        }
        ctx.onConfirm?.Invoke(picked);
    }
}
