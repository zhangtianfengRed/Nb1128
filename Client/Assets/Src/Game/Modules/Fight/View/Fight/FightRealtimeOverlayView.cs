using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FightRealtimeOverlayView : BaseUI
{
    private const float HideDelaySeconds = 1f;
    private const bool EnableDamageStatisticsPanel = false;
    private const bool EnableCounterRelationPanel = true;
    private const bool EnableCounterRelationTips = true;
    private const string DamageStatisticsPanelRootName = "FightRealtimeOverlay/DamageStatisticsPanelAnchor";
    private const string CounterRelationPanelRootName = "FightRealtimeOverlay/CounterRelationPanelAnchor";
    private const string DamageStatisticsPanelPath = "Prefab/Fight/Statistics/FightDamageStatisticsPanel";
    private const string CounterRelationPanelPath = "Prefab/Fight/Relation/FightCounterRelationPanel";
    private const string CounterRelationTipPath = "Prefab/Fight/Relation/FightCounterRelationTip";
    private const string FightCounterSpriteRoot = "GUI/Icon/Com/FightCounter/";
    private const string FallbackStatisticsTitle = "伤害统计";
    private const string FallbackTotalDamageLabel = "总伤害";
    private const string FallbackAverageDamageLabel = "平均伤害";
    private const string FallbackEmptyDamageLabel = "暂无伤害";

    public static FightRealtimeOverlayView Instance { get; private set; }

    private Transform fightUiRoot;
    private FightDamageStatisticsPanel damageStatisticsPanel;
    private FightCounterRelationPanel counterRelationPanel;
    private readonly Dictionary<int, FightCounterRelationTip> relationTips = new Dictionary<int, FightCounterRelationTip>();
    private float hideCounterTipsAt = -1f;
    private bool warnedMissingStatisticsPrefab;
    private bool warnedMissingRelationPanelPrefab;
    private bool warnedMissingRelationTipPrefab;
    private bool warnedMissingDamageStatisticsRoot;
    private bool warnedMissingCounterRelationRoot;
    private bool subscribedGarbageTime;

    public override void Init()
    {
        base.Init();
        Instance = this;
        this.fightUiRoot = this.transform;
        this.HideDamageStatisticsPanelStatic();
    }

    public void BindFightUiRoot(Transform root)
    {
        this.fightUiRoot = root;
    }

    private void OnDestroy()
    {
        this.UnsubscribeGarbageTime();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public override void Show()
    {
        base.Show();
        this.SubscribeGarbageTime();
        this.EnsurePanels();
        this.damageStatisticsPanel?.Show();
        this.counterRelationPanel?.Show();
        this.HideDamageStatisticsPanelStatic();
    }

    public override void Hide()
    {
        this.UnsubscribeGarbageTime();
        this.HideCounterRelationsImmediate();
        this.damageStatisticsPanel?.Hide();
        this.counterRelationPanel?.Hide();
        this.HideDamageStatisticsPanelStatic();
        base.Hide();
    }

    public void OnStartArrange()
    {
        this.SubscribeGarbageTime();
        this.EnsurePanels();
        this.damageStatisticsPanel?.Show();
        this.counterRelationPanel?.Show();
        this.damageStatisticsPanel?.ApplyDefaultExpanded(false);
        this.counterRelationPanel?.ApplyDefaultExpanded(false);
        this.HideDamageStatisticsPanelStatic();
        this.HideCounterRelationsImmediate();
    }

    public void OnStartFight()
    {
        this.SubscribeGarbageTime();
        this.EnsurePanels();
        this.damageStatisticsPanel?.Show();
        this.counterRelationPanel?.Show();
        this.HideDamageStatisticsPanelStatic();
        this.HideCounterRelationsImmediate();
        if (FightMgr.Instance != null && FightMgr.Instance.HasGarbageTimeTriggered)
        {
            this.OnGarbageTimeTriggered();
        }
    }

    public void OnEndFight()
    {
        this.HideCounterRelationsImmediate();
        this.damageStatisticsPanel?.ResetBattleState(false);
        this.counterRelationPanel?.ResetBattleState(false);
        this.damageStatisticsPanel?.Hide();
        this.counterRelationPanel?.Hide();
        this.HideDamageStatisticsPanelStatic();
        this.UnsubscribeGarbageTime();
    }

    public void ShowCounterRelationsForRoles(List<Solider> roles)
    {
        if (!EnableCounterRelationTips)
        {
            return;
        }

        this.hideCounterTipsAt = -1f;

        if (GameUI.Instance == null || GameUI.Instance.sceneTip == null || roles == null || roles.Count == 0 || SoliderMgr.Instance == null || FightMgr.Instance == null || FightMgr.Instance.data == null)
        {
            this.HideCounterRelationsImmediate();
            return;
        }

        Solider sourceRole = this.GetRepresentativeRole(roles);
        if (sourceRole == null || sourceRole.ItemData == null || sourceRole.ItemData.Ref == null)
        {
            this.HideCounterRelationsImmediate();
            return;
        }

        int sourceType = sourceRole.ItemData.Ref.soliderType;
        if (!FightCounterAddressables.TryGetIconKeyByUnitType(sourceType, out _, out string sourceIconKey))
        {
            this.HideCounterRelationsImmediate();
            return;
        }

        HashSet<int> activeTipIds = new HashSet<int>();
        FightCounterRelationTip selfTip = this.GetOrCreateRelationTip(sourceRole.GetInstanceID());
        if (selfTip != null)
        {
            selfTip.BindSingleIcon(sourceRole, sourceRole.ItemData != null ? sourceRole.ItemData.bgItemData : null, sourceIconKey);
            activeTipIds.Add(sourceRole.GetInstanceID());
        }

        List<Solider> enemies = this.CollectEnemySquadRepresentatives(FightMgr.Instance.data.livingsB);
        for (int i = 0; i < enemies.Count; i++)
        {
            Solider enemy = enemies[i];
            if (enemy == null || enemy.ItemData == null || enemy.ItemData.Ref == null)
            {
                continue;
            }

            int enemyType = enemy.ItemData.Ref.soliderType;
            if (!FightCounterAddressables.TryGetIconKeyByUnitType(enemyType, out _, out string enemyIconKey))
            {
                continue;
            }

            float sourceAdvantage = SoliderMgr.Instance.GetRelationValue(sourceType, enemyType);
            float enemyAdvantage = SoliderMgr.Instance.GetRelationValue(enemyType, sourceType);
            if (sourceAdvantage <= 0f && enemyAdvantage <= 0f)
            {
                continue;
            }

            FightCounterRelationTip tip = this.GetOrCreateRelationTip(enemy.GetInstanceID());
            if (tip == null)
            {
                continue;
            }

            bool sourceHasAdvantage = sourceAdvantage > 0f;
            string leftIconKey = sourceHasAdvantage ? sourceIconKey : enemyIconKey;
            string rightIconKey = sourceHasAdvantage ? enemyIconKey : sourceIconKey;
            tip.BindRelation(
                enemy,
                enemy.ItemData != null ? enemy.ItemData.bgItemData : null,
                leftIconKey,
                rightIconKey,
                sourceHasAdvantage);
            activeTipIds.Add(enemy.GetInstanceID());
        }

        this.RemoveInactiveTips(activeTipIds);
    }

    public void HideCounterRelationsDelayed()
    {
        if (!EnableCounterRelationTips)
        {
            return;
        }

        this.hideCounterTipsAt = Time.unscaledTime + HideDelaySeconds;
    }

    public void HideCounterRelationsImmediate()
    {
        if (!EnableCounterRelationTips)
        {
            return;
        }

        this.hideCounterTipsAt = -1f;
        if (this.relationTips.Count == 0)
        {
            return;
        }

        foreach (FightCounterRelationTip tip in this.relationTips.Values)
        {
            if (tip != null)
            {
                tip.Dispose();
            }
        }

        this.relationTips.Clear();
    }

    private void Update()
    {
        if (this.hideCounterTipsAt > 0f && Time.unscaledTime >= this.hideCounterTipsAt)
        {
            this.HideCounterRelationsImmediate();
        }

        if (this.relationTips.Count == 0)
        {
            return;
        }

        List<int> invalidIds = null;
        foreach (var pair in this.relationTips)
        {
            FightCounterRelationTip tip = pair.Value;
            if (tip == null || !tip.RefreshPosition())
            {
                if (invalidIds == null)
                {
                    invalidIds = new List<int>();
                }

                invalidIds.Add(pair.Key);
            }
        }

        if (invalidIds == null)
        {
            return;
        }

        for (int i = 0; i < invalidIds.Count; i++)
        {
            int id = invalidIds[i];
            if (this.relationTips.TryGetValue(id, out FightCounterRelationTip tip) && tip != null)
            {
                tip.Dispose();
            }

            this.relationTips.Remove(id);
        }
    }

    private void OnGarbageTimeTriggered()
    {
        this.damageStatisticsPanel?.ApplyDefaultExpanded(true);
        this.counterRelationPanel?.ApplyDefaultExpanded(false);
        this.HideDamageStatisticsPanelStatic();
    }

    private void SubscribeGarbageTime()
    {
        if (this.subscribedGarbageTime || FightMgr.Instance == null)
        {
            return;
        }

        FightMgr.Instance.GarbageTimeTriggered += this.OnGarbageTimeTriggered;
        this.subscribedGarbageTime = true;
    }

    private void UnsubscribeGarbageTime()
    {
        if (!this.subscribedGarbageTime || FightMgr.Instance == null)
        {
            return;
        }

        FightMgr.Instance.GarbageTimeTriggered -= this.OnGarbageTimeTriggered;
        this.subscribedGarbageTime = false;
    }

    private void EnsurePanels()
    {
        this.EnsureDamageStatisticsPanel();
        this.EnsureCounterRelationPanel();
    }

    private void EnsureDamageStatisticsPanel()
    {
        if (!EnableDamageStatisticsPanel)
        {
            this.HideDamageStatisticsPanelStatic();
            return;
        }

        if (this.damageStatisticsPanel != null)
        {
            return;
        }

        Transform panelParent = this.ResolvePanelParent(DamageStatisticsPanelRootName, ref this.warnedMissingDamageStatisticsRoot);
        GameObject panelObject = this.FindExistingPanelObject(panelParent, "FightDamageStatisticsPanel");
        if (panelObject == null)
        {
            panelObject = this.InstantiateOptionalPrefab(DamageStatisticsPanelPath, panelParent, ref this.warnedMissingStatisticsPrefab);
        }
        if (panelObject == null)
        {
            panelObject = this.CreateFallbackStatisticsPanel(panelParent);
        }
        if (panelObject == null)
        {
            return;
        }

        this.damageStatisticsPanel = panelObject.GetComponent<FightDamageStatisticsPanel>();
        if (this.damageStatisticsPanel == null)
        {
            this.damageStatisticsPanel = panelObject.AddComponent<FightDamageStatisticsPanel>();
        }

        this.damageStatisticsPanel.Init();
        this.damageStatisticsPanel.ResetBattleState(false);
        this.damageStatisticsPanel.Hide();
    }

    private void EnsureCounterRelationPanel()
    {
        if (!EnableCounterRelationPanel)
        {
            return;
        }

        if (this.counterRelationPanel != null)
        {
            return;
        }

        Transform panelParent = this.ResolvePanelParent(CounterRelationPanelRootName, ref this.warnedMissingCounterRelationRoot);
        GameObject panelObject = this.FindExistingPanelObject(panelParent, "FightCounterRelationPanel");
        if (panelObject == null)
        {
            panelObject = this.InstantiateOptionalPrefab(CounterRelationPanelPath, panelParent, ref this.warnedMissingRelationPanelPrefab);
        }
        if (panelObject == null)
        {
            panelObject = this.CreateFallbackCounterRelationPanel(panelParent);
        }
        if (panelObject == null)
        {
            return;
        }

        this.counterRelationPanel = panelObject.GetComponent<FightCounterRelationPanel>();
        if (this.counterRelationPanel == null)
        {
            this.counterRelationPanel = panelObject.AddComponent<FightCounterRelationPanel>();
        }

        this.counterRelationPanel.Init();
        this.counterRelationPanel.ResetBattleState(false);
        this.counterRelationPanel.Hide();
    }

    private FightCounterRelationTip GetOrCreateRelationTip(int key)
    {
        if (!EnableCounterRelationTips)
        {
            return null;
        }

        if (this.relationTips.TryGetValue(key, out FightCounterRelationTip existing) && existing != null)
        {
            return existing;
        }

        if (GameUI.Instance == null || GameUI.Instance.sceneTip == null)
        {
            return null;
        }

        GameObject tipObject = this.InstantiateOptionalPrefab(CounterRelationTipPath, GameUI.Instance.sceneTip.transform, ref this.warnedMissingRelationTipPrefab);
        if (tipObject == null)
        {
            tipObject = this.CreateFallbackRelationTip();
        }
        if (tipObject == null)
        {
            return null;
        }

        FightCounterRelationTip tip = tipObject.GetComponent<FightCounterRelationTip>();
        if (tip == null)
        {
            tip = tipObject.AddComponent<FightCounterRelationTip>();
        }

        tip.Init();
        this.relationTips[key] = tip;
        return tip;
    }

    private void RemoveInactiveTips(HashSet<int> activeTipIds)
    {
        if (this.relationTips.Count == 0)
        {
            return;
        }

        List<int> removeIds = null;
        foreach (int key in this.relationTips.Keys)
        {
            if (activeTipIds.Contains(key))
            {
                continue;
            }

            if (removeIds == null)
            {
                removeIds = new List<int>();
            }

            removeIds.Add(key);
        }

        if (removeIds == null)
        {
            return;
        }

        for (int i = 0; i < removeIds.Count; i++)
        {
            int id = removeIds[i];
            if (this.relationTips.TryGetValue(id, out FightCounterRelationTip tip) && tip != null)
            {
                tip.Dispose();
            }

            this.relationTips.Remove(id);
        }
    }

    private GameObject InstantiateOptionalPrefab(string path, Transform parent, ref bool warnedMissing)
    {
        GameObject prefab = ResMgr.Instance != null ? ResMgr.Instance.GetAssetCache<GameObject>(path) : null;
        if (prefab == null)
        {
            if (!warnedMissing)
            {
                warnedMissing = true;
                Debug.LogWarning($"[FightRealtimeOverlayView] Missing prefab: {path}, using runtime fallback.");
            }

            return null;
        }

        if (parent == null)
        {
            return null;
        }

        GameObject obj = Object.Instantiate(prefab, parent, false);
        obj.name = prefab.name;
        return obj;
    }

    private GameObject FindExistingPanelObject(Transform parent, string panelName)
    {
        if (parent == null)
        {
            return null;
        }

        if (parent.name == panelName)
        {
            return parent.gameObject;
        }

        Transform child = parent.Find(panelName);
        if (child != null)
        {
            return child.gameObject;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform current = parent.GetChild(i);
            if (current != null && current.name == panelName)
            {
                return current.gameObject;
            }
        }

        return null;
    }

    private GameObject CreateFallbackStatisticsPanel(Transform parent)
    {
        GameObject root = new GameObject("FightDamageStatisticsPanel", typeof(RectTransform));
        if (parent == null)
        {
            Object.Destroy(root);
            return null;
        }

        root.transform.SetParent(parent, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 0.5f);
        rootRect.anchorMax = new Vector2(0f, 0.5f);
        rootRect.pivot = new Vector2(0f, 0.5f);
        rootRect.anchoredPosition = new Vector2(24f, -40f);
        rootRect.sizeDelta = new Vector2(580f, 420f);

        GameObject bodyObject = new GameObject("BodyRoot", typeof(RectTransform), typeof(Image));
        bodyObject.transform.SetParent(root.transform, false);
        RectTransform bodyRect = bodyObject.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0.5f);
        bodyRect.anchorMax = new Vector2(0f, 0.5f);
        bodyRect.pivot = new Vector2(0f, 0.5f);
        bodyRect.anchoredPosition = Vector2.zero;
        bodyRect.sizeDelta = new Vector2(524f, 136f);
        Image bodyImage = bodyObject.GetComponent<Image>();
        bodyImage.sprite = this.LoadSprite("img_shtj_di");
        bodyImage.type = Image.Type.Sliced;
        bodyImage.color = bodyImage.sprite == null ? new Color(0f, 0f, 0f, 0.45f) : Color.white;

        Button foldButton = this.CreateButton(root.transform, "FoldBtn", string.Empty, new Vector2(536f, 0f), new Vector2(68f, 60f), this.LoadSprite("img_btn_ch"));
        RectTransform foldRect = foldButton.transform as RectTransform;
        if (foldRect != null)
        {
            foldRect.anchorMin = new Vector2(0f, 0.5f);
            foldRect.anchorMax = new Vector2(0f, 0.5f);
            foldRect.pivot = new Vector2(0.5f, 0.5f);
        }

        this.CreateText(bodyObject.transform, "Title", FallbackStatisticsTitle, new Vector2(24f, -10f), new Vector2(180f, 36f), 28, TextAlignmentOptions.Left);
        this.CreateButton(bodyObject.transform, "TotalBtn", FallbackTotalDamageLabel, new Vector2(24f, -48f), new Vector2(130f, 34f), null);
        this.CreateButton(bodyObject.transform, "AverageBtn", FallbackAverageDamageLabel, new Vector2(166f, -48f), new Vector2(130f, 34f), null);

        GameObject listObject = new GameObject("ListRoot", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        listObject.transform.SetParent(bodyObject.transform, false);
        RectTransform listRect = listObject.GetComponent<RectTransform>();
        listRect.anchorMin = new Vector2(0f, 1f);
        listRect.anchorMax = new Vector2(0f, 1f);
        listRect.pivot = new Vector2(0f, 1f);
        listRect.anchoredPosition = new Vector2(24f, -88f);
        listRect.sizeDelta = new Vector2(430f, 32f);

        VerticalLayoutGroup layout = listObject.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 4f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        ContentSizeFitter fitter = listObject.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject template = new GameObject("ItemTemplate", typeof(RectTransform), typeof(LayoutElement));
        template.transform.SetParent(listObject.transform, false);
        LayoutElement templateLayout = template.GetComponent<LayoutElement>();
        templateLayout.minHeight = 28f;
        template.SetActive(false);
        this.CreateText(template.transform, "Text", string.Empty, Vector2.zero, new Vector2(430f, 28f), 24, TextAlignmentOptions.Left);

        TextMeshProUGUI empty = this.CreateText(bodyObject.transform, "EmptyText", FallbackEmptyDamageLabel, new Vector2(24f, -92f), new Vector2(430f, 28f), 22, TextAlignmentOptions.Left);
        empty.color = new Color(1f, 1f, 1f, 0.75f);
        bodyObject.SetActive(false);

        return root;
    }

    private GameObject CreateFallbackCounterRelationPanel(Transform parent)
    {
        GameObject root = new GameObject("FightCounterRelationPanel", typeof(RectTransform));
        if (parent == null)
        {
            Object.Destroy(root);
            return null;
        }

        root.transform.SetParent(parent, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(1f, 0f);
        rootRect.anchorMax = new Vector2(1f, 0f);
        rootRect.pivot = new Vector2(1f, 0f);
        rootRect.anchoredPosition = new Vector2(-24f, 24f);
        rootRect.sizeDelta = new Vector2(380f, 395f);

        Button foldButton = this.CreateButton(root.transform, "FoldBtn", string.Empty, new Vector2(-34f, 40f), new Vector2(68f, 78f), Resources.Load<Sprite>("GUI/Fight/HandDrawnBattle/CounterButton"));
        RectTransform foldRect = foldButton.transform as RectTransform;
        if (foldRect != null)
        {
            foldRect.anchorMin = new Vector2(1f, 0f);
            foldRect.anchorMax = new Vector2(1f, 0f);
            foldRect.pivot = new Vector2(0.5f, 0.5f);
        }

        GameObject bodyObject = new GameObject("BodyRoot", typeof(RectTransform));
        bodyObject.transform.SetParent(root.transform, false);
        RectTransform bodyRect = bodyObject.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(1f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 0f);
        bodyRect.pivot = new Vector2(1f, 0f);
        bodyRect.anchoredPosition = Vector2.zero;
        bodyRect.sizeDelta = new Vector2(294f, 395f);

        GameObject bgObject = new GameObject("Bg", typeof(RectTransform), typeof(Image));
        bgObject.transform.SetParent(bodyObject.transform, false);
        RectTransform bgRect = bgObject.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0.5f, 0.5f);
        bgRect.anchorMax = new Vector2(0.5f, 0.5f);
        bgRect.pivot = new Vector2(0.5f, 0.5f);
        bgRect.anchoredPosition = Vector2.zero;
        bgRect.sizeDelta = new Vector2(294f, 395f);
        Image bgImage = bgObject.GetComponent<Image>();
        bgImage.sprite = this.LoadSprite("img_gjgx_db");
        bgImage.color = bgImage.sprite == null ? new Color(0f, 0f, 0f, 0.45f) : Color.white;
        bodyObject.SetActive(false);

        return root;
    }

    private Transform ResolvePanelParent(string staticNodeName, ref bool warnedMissing)
    {
        Transform staticParent = this.FindOverlayNode(staticNodeName);
        if (staticParent != null)
        {
            return staticParent;
        }

        if (!warnedMissing)
        {
            warnedMissing = true;
            Debug.LogWarning($"[FightRealtimeOverlayView] Missing static overlay node: {staticNodeName}, fallback to sceneTip.");
        }

        if (GameUI.Instance != null && GameUI.Instance.sceneTip != null)
        {
            return GameUI.Instance.sceneTip.transform;
        }

        return null;
    }

    private Transform FindOverlayNode(string nodeName)
    {
        Transform root = this.fightUiRoot != null ? this.fightUiRoot : this.transform;
        if (root == null)
        {
            return null;
        }

        Transform node = root.Find(nodeName);
        if (node != null)
        {
            return node;
        }

        return null;
    }

    private void HideDamageStatisticsPanelStatic()
    {
        Transform node = this.FindOverlayNode("FightRealtimeOverlay/DamageStatisticsPanelAnchor");
        if (node != null)
        {
            node.gameObject.SetActive(false);
        }
    }

    private GameObject CreateFallbackRelationTip()
    {
        GameObject root = new GameObject("FightCounterRelationTip", typeof(RectTransform));
        root.transform.SetParent(GameUI.Instance.sceneTip.transform, false);
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(160f, 40f);

        GameObject atkIcon = new GameObject("AtkIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        atkIcon.transform.SetParent(root.transform, false);
        RectTransform atkRect = atkIcon.GetComponent<RectTransform>();
        atkRect.anchorMin = new Vector2(0f, 0.5f);
        atkRect.anchorMax = new Vector2(0f, 0.5f);
        atkRect.pivot = new Vector2(0f, 0.5f);
        atkRect.anchoredPosition = new Vector2(0f, 0f);
        atkRect.sizeDelta = new Vector2(40f, 40f);

        TextMeshProUGUI green = this.CreateText(root.transform, "CounterGreenText", "克", new Vector2(50f, -2f), new Vector2(24f, 36f), 24, TextAlignmentOptions.Center);
        green.color = new Color(0.35f, 1f, 0.45f, 1f);
        green.gameObject.SetActive(false);

        TextMeshProUGUI red = this.CreateText(root.transform, "CounterRedText", "克", new Vector2(50f, -2f), new Vector2(24f, 36f), 24, TextAlignmentOptions.Center);
        red.color = new Color(1f, 0.35f, 0.35f, 1f);
        red.gameObject.SetActive(false);

        GameObject defIcon = new GameObject("DefIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        defIcon.transform.SetParent(root.transform, false);
        RectTransform defRect = defIcon.GetComponent<RectTransform>();
        defRect.anchorMin = new Vector2(0f, 0.5f);
        defRect.anchorMax = new Vector2(0f, 0.5f);
        defRect.pivot = new Vector2(0f, 0.5f);
        defRect.anchoredPosition = new Vector2(80f, 0f);
        defRect.sizeDelta = new Vector2(40f, 40f);
        return root;
    }

    private Solider GetRepresentativeRole(List<Solider> roles)
    {
        if (roles == null)
        {
            return null;
        }

        for (int i = 0; i < roles.Count; i++)
        {
            Solider role = roles[i];
            if (role == null || role.State == EFightRoleState.Die || role.ItemData == null || role.ItemData.Ref == null)
            {
                continue;
            }

            return role;
        }

        return null;
    }

    private List<Solider> CollectEnemySquadRepresentatives(List<BaseLiving> livings)
    {
        List<Solider> result = new List<Solider>();
        if (livings == null)
        {
            return result;
        }

        Dictionary<FightBgItemData, Solider> squads = new Dictionary<FightBgItemData, Solider>();
        for (int i = 0; i < livings.Count; i++)
        {
            Solider enemy = livings[i] as Solider;
            if (enemy == null || enemy.State == EFightRoleState.Die || enemy.ItemData == null || enemy.ItemData.Ref == null)
            {
                continue;
            }

            FightBgItemData bgItemData = enemy.ItemData.bgItemData;
            if (bgItemData == null)
            {
                result.Add(enemy);
                continue;
            }

            if (!squads.ContainsKey(bgItemData))
            {
                squads.Add(bgItemData, enemy);
            }
        }

        foreach (Solider enemy in squads.Values)
        {
            result.Add(enemy);
        }

        return result;
    }

    private Sprite LoadSprite(string spriteName)
    {
        return Resources.Load<Sprite>(FightCounterSpriteRoot + spriteName);
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string content, Vector2 anchoredPos, Vector2 size, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        if (TMP_Settings.defaultFontAsset != null)
        {
            text.font = TMP_Settings.defaultFontAsset;
        }

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string content, Vector2 anchoredPos, Vector2 size, Sprite sprite)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = sprite;
        image.color = sprite == null ? new Color(1f, 1f, 1f, 0.18f) : Color.white;
        image.type = sprite == null ? Image.Type.Simple : Image.Type.Sliced;

        if (!string.IsNullOrEmpty(content))
        {
            TextMeshProUGUI text = this.CreateText(buttonObject.transform, "Text", content, Vector2.zero, size, 20, TextAlignmentOptions.Center);
            RectTransform textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = Vector2.zero;
        }

        return buttonObject.GetComponent<Button>();
    }
}

public class FightCounterRelationPanel : BaseUI
{
    private Button foldButton;
    private RectTransform bodyRoot;
    private bool initialized;
    private bool isExpanded = true;
    private bool hasManualOverride;

    public bool HasManualOverride => this.hasManualOverride;
    public bool IsExpanded => this.isExpanded;

    public override void Init()
    {
        if (this.initialized)
        {
            return;
        }

        base.Init();
        this.initialized = true;

        this.foldButton = this.FindButton("FoldBtn", "foldBtn", "ToggleBtn", "toggleBtn");
        this.bodyRoot = this.FindRect("BodyRoot", "bodyRoot", "ContentRoot", "contentRoot");

        if (this.foldButton != null)
        {
            this.foldButton.onClick.RemoveAllListeners();
            this.foldButton.onClick.AddListener(this.OnClickFold);
        }

        bool startExpanded = false;
        this.SetExpandedInternal(startExpanded);
    }

    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);
    }

    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }

    public void ResetBattleState(bool defaultExpanded)
    {
        this.hasManualOverride = false;
        this.SetExpandedInternal(defaultExpanded);
    }

    public void ApplyDefaultExpanded(bool expanded)
    {
        if (this.hasManualOverride)
        {
            return;
        }

        this.SetExpandedInternal(expanded);
    }

    private void OnClickFold()
    {
        this.hasManualOverride = true;
        this.SetExpandedInternal(!this.isExpanded);
    }

    private void SetExpandedInternal(bool expanded)
    {
        this.isExpanded = expanded;
        if (this.bodyRoot != null)
        {
            this.bodyRoot.gameObject.SetActive(expanded);
        }

        // 折叠按钮图片是双向箭头，不做旋转/镜像（之前展开时 Z 轴转 180° 导致图片上下颠倒），
        // 展开/收起状态由 BodyRoot 的显示与隐藏表达。
    }

    private RectTransform FindRect(params string[] names)
    {
        Transform tf = this.FindTransform(names);
        return tf as RectTransform;
    }

    private Button FindButton(params string[] names)
    {
        Transform tf = this.FindTransform(names);
        return tf != null ? tf.GetComponent<Button>() : null;
    }

    private Transform FindTransform(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            Transform tf = this.transform.Find(names[i]);
            if (tf != null)
            {
                return tf;
            }
        }

        return null;
    }
}
