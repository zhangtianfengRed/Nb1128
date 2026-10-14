using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DG.Tweening;
using TMPro;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// 兵种详情
/// 长工
/// 2025-12-06 19:18
/// </summary>
public class MainSoliderInfoView : BaseUI
{
    private MainSoliderItemData itemData;
    private SoliderInfoOpenArgs openArgs;
    private SoliderInfoDisplayMode displayMode = SoliderInfoDisplayMode.Default;

    [Header("Buttons")]
    [SerializeField] private Button upBtn;
    [SerializeField] private Button unlockBtn;
    [SerializeField] private Button closeBtn;

    [Header("Role")]
    [SerializeField] private Transform roleRoot;

    [Header("Top")]
    [SerializeField] private TextMeshProUGUI nameTxt;
    [SerializeField] private TextMeshProUGUI lvTxt;
    [SerializeField] private TextMeshProUGUI descTxt;
    [SerializeField] private GameObject typeRoot;
    [SerializeField] private Image typeIcon;

    [Header("Info")]
    [SerializeField] private TextMeshProUGUI attTxt;
    [SerializeField] private TextMeshProUGUI attNextTxt;
    [SerializeField] private TextMeshProUGUI hpTxt;
    [SerializeField] private TextMeshProUGUI hpNextTxt;

    [Header("Combat (optional)")]
    [Tooltip("当前攻速：每秒攻击次数（由表 frequency 毫秒间隔换算）")]
    [SerializeField] private TextMeshProUGUI attSpeedTxt;
    [SerializeField] private TextMeshProUGUI attSpeedNextTxt;
    [Tooltip("射程：AttackRange/1000")]
    [SerializeField] private TextMeshProUGUI rangeTxt;
    [SerializeField] private TextMeshProUGUI rangeNextTxt;

    [Header("Upgrade")]
    [SerializeField] private TextMeshProUGUI upBtnTxt;
    [SerializeField] private GameObject upBtnRed;
    [SerializeField] private GameObject sliderRoot;
    [SerializeField] private Image sliderFill;
    [SerializeField] private Image sliderUpIcon;
    [SerializeField] private TextMeshProUGUI sliderTxt;

    [Header("Affix")]
    [SerializeField] private Transform affixListRoot;
    [SerializeField] private GameObject affixItemPrefab;

    [Header("Gem")]
    [Tooltip("兵种详情内嵌宝石槽列表根节点")]
    [SerializeField] private Transform gemSlotListRoot;
    [SerializeField] private GameObject gemSlotItemPrefab;

    private readonly List<GameObject> affixRows = new List<GameObject>(16);
    private readonly List<GemSlotItem> gemSlotItems = new List<GemSlotItem>(8);

    private GameObject roleObj;
    private int roleLoadToken;
    private bool isBound;
    private bool initDone;
    private MainSoliderInfoRuntimeBridge runtimeBridge;

    public override void Init()
    {
        if (this.initDone)
        {
            return;
        }

        this.initDone = true;
        base.Init();
        this.ResolveOptionalTypeBindings();
        this.isBound = this.ValidateBindings();
        if (!this.isBound)
        {
            return;
        }

        this.upBtn.onClick.AddListener(this.OnUp);
        this.unlockBtn.onClick.AddListener(this.OnUnlock);
        this.closeBtn.onClick.AddListener(this.OnClose);
    }

