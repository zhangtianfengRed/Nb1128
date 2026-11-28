using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗结算界面
/// </summary>
public class FightBalanceView : BaseMaskView
{
    [Header("Result")]
    [SerializeField] private GameObject winRoot;
    [SerializeField] private GameObject failRoot;

    [Header("Buttons")]
    [SerializeField] private Button okButton;
    [SerializeField] private Button settlementAdButton;
    [SerializeField] private TMP_Text settlementAdButtonTmpText;
    [SerializeField] private UIGrayGroup settlementAdButtonGrayGroup;

    [Header("Items")]
    [SerializeField] private GameObject itemsRoot;
    [SerializeField] private Transform itemsContent;
    [SerializeField] private ItemNodeView itemTemplate;

    [Header("Effect")]
    [SerializeField] private bool playEnterScaleEffect = true;

    private readonly List<ItemNodeView> spawned = new List<ItemNodeView>();
    private readonly List<BasePropListItemData> shownItemDatas = new List<BasePropListItemData>();
    private readonly HashSet<int> animatedAdBonusItemIds = new HashSet<int>();
    private readonly List<Tween> settlementAdFxTweens = new List<Tween>();

    private FightStatisticsDate date;
    private EFightBalanceType type;
    private FightBalanceItem[] legacyItems;
    private bool usingLegacyItems;
    private bool okClicked;
    private bool settlementAdExposeTracked;
    private Coroutine settlementAdAutoCloseRoutine;