    public override void Show<T>(T t)
    {
        if (!this.isBound)
        {
            return;
        }

        SoliderInfoOpenArgs args = this.NormalizeOpenArgs(t);
        if (args == null || args.itemData == null || args.itemData.currRef == null)
        {
            return;
        }

        this.openArgs = args;
        this.itemData = args.itemData;
        this.displayMode = args.mode;
        base.Show(t);

        this.gameObject.SetActive(true);
        this.InitData();
        this.RefreshAffixList();
        this.InitRole();

        if (this.displayMode == SoliderInfoDisplayMode.Default
            && GuideMgr.Instance != null
            && GuideMgr.Instance.data != null
            && GuideMgr.Instance.data.itemData != null
            && (GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_20002
                || GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_20005))
        {
            GuideMgr.Instance.OnFinish(GuideMgr.Instance.data.itemData);
            if (!GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20003, this.unlockBtn.gameObject))
            {
                GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20006, this.upBtn.gameObject);
            }
        }
    }

    public override void Hide()
    {
        this.roleLoadToken++;
        if (this.roleObj != null && this.roleObj.GetComponent<BadNorthUIPreview>() != null)
        {
            GameObject.Destroy(this.roleObj);
            this.roleObj = null;
        }
        base.Hide();
        this.GetRuntimeBridge()?.ClearPendingOpenArgs();
        SoliderInfoOverlay.OnInfoViewHidden();
        this.openArgs = null;
        this.displayMode = SoliderInfoDisplayMode.Default;
        this.gameObject.SetActive(false);
        Debug.Log("关闭");
    }

    private SoliderInfoOpenArgs NormalizeOpenArgs<T>(T data)
    {
        if (data is SoliderInfoOpenArgs args)
        {
            return args;
        }

        if (data is MainSoliderItemData item)
        {
            MainSoliderInfoRuntimeBridge bridge = this.GetRuntimeBridge();
            if (bridge != null)
            {
                return bridge.ConsumeOpenArgs(item);
            }

            return SoliderInfoOpenArgsFactory.CreateDefault(item);
        }

        return null;
    }

    private MainSoliderInfoRuntimeBridge GetRuntimeBridge()
    {
        if (this.runtimeBridge == null)
        {
            this.runtimeBridge = this.GetComponent<MainSoliderInfoRuntimeBridge>();
        }

        return this.runtimeBridge;
    }

    /// <summary>
    /// 
    /// </summary>
    private void InitRole()
    {
        // 阵营语义：link 为己方（Camp A）战斗预制体，link01 为敌方（Camp B）战斗预制体。
        // 敌方只读详情必须与战场形象一致，故按 displayMode 取 link01；未配置时回落 link。
        string url = this.itemData.currRef.link;
        if (this.displayMode == SoliderInfoDisplayMode.EnemyReadOnly
            && !string.IsNullOrEmpty(this.itemData.currRef.link01))
        {
            url = this.itemData.currRef.link01;
        }

        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        if (this.roleObj != null)
        {
            if (this.roleObj.name == url)
            {
                return;
            }

            GameObject.Destroy(this.roleObj);
            this.roleObj = null;
        }

        this.roleLoadToken++;
        int token = this.roleLoadToken;
        this.InitRoleAsync(url, token);
    }

    private async void InitRoleAsync(string url, int token)
    {
        try
        {
            GameObject prefab = await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(url);
            if (token != this.roleLoadToken || this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }

            GameObject preview = BadNorthUIPreview.Create(prefab, url, this.roleRoot, new Vector2(320f, 320f), new Vector2(0f, 75f));
            if (preview != null)
            {
                this.roleObj = preview;
                this.roleObj.name = url;
                return;
            }
            GameObject obj = UIMgr.Instance.AddPrefab(url, this.roleRoot.gameObject);
            // 详情页与原 16 种一致：直接采用战斗预制体自身的构图。
            // Unit 表的 Scale/OffsetY 属于 SkeletonGraphic 卡面坐标；roleRoot 已放大，
            // 不能再将这类 UI 偏移套到战斗预制体，否则会被放大后移出面板。
            // roleRoot 本身以 150 倍显示；向下偏移约 27 UI 像素，给顶部等级标识留出安全区。
            obj.transform.localPosition = new Vector3(0, -0.18f, 300);
            float previewScale = GetDetailPreviewScale(this.itemData.currRef.soliderType);
            obj.transform.localScale = Vector3.Scale(obj.transform.localScale, new Vector3(previewScale, previewScale, 1f));
            obj.AddComponent<SortingGroup>().sortingOrder = 10;
            FunctionUtils.SetLayerContainsChildren(obj.transform, FightEnum.UI);

            this.roleObj = obj;
            this.roleObj.name = url;
            PlayRoleIdleAnimation(this.roleObj);
        }
        catch (Exception e)
        {
            Debug.LogError($"MainSoliderInfoView.InitRoleAsync 加载失败 url={url}, err={e}");
        }
    }

    /// <summary>
    /// 详情面板的角色预览始终播放待机动作。优先走 Spine，兼容旧角色预制体的
    /// BaseAnimation/Animator，不影响战斗内单位。
    /// </summary>
    private static void PlayRoleIdleAnimation(GameObject roleObj)
    {
        if (roleObj == null)
        {
            return;
        }

        bool played = false;
        foreach (SkeletonAnimation skeletonAnimation in roleObj.GetComponentsInChildren<SkeletonAnimation>(true))
        {
            skeletonAnimation.Initialize(false);
            if (skeletonAnimation.Skeleton != null && skeletonAnimation.AnimationState != null
                && skeletonAnimation.Skeleton.Data.FindAnimation("idle") != null)
            {
                skeletonAnimation.AnimationState.SetAnimation(0, "idle", true);
                played = true;
            }
        }

        if (played)
        {
            return;
        }

        BaseAnimation baseAnimation = roleObj.GetComponentInChildren<BaseAnimation>(true);
        if (baseAnimation != null)
        {
            baseAnimation.Init();
            baseAnimation.PlayAnim(RoleActionType.idle);
            return;
        }

        Animator animator = roleObj.GetComponentInChildren<Animator>(true);
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Play(RoleActionType.idle.ToString(), 0, 0f);
        }
    }

    /// <summary>
    /// 详情卡槽专用的英雄尺寸校准。原始预制体尺寸不同，单独校准可避免遮挡等级，
    /// 且不会影响主界面、三选一或局内单位。
    /// </summary>
    private static float GetDetailPreviewScale(int soliderType)
    {
        switch (soliderType)
        {
            case 1007: return 1.40f; // 骑兵：原始预制体偏小，详情预览单独放大
            case 1025: return 0.85f; // 虎豹骑
            case 1008: return 1f;    // 投石车：保持当前大小
            case 1009: return 1f;    // 阿壮：保持当前大小
            case 1011: return 0.55f; // 雅典娜：在原校准基础上略放大
            case 1012: return 0.44f; // 关羽：在原校准基础上略放大
            case 1013: return 0.60f; // 凯撒：在原校准基础上略放大
            case 1014: return 0.80f; // 罗宾汉：保持当前大小
            case 1015: return 0.65f; // 查理：保持当前大小
            case 1016: return 0.80f; // 贾诩：保持当前大小
            case 1020: return 1f;    // 陌刀：保持当前大小
            case 1026: return 0.85f; // 秦王破阵：缩小
            default: return 1.10f;   // 其它兵种略放大
        }
    }

    // Unit 表对新增普通兵的预览缩放/偏移。旧兵继续使用它们原有的预制体尺寸。
    public void InitData()
    {
        this.nameTxt.text = this.itemData.currRef.name;
        this.lvTxt.text = "等级" + this.itemData.currRef.level;
        this.descTxt.text = this.itemData.currRef.des;
        this.RefreshTypeIcon();

        if (this.itemData.nextRef != null)
        {
            this.InitInfo(this.attTxt, this.attNextTxt, this.itemData.currRef.att, this.itemData.nextRef.att);
            this.InitInfo(this.hpTxt, this.hpNextTxt, this.itemData.currRef.hp, this.itemData.nextRef.hp);
            this.InitAttacksPerSecond(this.attSpeedTxt, this.attSpeedNextTxt, this.itemData.currRef.frequency, this.itemData.nextRef.frequency);
            this.InitRangeDisplay(this.rangeTxt, this.rangeNextTxt, this.itemData.currRef.attackRange, this.itemData.nextRef.attackRange);
        }
        else
        {
            this.InitInfo(this.attTxt, this.attNextTxt, this.itemData.currRef.att, 0);
            this.InitInfo(this.hpTxt, this.hpNextTxt, this.itemData.currRef.hp, 0);
            this.InitAttacksPerSecond(this.attSpeedTxt, this.attSpeedNextTxt, this.itemData.currRef.frequency, 0);
            this.InitRangeDisplay(this.rangeTxt, this.rangeNextTxt, this.itemData.currRef.attackRange, 0);
        }

        bool showUpgradeButtons = this.displayMode == SoliderInfoDisplayMode.Default;
        bool showUpgradeProgress = this.displayMode != SoliderInfoDisplayMode.EnemyReadOnly;
        bool unlock = this.itemData.IsUnlock();

        this.unlockBtn.gameObject.SetActive(showUpgradeButtons && !unlock);
        if (showUpgradeButtons && unlock)
        {
            bool showUpButton = !this.itemData.IsMax();
            if (showUpButton)
            {
                this.upBtnTxt.text = NumberUtils.FormatNumber(this.itemData.coinNum);
            }

            this.upBtn.gameObject.SetActive(showUpButton);
            this.OnChangeUpgrade(showUpgradeProgress && showUpButton, allowUpgradeReadyState: true);
        }
        else
        {
            this.upBtn.gameObject.SetActive(false);
            this.OnChangeUpgrade(showUpgradeProgress, allowUpgradeReadyState: false);
        }

        if (!showUpgradeButtons && this.upBtnRed != null)
        {
            this.upBtnRed.SetActive(false);
        }

        this.RefreshGemSlots();
    }

    private void RefreshGemSlots()
    {
        SortingGroup sg = this.roleObj != null ? this.roleObj.GetComponent<SortingGroup>() : null;
        if (sg != null)
        {
            sg.sortingOrder = 10;
        }

        if (this.gemSlotListRoot == null || this.gemSlotItemPrefab == null || this.itemData == null)
        {
            return;
        }

        if (this.openArgs != null && this.openArgs.gemDisplay != null)
        {
            this.RenderGemSlots(this.openArgs.gemDisplay);
            return;
        }

        if (GemMgr.Instance == null)
        {
            return;
        }

        int st = this.itemData.type;
        int maxSlots = GemMgr.Instance.GetMaxGemSlot(st);
        int unlocked = GemMgr.Instance.GetUnlockedGemSlot(st);

        this.EnsureGemSlotItems(maxSlots);
        for (int i = 0; i < this.gemSlotItems.Count; i++)
        {
            this.gemSlotItems[i].gameObject.SetActive(i < maxSlots);
        }

        for (int i = 0; i < maxSlots; i++)
        {
            int gemId = GemMgr.Instance.GetSocketGemId(st, i);
            GemSlotDisplayMode mode;
            if (i >= unlocked)
            {
                mode = GemSlotDisplayMode.Locked;
                gemId = 0;
            }
            else if (gemId > 0)
            {
                mode = GemSlotDisplayMode.Socketed;
            }
            else
            {
                mode = GemSlotDisplayMode.Empty;
            }

            int unlockLv = 0;
            if (mode == GemSlotDisplayMode.Locked)
            {
                unlockLv = GemMgr.Instance.GetGemSlotUnlockLevel(st, i);
            }

            this.gemSlotItems[i].SetData(i, gemId, mode, this.OnGemSlotButton, unlockLv, interactable: true);
        }
    }

    private void RenderGemSlots(SoliderInfoGemDisplay gemDisplay)
    {
        if (gemDisplay == null)
        {
            return;
        }

        int maxSlots = Mathf.Max(0, gemDisplay.maxSlots);
        int unlockedSlots = Mathf.Clamp(gemDisplay.unlockedSlots, 0, maxSlots);

        this.EnsureGemSlotItems(maxSlots);
        for (int i = 0; i < this.gemSlotItems.Count; i++)
        {
            this.gemSlotItems[i].gameObject.SetActive(i < maxSlots);
        }

        for (int i = 0; i < maxSlots; i++)
        {
            int gemId = i < unlockedSlots ? gemDisplay.GetGemItemId(i) : 0;
            GemSlotDisplayMode mode = i >= unlockedSlots
                ? GemSlotDisplayMode.Locked
                : (gemId > 0 ? GemSlotDisplayMode.Socketed : GemSlotDisplayMode.Empty);

            bool interactable = mode == GemSlotDisplayMode.Socketed
                ? (gemDisplay.allowSocketedGemPopup || gemDisplay.allowGemSelect)
                : (mode == GemSlotDisplayMode.Empty && gemDisplay.allowGemSelect);

            this.gemSlotItems[i].SetData(
                i,
                gemId,
                mode,
                this.OnGemSlotButton,
                gemDisplay.GetUnlockLevel(i),
                interactable);
        }
    }

    private void EnsureGemSlotItems(int need)
    {
        while (this.gemSlotItems.Count < need)
        {
            GameObject go = UnityEngine.Object.Instantiate(this.gemSlotItemPrefab, this.gemSlotListRoot);
            GemSlotItem row = go.GetComponent<GemSlotItem>();
            if (row == null)
            {
                row = go.AddComponent<GemSlotItem>();
            }

            this.gemSlotItems.Add(row);
        }
    }

    private void OnGemSlotButton(int slotIndex, int currentGemId)
    {
        if (this.itemData == null)
        {
            return;
        }

        bool allowPopup = this.ShouldAllowSocketedGemPopup();
        bool allowGemSelect = this.ShouldAllowGemSelect();

        if (currentGemId > 0)
        {
            if (allowPopup)
            {
                if (allowGemSelect)
                {
                    PopupItemInfoUI.Show(
                        currentGemId,
                        1,
                        0,
                        () => this.OpenGemSelect(slotIndex, currentGemId));
                }
                else
                {
                    PopupItemInfoUI.Show(currentGemId, 1);
                }

                return;
            }

            if (allowGemSelect)
            {
                this.OpenGemSelect(slotIndex, currentGemId);
            }

            return;
        }

        if (allowGemSelect)
        {
            this.OpenGemSelect(slotIndex, currentGemId);
        }
    }

    private bool ShouldAllowSocketedGemPopup()
    {
        if (this.openArgs != null && this.openArgs.gemDisplay != null)
        {
            return this.openArgs.gemDisplay.allowSocketedGemPopup;
        }

        return true;
    }

    private bool ShouldAllowGemSelect()
    {
        if (this.openArgs != null && this.openArgs.gemDisplay != null)
        {
            return this.openArgs.gemDisplay.allowGemSelect;
        }

        return this.displayMode == SoliderInfoDisplayMode.Default;
    }

    private void OpenGemSelect(int slotIndex, int currentGemId)
    {
        if (!this.ShouldAllowGemSelect())
        {
            return;
        }

        SortingGroup sg = this.roleObj != null ? this.roleObj.GetComponent<SortingGroup>() : null;
        if (sg != null)
        {
            sg.sortingOrder = -1;
        }

        PanelOpen.GemSelectAsync(
            new GemSelectOpenArgs()
            {
                SoliderData = this.itemData,
                SlotIndex = slotIndex,
                CurrentSocketGemId = currentGemId,
                OnClosedRefresh = this.RefreshGemSlots,
            });
    }

    private void RefreshAffixList()
    {
        if (this.affixListRoot == null || this.affixItemPrefab == null || this.itemData == null || RefMgr.Instance == null)
        {
            return;
        }

        for (int i = 0; i < this.affixRows.Count; i++)
        {
            if (this.affixRows[i] != null)
            {
                GameObject.Destroy(this.affixRows[i]);
            }
        }

        this.affixRows.Clear();

        Dictionary<int, SoliderRef> units = RefMgr.Instance.GetSoliderRefs();
        Dictionary<int, AffixRef> affixMap = RefMgr.Instance.GetAffixRefs();
        if (units == null)
        {
            return;
        }

        List<SoliderRef> list = new List<SoliderRef>();
        foreach (KeyValuePair<int, SoliderRef> kv in units)
        {
            SoliderRef r = kv.Value;
            if (r == null || r.soliderType != this.itemData.type || r.unlockAffixId <= 0)
            {
                continue;
            }

            list.Add(r);
        }

        list.Sort(
            (a, b) =>
            {
                int c = a.level.CompareTo(b.level);
                return c != 0 ? c : a.unlockAffixId.CompareTo(b.unlockAffixId);
            });

        for (int i = 0; i < list.Count; i++)
        {
            SoliderRef u = list[i];
            AffixRef ar = null;
            if (affixMap != null)
            {
                affixMap.TryGetValue(u.unlockAffixId, out ar);
            }

            GameObject row = GameObject.Instantiate(this.affixItemPrefab, this.affixListRoot);
            this.affixRows.Add(row);
            SoliderAffixItem item = row.GetComponent<SoliderAffixItem>();
            if (item == null)
            {
                item = row.AddComponent<SoliderAffixItem>();
            }

            bool unlocked = this.itemData.currRef != null
                && this.itemData.currRef.level >= u.level
                && this.itemData.currRef.quality >= u.quality;
            item.SetData(u.level, ar, unlocked, this.itemData.currRef.name);
        }
    }

    private void InitInfo(TextMeshProUGUI currTxt, TextMeshProUGUI nextTxt, int currNum, int nextNum)
    {
        currTxt.text = NumberUtils.FormatNumber(currNum);
        if (nextNum != 0)
        {
            nextTxt.text = "+" + NumberUtils.FormatNumber(nextNum - currNum);
        }
        else
        {
            nextTxt.text = "";
        }
    }

    private void InitAttacksPerSecond(TextMeshProUGUI currTxt, TextMeshProUGUI nextTxt, int freqCurr, int freqNext)
    {
        if (currTxt == null)
        {
            return;
        }

        float aps = freqCurr > 0 ? 1000f / freqCurr : 0f;
        currTxt.text = FormatAttacksPerSecondValue(aps);

        if (nextTxt == null)
        {
            return;
        }

        if (freqNext <= 0 || freqNext == freqCurr)
        {
            nextTxt.text = string.Empty;
            return;
        }

        float nextAps = 1000f / freqNext;
        float delta = nextAps - aps;
        nextTxt.text = FormatSignedFloatDelta(delta, 1);
    }

    private void InitRangeDisplay(TextMeshProUGUI currTxt, TextMeshProUGUI nextTxt, int rangeCurr, int rangeNext)
    {
        if (currTxt == null)
        {
            return;
        }

        float r = rangeCurr / 1000f;
        currTxt.text = FormatFixedDecimal(r, 1);

        if (nextTxt == null)
        {
            return;
        }

        if (rangeNext == 0 || rangeNext == rangeCurr)
        {
            nextTxt.text = string.Empty;
            return;
        }

        float nextR = rangeNext / 1000f;
        float delta = nextR - r;
        nextTxt.text = FormatSignedFloatDelta(delta, 1);
    }

    private static string FormatAttacksPerSecondValue(float aps)
    {
        return FormatFixedDecimal(aps, 1);
    }

    private static string FormatSignedFloatDelta(float delta, int fractionDigits)
    {
        if (Mathf.Abs(delta) < 0.0001f)
        {
            return string.Empty;
        }

        string abs = FormatFixedDecimal(Mathf.Abs(delta), fractionDigits);
        if (delta > 0f)
        {
            return "+" + abs;
        }

        return "-" + abs;
    }

    private static string FormatFixedDecimal(float value, int fractionDigits)
    {
        float rounded = (float)Math.Round(value, fractionDigits, MidpointRounding.AwayFromZero);
        string text = rounded.ToString("F" + fractionDigits);
        if (fractionDigits > 0)
        {
            text = text.TrimEnd('0').TrimEnd('.');
        }

        return text;
    }

    private void RefreshTypeIcon()
    {
        if (this.typeRoot == null || this.typeIcon == null)
        {
            return;
        }

        int unitType = this.itemData != null && this.itemData.currRef != null ? this.itemData.currRef.soliderType : 0;
        if (!FightCounterAddressables.TryGetIconKeyByUnitType(unitType, out _, out string iconKey))
        {
            this.typeRoot.SetActive(false);
            this.typeIcon.sprite = null;
            this.typeIcon.enabled = false;
            return;
        }

        this.typeRoot.SetActive(true);
        SpriteLoader.SetSpriteAsync(this.typeIcon, iconKey, toggleEnabled: true);
    }

    private void ResolveOptionalTypeBindings()
    {
        if (this.typeRoot == null)
        {
            Transform tf = this.transform.Find("Top/TypeRoot");
            if (tf != null)
            {
                this.typeRoot = tf.gameObject;
            }
        }

        if (this.typeIcon == null)
        {
            Transform tf = this.transform.Find("Top/TypeRoot/TypeIcon");
            if (tf != null)
            {
                this.typeIcon = tf.GetComponent<Image>();
            }
        }
    }

    public void OnChangeUpgrade(bool visible, bool allowUpgradeReadyState)
    {
        this.sliderRoot.SetActive(visible);
        if (!visible)
        {
            return;
        }

        int currNum = this.itemData.GetCurrFragmentNum();
        int maxNum = this.itemData.fragmentNum;
        float fillAmount = 0f;

        if (allowUpgradeReadyState && this.itemData.IsCanUpgrade())
        {
            fillAmount = 1f;
            this.sliderUpIcon.gameObject.SetActive(true);
        }
        else
        {
            fillAmount = maxNum > 0 ? currNum / (float)maxNum : 0f;
            this.sliderUpIcon.gameObject.SetActive(false);
        }

        this.sliderFill.DOKill();
        this.sliderFill.DOFillAmount(fillAmount, 0.5f);
        this.sliderTxt.text = currNum.ToString() + "/" + maxNum.ToString();
    }

    private void OnUp()
    {
        if (this.displayMode != SoliderInfoDisplayMode.Default)
        {
            return;
        }

        if (!this.itemData.IsCanUpgradeByFragment())
        {
            PromptMgr.Instance.ShowRollPrompt("碎片不足");
            return;
        }

        int val = this.itemData.coinNum;
        if (!PlayerMgr.Instance.HasMoney(val))
        {
            return;
        }

        PlayerMgr.Instance.UpdataMoney(-val);
        PropMgr.Instance.OnChangeItemNum(this.itemData.itemId, -this.itemData.fragmentNum);
        TencentAdsMgr.Instance.TrackSoldierUpgrade(val, this.itemData.fragmentNum);
        SoliderMgr.Instance.OnUpSolider(this.itemData);

        SoundMgr.Instance.Play(SoundId.SoliderUp);
        this.OnEffect();
        this.InitData();
        this.RefreshAffixList();

        Debug.Log(GuideMgr.Instance.data.itemData.id);
        if (GuideMgr.Instance.IsGuideById(EGuideId.ID_20005) || GuideMgr.Instance.IsGuideById(EGuideId.ID_30001))
        {
            this.OnClose();
        }
    }

    private void OnUnlock()
    {
        if (this.displayMode != SoliderInfoDisplayMode.Default)
        {
            return;
        }

        this.OnUp();
    }

    private void OnEffect()
    {
        string url = "Effect/Upgrate";
        Transform body = this.roleObj != null ? this.roleObj.transform.Find("body") : null;
        if (body == null && this.roleObj != null && this.roleObj.GetComponent<BadNorthUIPreview>() != null)
            body = this.roleRoot;
        if (body == null)
        {
            return;
        }

        _ = this.PlayEffectAsync(url, body.gameObject);
    }

    private async Task PlayEffectAsync(string url, GameObject parent)
    {
        if (parent == null)
        {
            return;
        }

        await UIMgr.Instance.AddPrefabAsync(url, parent);
    }

    public void OnChangeRed()
    {
        if (this.upBtnRed == null)
        {
            return;
        }

        if (this.displayMode != SoliderInfoDisplayMode.Default || this.itemData == null)
        {
            this.upBtnRed.SetActive(false);
            return;
        }

        this.upBtnRed.SetActive(SoliderMgr.Instance.IsSoliderRed(this.itemData));
    }

    private void OnClose()
    {
        Debug.Log("guanbi");
        this.Hide();
    }

    private bool ValidateBindings()
    {
        bool valid =
            this.upBtn != null &&
            this.unlockBtn != null &&
            this.closeBtn != null &&
            this.roleRoot != null &&
            this.nameTxt != null &&
            this.lvTxt != null &&
            this.descTxt != null &&
            this.attTxt != null &&
            this.attNextTxt != null &&
            this.hpTxt != null &&
            this.hpNextTxt != null &&
            this.upBtnTxt != null &&
            this.sliderRoot != null &&
            this.sliderFill != null &&
            this.sliderUpIcon != null &&
            this.sliderTxt != null;

        if (!valid)
        {
            Debug.LogError("MainSoliderInfoView 引用未完整绑定，请在 MainSoliderInfoUI Prefab 上挂载并配置所有必填字段。");
        }

        return valid;
    }
}

public enum SoliderInfoDisplayMode
{
    Default,
    FightReadOnly,
    EnemyReadOnly,
}

public sealed class SoliderInfoGemDisplay
{
    public int maxSlots;
    public int unlockedSlots;
    public IReadOnlyList<int> gemItemIds = Array.Empty<int>();
    public IReadOnlyList<int> unlockLevels = Array.Empty<int>();
    public bool allowSocketedGemPopup;
    public bool allowGemSelect;

    public int GetGemItemId(int slotIndex)
    {
        if (slotIndex < 0 || this.gemItemIds == null || slotIndex >= this.gemItemIds.Count)
        {
            return 0;
        }

        return this.gemItemIds[slotIndex];
    }

    public int GetUnlockLevel(int slotIndex)
    {
        if (slotIndex < 0 || this.unlockLevels == null || slotIndex >= this.unlockLevels.Count)
        {
            return 0;
        }

        return this.unlockLevels[slotIndex];
    }
}

public sealed class SoliderInfoOpenArgs
{
    public MainSoliderItemData itemData;
    public SoliderInfoDisplayMode mode = SoliderInfoDisplayMode.Default;
    public SoliderInfoGemDisplay gemDisplay;
}

public static class SoliderInfoOpenArgsFactory
{
    public static SoliderInfoOpenArgs CreateDefault(MainSoliderItemData itemData)
    {
        if (itemData == null || itemData.currRef == null)
        {
            return null;
        }

        return new SoliderInfoOpenArgs()
        {
            itemData = itemData,
            mode = SoliderInfoDisplayMode.Default,
            gemDisplay = null,
        };
    }