    // 与 PlayAdBonusItemEnter 的动画排布保持一致：条目错峰间隔 + 单条目弹出 + 回落。
    private const float AdBonusItemStaggerSeconds = 0.06f;
    private const float AdBonusItemPopSeconds = 0.16f;
    private const float AdBonusItemSettleSeconds = 0.12f;
    // 看广告自动关闭：动画时长外再留一小段缓冲；无动画（免扣分）时至少停留该时长让玩家看到结果。
    private const float SettlementAdAutoCloseBufferSeconds = 0.15f;
    private const float SettlementAdAutoCloseMinSeconds = 0.5f;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.FightBalance;
        this.date = FightMgr.Instance.data.fightStatisticsDate;
        this.TryBindRefs();
        this.BindButtonHandlers();
    }

    public override void Show<T>(T t)
    {
        this.okClicked = false;
        this.settlementAdExposeTracked = false;
        if (this.okButton != null)
        {
            this.okButton.interactable = true;
        }

        this.type = (EFightBalanceType)NumberUtils.ObjToInt(t);
        FightStatisticsMgr.Instance.OnSettlement();
        TencentAdsMgr.Instance.TrackLevelResult(this.type);
        DataReportMgr.Instance.TrackLevelEndFlow(this.type);
        base.Show(t);

        this.DebugCheckPanelMismatch("Show");
        this.DebugCheckDuplicateViews("Show");

        this.TryBindRefs();
        this.BindButtonHandlers();
        this.RefreshResultView();
        this.RefreshItems(false);
        this.RefreshSettlementAdState(false);
        if (this.playEnterScaleEffect)
        {
            this.PlayEnterEffect();
        }
    }

    public override void Hide()
    {
        if (this.settlementAdAutoCloseRoutine != null)
        {
            this.StopCoroutine(this.settlementAdAutoCloseRoutine);
            this.settlementAdAutoCloseRoutine = null;
        }
        this.KillSettlementAdFxTweens();
        base.Hide();
    }

    private void PlayEnterEffect()
    {
        int length = this.transform.childCount;
        float time = 0.3f;
        for (int i = 1; i < length; i++)
        {
            Transform tf = this.transform.GetChild(i);
            tf.localScale = Vector3.zero;
            tf.DOScale(Vector3.one, time).SetDelay((i - 1) * time).SetEase(Ease.OutBack);
        }
    }

    private void RefreshResultView()
    {
        bool isWin = this.type == EFightBalanceType.Win;
        if (this.winRoot != null) this.winRoot.SetActive(isWin);
        if (this.failRoot != null) this.failRoot.SetActive(!isWin);

        if (this.type == EFightBalanceType.Win)
        {
            SoundMgr.Instance.Play(SoundId.FightWin);
        }
        else if (this.type == EFightBalanceType.Fail)
        {
            SoundMgr.Instance.Play(SoundId.FightFail);
        }
    }

    private void RefreshItems(bool animateAdBonus)
    {
        this.KillSettlementAdFxTweens();
        this.shownItemDatas.Clear();
        this.animatedAdBonusItemIds.Clear();
        this.usingLegacyItems = false;

        if (this.date == null || this.date.itemDatas == null)
        {
            this.SetActiveSafe(this.itemsRoot, false);
            this.HideSpawned();
            this.HideLegacyItems();
            return;
        }

        this.CollectBaseDisplayItems();
        this.TryInsertFallbackFailScoreItem();
        this.CollectAdBonusDisplayItems();

        if (this.itemsContent != null && this.itemTemplate != null)
        {
            this.RenderWithItemTemplate(animateAdBonus);
            return;
        }

        if (this.legacyItems != null && this.legacyItems.Length > 0)
        {
            this.RenderWithLegacyItems(animateAdBonus);
            return;
        }

        Debug.LogWarning($"[FightBalanceView] Missing settlement item references. view={this.name}", this);
        this.SetActiveSafe(this.itemsRoot, false);
    }

    private void CollectBaseDisplayItems()
    {
        foreach (BasePropListItemData item in this.date.itemDatas.Values)
        {
            if (!this.IsValidDisplayItem(item))
            {
                continue;
            }

            if (this.ShouldHideFailScoreItem(item))
            {
                continue;
            }

            this.shownItemDatas.Add(item);
        }
    }

    private void TryInsertFallbackFailScoreItem()
    {
        if (this.type != EFightBalanceType.Fail || this.date == null || this.date.score == null)
        {
            return;
        }

        if (this.date.settlementAdApplied && this.date.settlementAdType == EFightSettlementAdType.WaiveFailScore)
        {
            return;
        }

        if (this.date.score.Ref == null || this.date.score.num >= 0)
        {
            return;
        }

        for (int i = 0; i < this.shownItemDatas.Count; i++)
        {
            BasePropListItemData item = this.shownItemDatas[i];
            if (item != null && item.Ref != null && item.Ref.id == this.date.score.Ref.id)
            {
                return;
            }
        }

        FightBalanceItemData fallbackScore = new FightBalanceItemData();
        fallbackScore.type = this.date.score.type;
        fallbackScore.num = this.date.score.num;
        fallbackScore.SetRef(this.date.score.Ref);
        this.shownItemDatas.Insert(0, fallbackScore);
    }

    private void CollectAdBonusDisplayItems()
    {
        if (this.date == null ||
            this.date.adBonusItemDatas == null ||
            this.date.adBonusItemDatas.Count <= 0 ||
            this.date.settlementAdType != EFightSettlementAdType.DoubleReward)
        {
            return;
        }

        foreach (BasePropListItemData bonus in this.date.adBonusItemDatas.Values)
        {
            if (!this.IsValidDisplayItem(bonus) || bonus.Ref == null)
            {
                continue;
            }

            for (int i = 0; i < this.shownItemDatas.Count; i++)
            {
                BasePropListItemData shownItem = this.shownItemDatas[i];
                if (shownItem == null || shownItem.Ref == null || shownItem.Ref.id != bonus.Ref.id)
                {
                    continue;
                }

                FightBalanceItemData merged = new FightBalanceItemData();
                merged.type = shownItem.type;
                merged.num = shownItem.num + bonus.num;
                merged.SetRef(shownItem.Ref);
                this.shownItemDatas[i] = merged;
                this.animatedAdBonusItemIds.Add(merged.Ref.id);
                break;
            }
        }
    }

    private bool IsValidDisplayItem(BasePropListItemData item)
    {
        return item != null && item.Ref != null && item.Ref.id > 0 && item.num != 0;
    }

    private void RenderWithItemTemplate(bool animateAdBonus)
    {
        this.itemTemplate.gameObject.SetActive(false);
        this.SetActiveSafe(this.itemsRoot, true);
        this.EnsurePool(this.shownItemDatas.Count);
        Canvas.ForceUpdateCanvases();

        for (int i = 0; i < this.spawned.Count; i++)
        {
            ItemNodeView node = this.spawned[i];
            if (node == null)
            {
                continue;
            }

            if (i < this.shownItemDatas.Count)
            {
                BasePropListItemData item = this.shownItemDatas[i];
                node.gameObject.SetActive(true);
                node.SetItem(item.Ref.id, item.num);
                if (this.IsNegativeScoreItem(item))
                {
                    node.SetNumColor(Color.red);
                }
                else
                {
                    node.ResetNumColor();
                }
            }
            else
            {
                node.gameObject.SetActive(false);
                node.ResetNumColor();
            }
        }

        this.HideLegacyItems();
        if (animateAdBonus)
        {
            this.PlaySettlementAdItemAnimations();
        }
    }

    private void RenderWithLegacyItems(bool animateAdBonus)
    {
        this.usingLegacyItems = true;
        this.SetActiveSafe(this.itemsRoot, true);
        this.HideSpawned();

        int count = Mathf.Min(this.shownItemDatas.Count, this.legacyItems.Length);
        for (int i = 0; i < count; i++)
        {
            FightBalanceItem item = this.legacyItems[i];
            if (item != null)
            {
                item.Show(this.shownItemDatas[i]);
            }
        }

        for (int i = count; i < this.legacyItems.Length; i++)
        {
            if (this.legacyItems[i] != null)
            {
                this.legacyItems[i].Hide();
            }
        }

        if (animateAdBonus)
        {
            this.PlaySettlementAdItemAnimations();
        }
    }

    private bool IsNegativeScoreItem(BasePropListItemData item)
    {
        return item != null &&
               item.Ref != null &&
               item.Ref.id == (int)EPlayerResourseType.Score &&
               item.num < 0;
    }

    private void RefreshSettlementAdState(bool animate)
    {
        this.RefreshSettlementAdButton();
    }

    private void RefreshSettlementAdButton()
    {
        bool showButton = this.type == EFightBalanceType.Win || this.CanShowFailSettlementAdButton();
        bool applied = this.date != null && this.date.settlementAdApplied;

        if (this.settlementAdButton != null)
        {
            this.settlementAdButton.gameObject.SetActive(showButton);
            this.settlementAdButton.interactable = showButton && !applied;
        }

        if (this.settlementAdButtonGrayGroup != null)
        {
            this.settlementAdButtonGrayGroup.IsGray = showButton && applied;
        }

        string btnText = string.Empty;
        if (showButton)
        {
            if (applied)
            {
                btnText = "已领取";
            }
            else
            {
                btnText = this.type == EFightBalanceType.Win ? "双倍领取" : "免扣分";
            }
        }

        if (this.settlementAdButtonTmpText != null) this.settlementAdButtonTmpText.text = btnText;

        if (showButton && !applied && !this.settlementAdExposeTracked)
        {
            this.TrackSettlementAdEvent("fight_settlement_ad_show");
            this.settlementAdExposeTracked = true;
        }
    }

    private void PlaySettlementAdItemAnimations()
    {
        if (this.date == null || this.date.settlementAdType != EFightSettlementAdType.DoubleReward)
        {
            return;
        }

        if (this.usingLegacyItems && this.legacyItems != null)
        {
            int count = Mathf.Min(this.shownItemDatas.Count, this.legacyItems.Length);
            for (int i = 0; i < count; i++)
            {
                if (this.legacyItems[i] == null || !this.ShouldAnimateBonusItem(this.shownItemDatas[i]))
                {
                    continue;
                }

                this.PlayAdBonusItemEnter(this.legacyItems[i].transform, i);
            }

            return;
        }

        int itemCount = Mathf.Min(this.shownItemDatas.Count, this.spawned.Count);
        for (int i = 0; i < itemCount; i++)
        {
            if (this.spawned[i] == null || !this.ShouldAnimateBonusItem(this.shownItemDatas[i]))
            {
                continue;
            }

            this.PlayAdBonusItemEnter(this.spawned[i].transform, i);
        }
    }

    private void PlayAdBonusItemEnter(Transform target, int index)
    {
        if (target == null)
        {
            return;
        }

        target.DOKill(false);
        Sequence seq = DOTween.Sequence();
        seq.AppendInterval(index * AdBonusItemStaggerSeconds);
        seq.Append(target.DOScale(1.18f, AdBonusItemPopSeconds).From(1f).SetEase(Ease.OutBack));
        seq.Append(target.DOScale(1f, AdBonusItemSettleSeconds).SetEase(Ease.OutQuad));
        seq.OnComplete(() =>
        {
            if (target != null)
            {
                target.localScale = Vector3.one;
            }
        });
        this.settlementAdFxTweens.Add(seq);
    }

    private void KillSettlementAdFxTweens()
    {
        for (int i = 0; i < this.settlementAdFxTweens.Count; i++)
        {
            Tween tween = this.settlementAdFxTweens[i];
            if (tween != null && tween.IsActive())
            {
                tween.Kill(false);
            }
        }

        this.settlementAdFxTweens.Clear();
    }

    protected void OnGainRewards()
    {
        if (this.type == EFightBalanceType.Out || (this.date != null && this.date.levelResult == 3))
        {
            return;
        }

        if (this.date != null && this.date.rewardsGranted)
        {
            return;
        }

        if (this.date != null)
        {
            this.date.rewardsGranted = true;
        }

        bool hasDoubleReward = this.date != null &&
                               this.date.settlementAdApplied &&
                               this.date.settlementAdType == EFightSettlementAdType.DoubleReward;
        bool waiveFailScore = this.date != null &&
                              this.date.settlementAdApplied &&
                              this.date.settlementAdType == EFightSettlementAdType.WaiveFailScore;

        int passRewardItemId = 0;
        int passRewardNum = 0;
        bool shouldPopupPassReward = false;
        try
        {
            if (this.type == EFightBalanceType.Win &&
                this.date != null &&
                this.date.passRewardItemId > 0 &&
                this.date.passRewardNum > 0)
            {
                passRewardItemId = this.date.passRewardItemId;
                passRewardNum = this.date.passRewardNum;
                shouldPopupPassReward = true;
            }
        }
        catch
        {
        }

        this.RecordRewardItemPositions();
        PanelOpen.MainRewardEffect();

        int scoreDelta = this.date != null && this.date.score != null ? this.date.score.num : 0;
        if (hasDoubleReward && this.date != null && this.date.adBonusItemDatas != null)
        {
            foreach (BasePropListItemData bonus in this.date.adBonusItemDatas.Values)
            {
                if (bonus == null || bonus.Ref == null)
                {
                    continue;
                }

                if (bonus.Ref.id == (int)EPlayerResourseType.Score)
                {
                    scoreDelta += bonus.num;
                }
            }
        }

        if (!(waiveFailScore && scoreDelta < 0))
        {
            LevelMgr.Instance.OnChangeLevelStep(scoreDelta);
        }

        this.TryRefreshMainShopEntry();
        PlayerMgr.Instance.OnChangeScore();

        Dictionary<int, int> awardMap = new Dictionary<int, int>();
        this.AccumulateAwards(awardMap, this.date != null ? this.date.itemDatas : null);
        if (hasDoubleReward && this.date != null)
        {
            this.AccumulateAwards(awardMap, this.date.adBonusItemDatas);
        }

        int totalPassRewardNum = passRewardNum;
        if (hasDoubleReward &&
            this.date != null &&
            this.date.adPassRewardItemId == passRewardItemId &&
            this.date.adPassRewardNum > 0)
        {
            totalPassRewardNum += this.date.adPassRewardNum;
        }

        if (shouldPopupPassReward && passRewardItemId > 0 && totalPassRewardNum > 0)
        {
            int value;
            if (awardMap.TryGetValue(passRewardItemId, out value))
            {
                value -= totalPassRewardNum;
                if (value <= 0) awardMap.Remove(passRewardItemId);
                else awardMap[passRewardItemId] = value;
            }
        }

        foreach (KeyValuePair<int, int> kv in awardMap)
        {
            if (kv.Key <= 0 || kv.Value == 0)
            {
                continue;
            }

            PropMgr.Instance.OnChangeItemNum(kv.Key, kv.Value);
        }

        if (shouldPopupPassReward && passRewardItemId > 0 && totalPassRewardNum > 0)
        {
            List<PopupData.ItemStack> gains = PropMgr.Instance.OnChangeItemNumCollectGains(passRewardItemId, totalPassRewardNum);
            if (gains != null && gains.Count > 0)
            {
                PopupData popupData = new PopupData();
                popupData.tlile = "通关奖励";
                popupData.doc = "获得";
                popupData.gainItems = gains;
                popupData.okStr = "确定";
                popupData.cancelStr = "";
                FightSettlementPopupQueue.SetPendingPassReward(popupData);
            }
        }
    }

    private void RecordRewardItemPositions()
    {
        if (this.usingLegacyItems && this.legacyItems != null)
        {
            int count = Mathf.Min(this.shownItemDatas.Count, this.legacyItems.Length);
            for (int i = 0; i < count; i++)
            {
                if (this.legacyItems[i] == null || this.shownItemDatas[i] == null)
                {
                    continue;
                }

                this.shownItemDatas[i].pos = this.legacyItems[i].transform.position;
            }

            return;
        }

        int itemCount = Mathf.Min(this.shownItemDatas.Count, this.spawned.Count);
        for (int i = 0; i < itemCount; i++)
        {
            if (this.shownItemDatas[i] == null || this.spawned[i] == null)
            {
                continue;
            }

            this.shownItemDatas[i].pos = this.spawned[i].transform.position;
        }
    }

    private void AccumulateAwards(Dictionary<int, int> awardMap, Dictionary<int, BasePropListItemData> source)
    {
        if (awardMap == null || source == null)
        {
            return;
        }

        foreach (BasePropListItemData item in source.Values)
        {
            if (item == null || item.Ref == null)
            {
                continue;
            }

            int refId = item.Ref.id;
            if (refId <= 0 || item.num == 0 || refId == (int)EPlayerResourseType.Score)
            {
                continue;
            }

            if (awardMap.ContainsKey(refId)) awardMap[refId] += item.num;
            else awardMap[refId] = item.num;
        }
    }

    private void TryRefreshMainShopEntry()
    {
        try
        {
            var panels = PanelMgr.Instance != null ? PanelMgr.Instance.GetPanelList() : null;
            if (panels != null && panels.TryGetValue(PanelId.Main, out BasePanel panel) && panel != null)
            {
                MainView mainView = panel.View as MainView;
                if (mainView != null)
                {
                    mainView.RefreshShopEntryState();
                }
            }
        }
        catch
        {
        }
    }

    private void OnClickOk()
    {
        if (this.okClicked)
        {
            return;
        }

        this.okClicked = true;
        if (this.okButton != null)
        {
            this.okButton.interactable = false;
        }

        this.DebugCheckPanelMismatch("OnClickOk");
        this.DebugCheckDuplicateViews("OnClickOk");

        try
        {
            this.OnClose();
            if (this != null && this.gameObject != null && this.gameObject.activeSelf)
            {
                this.Hide();
            }
        }
        catch (Exception closeEx)
        {
            Debug.LogError($"[FightBalanceView] Pre-close settlement view failed, will continue flow. err={closeEx}");
        }

        try
        {
            switch (this.type)
            {
                case EFightBalanceType.Win:
                    if (DataReportMgr.Instance != null &&
                        FightMgr.Instance != null &&
                        FightMgr.Instance.data != null &&
                        FightMgr.Instance.data.enemyData != null &&
                        FightMgr.Instance.data.enemyData.levelRef != null)
                    {
                        LevelRef levelRef = FightMgr.Instance.data.enemyData.levelRef;
                        var levelProps = new Dictionary<string, object>
                        {
                            { "level", levelRef.level },
                            { "levelID", levelRef.id.ToString() }
                        };
                        DataReportMgr.Instance.TrackEvent("level_x", levelProps);
                        DataReportMgr.Instance.TrackEvent("pass_level_x", levelProps);
                    }

                    FightMgr.Instance.OnEndFight();
                    break;

                case EFightBalanceType.Out:
                    FightMgr.Instance.OnEndFight();
                    break;
            }

            PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);
            FightPoolMgr.Instance.ClearAll(true);
            PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);
            FightPoolMgr.Instance.ClearAll(true);
            FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(true);
            PanelMgr.Instance.DisposePanelIfExists(PanelId.Fight);

            PanelOpen.Main();

            if (this.type != EFightBalanceType.Out)
            {
                this.OnGainRewards();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[FightBalanceView] OnClickOk failed (type={this.type}), will force close settlement view. err={e}");
        }
        finally
        {
            try
            {
                this.OnClose();
                if (this != null && this.gameObject != null && this.gameObject.activeSelf)
                {
                    this.Hide();
                }
            }
            catch (Exception e2)
            {
                Debug.LogError($"[FightBalanceView] OnClose failed, fallback hide. err={e2}");
                try { this.Hide(); } catch { }
            }
        }
    }

    private void OnClickSettlementAd()
    {
        if (this.date == null || this.date.settlementAdApplied || this.type == EFightBalanceType.Out)
        {
            return;
        }

        if (this.type == EFightBalanceType.Fail && !this.CanShowFailSettlementAdButton())
        {
            return;
        }

        this.TrackSettlementAdEvent("fight_settlement_ad_click");

        AdMgr.AdBizSlot slot = this.type == EFightBalanceType.Win
            ? AdMgr.AdBizSlot.FightSettlementDoubleReward
            : AdMgr.AdBizSlot.FightSettlementWaiveFailScore;

        AdMgr.Instance.ShowRewardedAd(
            slot,
            this.ApplySettlementAdResult,
            err =>
            {
                this.TrackSettlementAdEvent("fight_settlement_ad_fail", err);
                PromptMgr.Instance.ShowRollPrompt(string.IsNullOrEmpty(err) ? "广告观看失败" : err);
            });
    }

    private void ApplySettlementAdResult()
    {
        // 广告回调可能晚于面板销毁（GM 强关等边缘路径），先做活性防御。
        if (this == null || !this.gameObject)
        {
            return;
        }

        if (this.date == null || this.date.settlementAdApplied)
        {
            return;
        }

        this.date.settlementAdApplied = true;
        this.date.adBonusItemDatas.Clear();
        this.date.adPassRewardItemId = 0;
        this.date.adPassRewardNum = 0;
        this.date.hideFailScoreVisual = false;

        if (this.type == EFightBalanceType.Win)
        {
            this.date.settlementAdType = EFightSettlementAdType.DoubleReward;
            this.BuildSettlementAdBonusItems();
        }
        else if (this.type == EFightBalanceType.Fail)
        {
            this.date.settlementAdType = EFightSettlementAdType.WaiveFailScore;
            this.date.hideFailScoreVisual = true;
        }
        else
        {
            this.date.settlementAdType = EFightSettlementAdType.None;
        }

        this.TrackSettlementAdEvent("fight_settlement_ad_success");
        this.RefreshItems(true);
        this.RefreshSettlementAdState(true);
        this.StartSettlementAdAutoClose();
    }

    /// <summary>
    /// 看广告结算：奖励动画播完后自动走一次“确定”关闭结算，玩家无需再点一次按钮。
    /// 面板被其他路径关闭时协程随对象失活自动停止；玩家提前点“确定”由 okClicked 幂等守卫兜住。
    /// </summary>
    private void StartSettlementAdAutoClose()
    {
        if (this.settlementAdAutoCloseRoutine != null)
        {
            this.StopCoroutine(this.settlementAdAutoCloseRoutine);
            this.settlementAdAutoCloseRoutine = null;
        }

        float delay = Mathf.Max(
            SettlementAdAutoCloseMinSeconds,
            this.CalcAdBonusAnimationDuration() + SettlementAdAutoCloseBufferSeconds);
        this.settlementAdAutoCloseRoutine = StartCoroutine(this.AutoCloseAfterAdReward(delay));
    }

    private float CalcAdBonusAnimationDuration()
    {
        if (this.date == null || this.date.settlementAdType != EFightSettlementAdType.DoubleReward)
        {
            return 0f;
        }

        // 错峰按条目下标计算，时长取决于最后一个动画项的下标，而非动画项计数。
        int lastAnimatedIndex = -1;
        for (int i = 0; i < this.shownItemDatas.Count; i++)
        {
            if (this.ShouldAnimateBonusItem(this.shownItemDatas[i]))
            {
                lastAnimatedIndex = i;
            }
        }

        if (lastAnimatedIndex < 0)
        {
            return 0f;
        }

        return lastAnimatedIndex * AdBonusItemStaggerSeconds + AdBonusItemPopSeconds + AdBonusItemSettleSeconds;
    }

    private System.Collections.IEnumerator AutoCloseAfterAdReward(float delay)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, delay));
        if (this.okClicked || this.date == null || !this.date.settlementAdApplied)
        {
            yield break;
        }
        this.OnClickOk();
    }

    private bool HasVisibleFailScoreItem()
    {
        if (this.date == null || this.date.score == null || this.date.score.num >= 0)
        {
            return false;
        }

        for (int i = 0; i < this.shownItemDatas.Count; i++)
        {
            if (this.IsNegativeScoreItem(this.shownItemDatas[i]))
            {
                return true;
            }
        }
        
        return false;
    }

    private void BuildSettlementAdBonusItems()
    {
        if (this.date == null || this.date.itemDatas == null || this.date.adBonusItemDatas == null)
        {
            return;
        }

        foreach (BasePropListItemData item in this.date.itemDatas.Values)
        {
            if (item == null || item.Ref == null || item.num <= 0)
            {
                continue;
            }

            bool isScore = item.Ref.id == (int)EPlayerResourseType.Score;
            bool isGold = item.Ref.id == (int)EPlayerResourseType.Gold;
            bool isFragment = item.Ref.isFragment == 1;
            bool isPassReward = this.date.passRewardItemId > 0 && item.Ref.id == this.date.passRewardItemId;
            if (!isScore && !isGold && !isFragment && !isPassReward)
            {
                continue;
            }

            FightBalanceItemData bonus = new FightBalanceItemData();
            bonus.type = item.type;
            bonus.num = item.num;
            bonus.SetRef(item.Ref);
            this.date.adBonusItemDatas[item.Ref.id] = bonus;
        }

        if (this.date.passRewardItemId > 0 && this.date.passRewardNum > 0)
        {
            this.date.adPassRewardItemId = this.date.passRewardItemId;
            this.date.adPassRewardNum = this.date.passRewardNum;
        }
    }

    protected override void OnClose()
    {
        base.OnClose();
    }

    private void BindButtonHandlers()
    {
        if (this.okButton != null)
        {
            this.okButton.onClick.RemoveListener(this.OnClickOk);
            this.okButton.onClick.AddListener(this.OnClickOk);
        }

        if (this.settlementAdButton != null)
        {
            this.settlementAdButton.onClick.RemoveListener(this.OnClickSettlementAd);
            this.settlementAdButton.onClick.AddListener(this.OnClickSettlementAd);
            TencentAdPlacementVisibility.Bind(this.settlementAdButton,
                this.type == EFightBalanceType.Win ? AdMgr.AdBizSlot.FightSettlementDoubleReward : AdMgr.AdBizSlot.FightSettlementWaiveFailScore);
        }
    }

    private void TryBindRefs()
    {
        if (this.okButton == null)
        {
            Transform t = this.transform.Find("bottom/cancelBtn");
            if (t != null) this.okButton = t.GetComponent<Button>();
        }

        if (this.settlementAdButton == null)
        {
            Transform t = this.transform.Find("bottom/adBtn");
            if (t != null) this.settlementAdButton = t.GetComponent<Button>();
        }

        if (this.settlementAdButtonTmpText == null && this.settlementAdButton != null)
        {
            this.settlementAdButtonTmpText = this.settlementAdButton.GetComponentInChildren<TMP_Text>(true);
        }

        if (this.settlementAdButtonGrayGroup == null && this.settlementAdButton != null)
        {
            this.settlementAdButtonGrayGroup = this.settlementAdButton.GetComponent<UIGrayGroup>();
        }

        if (this.itemsContent == null)
        {
            Transform t = this.transform.Find("InfoBox/Box");
            if (t != null) this.itemsContent = t;
        }

        if (this.itemsRoot == null && this.itemsContent != null)
        {
            this.itemsRoot = this.itemsContent.gameObject;
        }

        if (this.legacyItems == null && this.itemsContent != null)
        {
            this.legacyItems = this.itemsContent.GetComponentsInChildren<FightBalanceItem>(true);
        }

        if (this.winRoot == null || this.failRoot == null)
        {
            Transform head = this.transform.Find("Head");
            if (head != null)
            {
                if (this.winRoot == null)
                {
                    Transform t = head.Find("win");
                    if (t != null) this.winRoot = t.gameObject;
                }

                if (this.failRoot == null)
                {
                    Transform t = head.Find("failed");
                    if (t != null) this.failRoot = t.gameObject;
                }
            }
        }
    }

    private void EnsurePool(int needCount)
    {
        while (this.spawned.Count < needCount)
        {
            ItemNodeView node = Instantiate(this.itemTemplate, this.itemsContent);
            node.gameObject.SetActive(false);
            this.spawned.Add(node);
        }
    }

    private void HideSpawned()
    {
        for (int i = 0; i < this.spawned.Count; i++)
        {
            if (this.spawned[i] != null)
            {
                this.spawned[i].gameObject.SetActive(false);
            }
        }
    }

    private void HideLegacyItems()
    {
        if (this.legacyItems == null)
        {
            return;
        }

        for (int i = 0; i < this.legacyItems.Length; i++)
        {
            if (this.legacyItems[i] != null)
            {
                this.legacyItems[i].Hide();
            }
        }
    }

    private void SetActiveSafe(GameObject go, bool active)
    {
        if (go != null)
        {
            go.SetActive(active);
        }
    }

    private void DebugCheckPanelMismatch(string from)
    {
        try
        {
            bool panelExists = false;
            int panelViewId = 0;
            bool panelViewActive = false;
            if (PanelMgr.Instance != null)
            {
                var panels = PanelMgr.Instance.GetPanelList();
                if (panels != null && panels.TryGetValue(PanelId.FightBalance, out BasePanel panel) && panel != null)
                {
                    panelExists = true;
                    if (panel.View != null)
                    {
                        panelViewId = panel.View.GetInstanceID();
                        panelViewActive = panel.View.gameObject != null && panel.View.gameObject.activeInHierarchy;
                    }
                }
            }

            if (!panelExists || panelViewId != this.GetInstanceID())
            {
                Debug.LogWarning(
                    $"[FightBalanceView] Panel mismatch from={from}, panelExists={panelExists}, " +
                    $"panelViewId={panelViewId}, thisId={this.GetInstanceID()}, " +
                    $"panelViewActive={panelViewActive}, thisActive={this.gameObject.activeInHierarchy}, view={this.name}");
            }
        }
        catch
        {
        }
    }

    private void DebugCheckDuplicateViews(string from)
    {
        try
        {
            FightBalanceView[] all = Resources.FindObjectsOfTypeAll<FightBalanceView>();
            if (all == null || all.Length <= 1)
            {
                return;
            }

            List<FightBalanceView> sceneViews = null;
            for (int i = 0; i < all.Length; i++)
            {
                FightBalanceView view = all[i];
                if (view == null || view.gameObject == null || !view.gameObject.scene.IsValid())
                {
                    continue;
                }

                if (sceneViews == null)
                {
                    sceneViews = new List<FightBalanceView>(4);
                }

                sceneViews.Add(view);
            }

            if (sceneViews == null || sceneViews.Count <= 1)
            {
                return;
            }

            StringBuilder sb = new StringBuilder(256);
            sb.Append($"[FightBalanceView] Duplicate instances detected from={from}, count={sceneViews.Count}\n");
            for (int i = 0; i < sceneViews.Count; i++)
            {
                FightBalanceView view = sceneViews[i];
                if (view == null || view.gameObject == null)
                {
                    continue;
                }

                string sceneName = view.gameObject.scene.IsValid() ? view.gameObject.scene.name : "<invalid>";
                sb.Append($"  idx={i}, id={view.GetInstanceID()}, active={view.gameObject.activeInHierarchy}, ");
                sb.Append($"self={view.gameObject.activeSelf}, panelId={view.panelId}, scene={sceneName}, ");
                sb.Append($"root={view.transform.root.name}, path={GetHierarchyPath(view.transform)}\n");
            }

            Debug.LogWarning(sb.ToString());
        }
        catch
        {
        }
    }

    private static string GetHierarchyPath(Transform t)
    {
        if (t == null)
        {
            return "<null>";
        }

        StringBuilder sb = new StringBuilder(64);
        sb.Append(t.name);
        while (t.parent != null)
        {
            t = t.parent;
            sb.Insert(0, t.name + "/");
        }

        return sb.ToString();
    }

    private bool ShouldHideFailScoreItem(BasePropListItemData item)
    {
        return this.type == EFightBalanceType.Fail &&
               this.date != null &&
               this.date.settlementAdApplied &&
               this.date.settlementAdType == EFightSettlementAdType.WaiveFailScore &&
               this.IsNegativeScoreItem(item);
    }

    private bool CanShowFailSettlementAdButton()
    {
        return this.type == EFightBalanceType.Fail &&
               this.date != null &&
               this.date.score != null &&
               this.date.score.num < 0 &&
               !(this.date.settlementAdApplied && this.date.settlementAdType == EFightSettlementAdType.WaiveFailScore);
    }

    private bool ShouldAnimateBonusItem(BasePropListItemData item)
    {
        return item != null &&
               item.Ref != null &&
               this.animatedAdBonusItemIds.Contains(item.Ref.id);
    }

    private void TrackSettlementAdEvent(string eventName, string error = null)
    {
        if (DataReportMgr.Instance == null || string.IsNullOrEmpty(eventName))
        {
            return;
        }

        Dictionary<string, object> props = new Dictionary<string, object>
        {
            { "entry_type", this.GetSettlementAdEntryType() },
            { "battle_result", this.type == EFightBalanceType.Win ? "win" : "fail" },
            { "level", this.GetCurrentLevelForTrack() },
            { "score_delta", this.date != null && this.date.score != null ? this.date.score.num : 0 },
            { "ad_applied", this.date != null && this.date.settlementAdApplied ? 1 : 0 },
        };

        if (!string.IsNullOrEmpty(error))
        {
            props["error"] = error;
        }

        DataReportMgr.Instance.TrackEvent(eventName, props);
    }

    private string GetSettlementAdEntryType()
    {
        if (this.type == EFightBalanceType.Win)
        {
            return "double_reward";
        }

        if (this.type == EFightBalanceType.Fail)
        {
            return "waive_fail_score";
        }

        return "unknown";
    }

    private int GetCurrentLevelForTrack()
    {
        try
        {
            if (FightMgr.Instance != null &&
                FightMgr.Instance.data != null &&
                FightMgr.Instance.data.enemyData != null &&
                FightMgr.Instance.data.enemyData.levelRef != null)
            {
                return FightMgr.Instance.data.enemyData.levelRef.level;
            }
        }
        catch
        {
        }

        return 0;
    }
}