    public static SoliderInfoOpenArgs CreateFightReadOnly(MainSoliderItemData itemData)
    {
        if (itemData == null || itemData.currRef == null)
        {
            return null;
        }

        return new SoliderInfoOpenArgs()
        {
            itemData = itemData,
            mode = SoliderInfoDisplayMode.FightReadOnly,
            gemDisplay = BuildPlayerReadOnlyGemDisplay(itemData),
        };
    }

    public static SoliderInfoOpenArgs CreateEnemyReadOnly(SoliderData soliderData)
    {
        if (soliderData == null)
        {
            return null;
        }

        if (soliderData.Ref != null)
        {
            return CreateEnemyReadOnly(soliderData.Ref);
        }

        return null;
    }

    public static SoliderInfoOpenArgs CreateEnemyReadOnly(int soliderType, int level)
    {
        SoliderRef currRef = TryGetSoliderRefByTypeLv(soliderType, level);
        if (currRef == null)
        {
            return null;
        }

        return CreateEnemyReadOnly(currRef);
    }

    public static SoliderInfoOpenArgs CreateEnemyReadOnly(SoliderRef currRef)
    {
        if (currRef == null || SoliderMgr.Instance == null)
        {
            return null;
        }

        MainSoliderItemData itemData = new MainSoliderItemData();
        itemData.Init();
        itemData.SetRef(currRef);

        return new SoliderInfoOpenArgs()
        {
            itemData = itemData,
            mode = SoliderInfoDisplayMode.EnemyReadOnly,
            gemDisplay = BuildEnemyReadOnlyGemDisplay(currRef),
        };
    }

    private static SoliderInfoGemDisplay BuildPlayerReadOnlyGemDisplay(MainSoliderItemData itemData)
    {
        return BuildGemDisplay(
            itemData != null ? itemData.currRef : null,
            itemData != null ? itemData.type : 0,
            allowSocketedGemPopup: true,
            allowGemSelect: false,
            forceEmptySocketedGems: false);
    }

    private static SoliderInfoGemDisplay BuildEnemyReadOnlyGemDisplay(SoliderRef currRef)
    {
        if (TryBuildEnemyGemDisplayFromRuntime(currRef, out SoliderInfoGemDisplay display))
        {
            return display;
        }

        return BuildGemDisplay(
            currRef,
            currRef != null ? currRef.soliderType : 0,
            allowSocketedGemPopup: false,
            allowGemSelect: false,
            forceEmptySocketedGems: true);
    }

    private static bool TryBuildEnemyGemDisplayFromRuntime(SoliderRef currRef, out SoliderInfoGemDisplay display)
    {
        display = null;
        if (currRef == null || GemMgr.Instance == null || FightMgr.Instance == null || FightMgr.Instance.data == null || FightMgr.Instance.data.enemyData == null)
        {
            return false;
        }

        EnemyData enemyData = FightMgr.Instance.data.enemyData;
        int soliderType = currRef.soliderType;
        if (soliderType <= 0 || !enemyData.TryGetEnemySocketGemSlots(soliderType, out int[] slots) || slots == null)
        {
            return false;
        }

        int maxSlots = Mathf.Max(0, GemMgr.Instance.GetMaxGemSlot(soliderType));
        int unlockedSlots = Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlotCountForRef(soliderType, currRef), 0, maxSlots);
        List<int> gemItemIds = new List<int>(maxSlots);
        List<int> unlockLevels = new List<int>(maxSlots);
        for (int i = 0; i < maxSlots; i++)
        {
            int gemItemId = i < unlockedSlots && i < slots.Length ? Mathf.Max(0, slots[i]) : 0;
            gemItemIds.Add(gemItemId);
            unlockLevels.Add(GemMgr.Instance.GetGemSlotUnlockLevel(soliderType, i));
        }

        display = new SoliderInfoGemDisplay()
        {
            maxSlots = maxSlots,
            unlockedSlots = unlockedSlots,
            gemItemIds = gemItemIds,
            unlockLevels = unlockLevels,
            allowSocketedGemPopup = false,
            allowGemSelect = false,
        };
        return true;
    }

    private static SoliderInfoGemDisplay BuildGemDisplay(
        SoliderRef currRef,
        int soliderType,
        bool allowSocketedGemPopup,
        bool allowGemSelect,
        bool forceEmptySocketedGems)
    {
        SoliderInfoGemDisplay display = new SoliderInfoGemDisplay()
        {
            allowSocketedGemPopup = allowSocketedGemPopup,
            allowGemSelect = allowGemSelect,
        };

        if (currRef == null || soliderType <= 0 || GemMgr.Instance == null)
        {
            return display;
        }

        int maxSlots = Mathf.Max(0, GemMgr.Instance.GetMaxGemSlot(soliderType));
        int unlockedSlots = forceEmptySocketedGems
            ? Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlotCountForRef(soliderType, currRef), 0, maxSlots)
            : Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlot(soliderType), 0, maxSlots);

        List<int> gemItemIds = new List<int>(maxSlots);
        List<int> unlockLevels = new List<int>(maxSlots);
        for (int i = 0; i < maxSlots; i++)
        {
            int gemItemId = 0;
            if (!forceEmptySocketedGems && i < unlockedSlots)
            {
                gemItemId = GemMgr.Instance.GetSocketGemId(soliderType, i);
            }

            gemItemIds.Add(gemItemId);
            unlockLevels.Add(GemMgr.Instance.GetGemSlotUnlockLevel(soliderType, i));
        }

        display.maxSlots = maxSlots;
        display.unlockedSlots = unlockedSlots;
        display.gemItemIds = gemItemIds;
        display.unlockLevels = unlockLevels;
        return display;
    }

    private static SoliderRef TryGetSoliderRefByTypeLv(int soliderType, int level)
    {
        if (soliderType <= 0 || level <= 0 || SoliderMgr.Instance == null || SoliderMgr.Instance.soliderRefsByTypeQualityLv == null)
        {
            return null;
        }

        if (!SoliderMgr.Instance.soliderRefsByTypeQualityLv.TryGetValue(soliderType, out Dictionary<int, Dictionary<int, SoliderRef>> qualityMap)
            || qualityMap == null
            || !qualityMap.TryGetValue(1, out Dictionary<int, SoliderRef> levelMap)
            || levelMap == null
            || !levelMap.TryGetValue(level, out SoliderRef currRef))
        {
            return null;
        }

        return currRef;
    }
}

public class MainSoliderInfoRuntimeBridge : MonoBehaviour
{
    private SoliderInfoOpenArgs pendingOpenArgs;

    public void SetPendingOpenArgs(SoliderInfoOpenArgs args)
    {
        this.pendingOpenArgs = args;
    }

    public SoliderInfoOpenArgs ConsumeOpenArgs(MainSoliderItemData itemData)
    {
        SoliderInfoOpenArgs args = this.pendingOpenArgs;
        this.pendingOpenArgs = null;

        if (args != null)
        {
            if (args.itemData == null)
            {
                args.itemData = itemData;
            }

            return args;
        }

        return SoliderInfoOpenArgsFactory.CreateDefault(itemData);
    }

    public void ClearPendingOpenArgs()
    {
        this.pendingOpenArgs = null;
    }
}

public static class SoliderInfoOverlay
{
    private static readonly string InfoPrefabUrl = UIMgr.URL_UI + "Main/Unit/MainSoliderInfoUI";
    private static readonly Color TransparentBlockerColor = new Color(0f, 0f, 0f, 0f);

    private static MainSoliderInfoView infoView;
    private static MainSoliderInfoRuntimeBridge bridge;
    private static Task<GameObject> ensurePrefabTask;
    private static Task<MainSoliderInfoView> ensureViewTask;
    private static int requestVersion;
    private static Image inputBlocker;

    public static void Show(MainSoliderItemData itemData)
    {
        Show(SoliderInfoOpenArgsFactory.CreateDefault(itemData));
    }

    public static void Preload()
    {
        _ = EnsurePrefabLoadedAsync();
    }

    public static void Show(SoliderInfoOpenArgs args)
    {
        if (args == null || args.itemData == null || args.itemData.currRef == null)
        {
            return;
        }

        int version = ++requestVersion;
        _ = ShowAsync(args, version);
    }

    public static void HideIfOpen()
    {
        requestVersion++;
        HideInputBlocker();
        if (infoView == null || infoView.gameObject == null)
        {
            return;
        }

        bridge?.ClearPendingOpenArgs();
        if (!infoView.gameObject.activeSelf)
        {
            return;
        }

        infoView.Hide();
    }

    public static bool IsOpen()
    {
        return infoView != null
            && infoView.gameObject != null
            && infoView.gameObject.activeInHierarchy;
    }

    private static async Task ShowAsync(SoliderInfoOpenArgs args, int version)
    {
        MainSoliderInfoView view = await EnsureViewAsync();
        if (view == null || version != requestVersion)
        {
            return;
        }

        MainSoliderInfoRuntimeBridge runtimeBridge = EnsureBridge(view);
        if (runtimeBridge == null)
        {
            return;
        }

        runtimeBridge.SetPendingOpenArgs(args);
        ShowInputBlocker(view);
        view.Show(args.itemData);
    }

    private static async Task<MainSoliderInfoView> EnsureViewAsync()
    {
        if (infoView != null && infoView.gameObject != null)
        {
            return infoView;
        }

        if (ensureViewTask == null)
        {
            ensureViewTask = CreateViewAsync();
        }

        try
        {
            return await ensureViewTask;
        }
        finally
        {
            if (ensureViewTask != null && ensureViewTask.IsCompleted)
            {
                ensureViewTask = null;
            }
        }
    }

    private static async Task<MainSoliderInfoView> CreateViewAsync()
    {
        if (UIMgr.Instance == null || GameUI.Instance == null || GameUI.Instance.ui == null || ResMgr.Instance == null)
        {
            return null;
        }

        GameObject prefab = await EnsurePrefabLoadedAsync();
        if (prefab == null)
        {
            return null;
        }

        if (UIMgr.Instance == null || GameUI.Instance == null || GameUI.Instance.ui == null)
        {
            return null;
        }

        GameObject infoObj = UIMgr.Instance.AddPrefab(InfoPrefabUrl, GameUI.Instance.ui);
        if (infoObj == null)
        {
            Debug.LogError($"SoliderInfoOverlay: instantiate failed for {InfoPrefabUrl} after preload.");
            return null;
        }

        infoView = infoObj.GetComponent<MainSoliderInfoView>();
        if (infoView == null)
        {
            Debug.LogError("MainSoliderInfoUI 预制体缺少 MainSoliderInfoView 组件，请先挂载并绑定引用。");
            return null;
        }

        infoView.Init();
        infoObj.SetActive(false);
        return infoView;
    }

    private static async Task<GameObject> EnsurePrefabLoadedAsync()
    {
        if (ResMgr.Instance == null)
        {
            return null;
        }

        if (ensurePrefabTask == null || ensurePrefabTask.IsCanceled || ensurePrefabTask.IsFaulted)
        {
            ensurePrefabTask = ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(InfoPrefabUrl);
        }

        try
        {
            return await ensurePrefabTask;
        }
        catch (Exception e)
        {
            ensurePrefabTask = null;
            Debug.LogError($"SoliderInfoOverlay: preload failed for {InfoPrefabUrl}, err={e}");
            return null;
        }
    }

    private static MainSoliderInfoRuntimeBridge EnsureBridge(MainSoliderInfoView view)
    {
        if (view == null)
        {
            return null;
        }

        if (bridge != null && bridge.gameObject == view.gameObject)
        {
            return bridge;
        }

        bridge = view.GetComponent<MainSoliderInfoRuntimeBridge>();
        if (bridge == null)
        {
            bridge = view.gameObject.AddComponent<MainSoliderInfoRuntimeBridge>();
        }

        return bridge;
    }

    public static void OnInfoViewHidden()
    {
        HideInputBlocker();
    }

    private static void ShowInputBlocker(MainSoliderInfoView view)
    {
        Image blocker = EnsureInputBlocker(view);
        if (blocker == null || view == null || view.gameObject == null)
        {
            return;
        }

        blocker.gameObject.SetActive(true);
        Transform blockerTf = blocker.transform;
        Transform viewTf = view.transform;
        int targetIndex = Mathf.Max(0, viewTf.GetSiblingIndex() - 1);
        blockerTf.SetSiblingIndex(targetIndex);
    }

    private static void HideInputBlocker()
    {
        if (inputBlocker != null && inputBlocker.gameObject != null)
        {
            inputBlocker.gameObject.SetActive(false);
        }
    }

    private static Image EnsureInputBlocker(MainSoliderInfoView view)
    {
        if (view == null || view.transform == null)
        {
            return null;
        }

        Transform parent = view.transform.parent;
        if (parent == null)
        {
            return null;
        }

        if (inputBlocker != null && inputBlocker.gameObject != null)
        {
            if (inputBlocker.transform.parent != parent)
            {
                inputBlocker.transform.SetParent(parent, false);
            }

            ConfigureInputBlockerRect(inputBlocker.rectTransform);
            inputBlocker.color = TransparentBlockerColor;
            inputBlocker.raycastTarget = true;
            return inputBlocker;
        }

        Transform existing = parent.Find("__SoliderInfoInputBlocker");
        if (existing != null)
        {
            inputBlocker = existing.GetComponent<Image>();
        }

        if (inputBlocker == null)
        {
            GameObject blockerObj = new GameObject("__SoliderInfoInputBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blockerObj.transform.SetParent(parent, false);
            inputBlocker = blockerObj.GetComponent<Image>();
        }

        if (inputBlocker == null)
        {
            return null;
        }

        inputBlocker.color = TransparentBlockerColor;
        inputBlocker.raycastTarget = true;
        ConfigureInputBlockerRect(inputBlocker.rectTransform);
        return inputBlocker;
    }

    private static void ConfigureInputBlockerRect(RectTransform rect)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero;
    }
}
