using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-26 15:43
/// </summary>
public class MainView : BaseView
{
    //
    private MainViewBottom bottom;
    private MainViewRight right;
    private MainViewLeft left;
    private MainViewTop top;
    private MainViewMiddle middle;
    private MainMgr tabEventOwner;
#if UNITY_WEBGL && !UNITY_EDITOR
    private TapTapTopBanner tapTapBanner;
#endif
    private Button shopNavBtn; // 主界面导航菜单上的 Button_01（兼容入口）
    private GameObject shopNavLockGo; // Button_01 下的 lock 节点（用于未解锁提示）
    private GameObject shopNavRedGo; // 商城红点（仅在解锁且有免费可领/可买时显示）
    private GameObject shopNavLockedClickGo; // 未解锁时盖在商城按钮上的透明点击捕获（点击弹解锁条件提示）
    private const int SHOP_UNLOCK_NEED_MAX_LEVEL = 2; // 段位(LevelRef.level) >= 2 解锁商城：level=2 即“黑铁2段”(通关第1关“黑铁3段”后可挑战)

    // 主界面信息层（切到商城时需要隐藏：侧边栏/头像/货币栏等）
    private GameObject topGo;
    private GameObject leftGo;
    private GameObject rightGo;
    private GameObject desktopShortcutGo;
    private bool topVisible = true;
    private bool leftVisible = true;
    private bool rightVisible = true;
    //

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.Main;

        this.bottom = this.gameObject.AddComponent<MainViewBottom>();
        this.bottom.Init();
        this.right = this.gameObject.AddComponent<MainViewRight>();
        this.right.Init();
        this.left = this.gameObject.AddComponent<MainViewLeft>();
        this.left.Init();
        this.top = this.gameObject.AddComponent<MainViewTop>();
        this.top.Init();
        this.middle = this.gameObject.AddComponent<MainViewMiddle>();
        this.middle.Init();

        // 缓存节点（不假设层级：全树按名字匹配）
        this.ResolveMainInfoRoots();

        // 兼容：主界面导航菜单 Button_01 直接打开商城
        this.BindShopNavButton();

#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner = TapTapTopBanner.Attach(gameObject, PanelId.Main);
#endif
    }
    public override void Show()
    {
        base.Show();

        this.UnbindTabEvents();
        this.tabEventOwner = MainMgr.Instance;
        this.tabEventOwner.ChangeTab += this.OnChangeTab;
        this.BindShopNavButtonEvents(true);
        this.RefreshShopNavUnlock();
        this.BindShopRedEvents(true);
        this.RefreshShopNavRed();

        this.bottom.Show();
        this.right.Show();
        this.left.Show();
        this.top.Show();
        this.middle.Show();

        // 默认进主界面为关卡页（非商城/非英雄），按规则刷新信息层显隐
        this.ApplyMainInfoVisibilityByTab(EMainTab.Fight);
    }
    public override void Hide()
    {
        base.Hide();

        this.ReleasePresentationCallbacks();

        this.bottom.Hide();
        this.right.Hide();
        this.left.Hide();
        this.top.Hide();
        this.middle.Hide();
    }

    private void UnbindTabEvents()
    {
        if (this.tabEventOwner == null) return;
        this.tabEventOwner.ChangeTab -= this.OnChangeTab;
        this.tabEventOwner = null;
    }

    private void ReleasePresentationCallbacks()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(false);
#endif
        this.UnbindTabEvents();
        this.BindShopNavButtonEvents(false);
        this.BindShopRedEvents(false);
        if (this.middle != null) this.middle.CancelPendingSwitch();
        if (this.bottom != null) this.bottom.ReleaseCallbacks();
        if (this.top != null) this.top.ReleaseCallbacks();
    }

    private void OnDisable()
    {
        this.ReleasePresentationCallbacks();
    }

    private void OnDestroy()
    {
        this.ReleasePresentationCallbacks();
    }

    public override void Dispose()
    {
        // Destroy is deferred: release singleton delegates before another panel can Show.
        this.ReleasePresentationCallbacks();
        base.Dispose();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeTab(Button button)
    {
        // A multicast dispatch may already have captured this delegate before teardown.
        // Check the subscription lifetime as well as Unity's deferred-destruction state.
        if (this == null || this.tabEventOwner == null || !this.isActiveAndEnabled)
        {
            return;
        }
        // 优化：当目标 Tab 需要异步加载时，不要提前隐藏主界面信息层。
        // 由 middle 在“真正切换完成”后回调通知我们更新显隐。
        EMainTab tab = this.GetTargetTab(button);
        this.middle.OnChangeTab(tab, this.ApplyMainInfoVisibilityByTab);
    }

    private EMainTab GetTargetTab(Button button)
    {
        if (button == null)
        {
            return EMainTab.Fight;
        }

        // 不依赖运行时的节点名：如果是我们识别到的“商城按钮”，直接认为是 Store
        if (this.shopNavBtn != null && button == this.shopNavBtn)
        {
            return EMainTab.Store;
        }

        if (int.TryParse(button.name, out int tabInt))
        {
            return (EMainTab)tabInt;
        }

        // 兼容：导航菜单 Button_01
        if (button.gameObject != null && button.gameObject.name == "Button_01")
        {
            return EMainTab.Store;
        }

        return EMainTab.Fight;
    }

    private void ApplyMainInfoVisibilityByTab(EMainTab tab)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        this.tapTapBanner?.SetScreenVisible(tab == EMainTab.Fight);
#endif
        // 兜底：若节点引用未找到（层级变化/外部重构），再扫一次
        if (this.topGo == null || this.leftGo == null || this.rightGo == null || this.desktopShortcutGo == null)
        {
            this.ResolveMainInfoRoots();
        }

        // 规则：
        // - 商城(Store)：隐藏侧边栏/头像货币/右侧等主界面信息
        // - 英雄(Solider)：隐藏侧边栏，但不隐藏头像货币（top）
        bool wantTop = true;
        bool wantLeft = true;
        bool wantRight = true;
        // “添加到桌面”入口位于 right 下，但只允许在关卡主界面显示。
        bool wantDesktopShortcut = false;

        if (tab == EMainTab.Store)
        {
            wantTop = true;
            wantLeft = false;
            wantRight = false;
        }
        else if (tab == EMainTab.Solider)
        {
            wantTop = true;
            wantLeft = false;
            wantRight = false;
        }

        this.SetTopVisible(wantTop);
        this.SetLeftVisible(wantLeft);
        this.SetRightVisible(wantRight);
        if (this.desktopShortcutGo != null)
        {
            this.desktopShortcutGo.SetActive(wantDesktopShortcut);
        }
    }

    private void SetTopVisible(bool visible)
    {
        if (this.topVisible == visible) return;
        this.topVisible = visible;

        if (visible)
        {
            if (this.topGo != null) this.topGo.SetActive(true);
            this.top.Show();
        }
        else
        {
            this.top.Hide();
            if (this.topGo != null) this.topGo.SetActive(false);
        }
    }

    private void SetLeftVisible(bool visible)
    {
        if (this.leftVisible == visible) return;
        this.leftVisible = visible;

        if (visible)
        {
            if (this.leftGo != null) this.leftGo.SetActive(true);
            this.left.Show();
        }
        else
        {
            this.left.Hide();
            if (this.leftGo != null) this.leftGo.SetActive(false);
        }
    }

    private void SetRightVisible(bool visible)
    {
        if (this.rightVisible == visible) return;
        this.rightVisible = visible;

        if (visible)
        {
            if (this.rightGo != null) this.rightGo.SetActive(true);
            this.right.Show();
        }
        else
        {
            this.right.Hide();
            if (this.rightGo != null) this.rightGo.SetActive(false);
        }
    }

    private void ResolveMainInfoRoots()
    {
        // 注意：Transform.Find 只找直接子节点；这里改为全树匹配，避免层级包一层导致失效
        Transform[] all = this.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null) continue;
            if (t.name == "top") this.topGo = t.gameObject;
            else if (t.name == "left") this.leftGo = t.gameObject;
            else if (t.name == "right") this.rightGo = t.gameObject;
            else if (t.name == "DesktopShortcut") this.desktopShortcutGo = t.gameObject;
        }
    }

    private void BindShopNavButton()
    {
        // 仅通过 TabControl 的下标 (EMainTab.Store=0) 直接拿到按钮：
        // - 运行时按钮名会被改成数字（如 "0"），不能依赖名字
        // - 不允许任何兜底逻辑（避免其它按钮也加 lock 时被误识别为商城按钮）

        TabControl tabCtrl = this.GetComponentInChildren<TabControl>(true);
        if (tabCtrl == null || tabCtrl.TabBtn == null || tabCtrl.TabBtn.Count <= (int)EMainTab.Store || tabCtrl.TabBtn[(int)EMainTab.Store] == null)
        {
            Debug.LogError("[MainView] 未找到 TabControl 或 Store 按钮引用，无法绑定商城入口锁。请确认 bottom/tab 的 TabControl 正常初始化。");
            return;
        }

        this.shopNavBtn = tabCtrl.TabBtn[(int)EMainTab.Store];
        Transform lockTf = FindChildByName(this.shopNavBtn.transform, "lock");
        this.shopNavLockGo = lockTf != null ? lockTf.gameObject : null;
        if (this.shopNavLockGo == null)
        {
            Debug.LogWarning("[MainView] 未找到商城按钮下的lock节点，请在商城按钮(EMainTab.Store)下新增名为 'lock' 的子节点。");
        }

        Transform redTf = FindChildByName(this.shopNavBtn.transform, "Red");
        this.shopNavRedGo = redTf != null ? redTf.gameObject : null;

        this.RefreshShopNavUnlock();
        this.RefreshShopNavRed();
    }

    private void BindShopNavButtonEvents(bool bind)
    {
        if (this.shopNavBtn == null)
        {
            return;
        }

        this.shopNavBtn.onClick.RemoveListener(this.OnClickShopNavButton);
        if (bind)
        {
            this.shopNavBtn.onClick.AddListener(this.OnClickShopNavButton);
        }
    }

    private void OnClickShopNavButton()
    {
        // 未解锁：不响应点击（防止通过代码强行触发）
        if (!this.IsShopUnlocked())
        {
            return;
        }
        // 统一走 MainMgr.ChangeTab -> MainViewMiddle.OnChangeTab 的路径（逻辑对齐 Level/Solider）
        MainMgr.Instance.OnChangeTab(this.shopNavBtn);
    }

    private void RefreshShopNavUnlock()
    {
        if (this.shopNavBtn == null)
        {
            return;
        }

        bool unlocked = this.IsShopUnlocked();
        // 双保险：interactable + enabled（防止其它脚本把 interactable 改回 true）
        this.shopNavBtn.interactable = unlocked;
        this.shopNavBtn.enabled = unlocked;
        if (this.shopNavLockGo != null)
        {
            this.shopNavLockGo.SetActive(!unlocked);

            // 锁显示时阻挡射线，避免“锁图标盖上但还能点穿”
            CanvasGroup cg = this.shopNavLockGo.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = this.shopNavLockGo.AddComponent<CanvasGroup>();
            }
            cg.blocksRaycasts = !unlocked;
            cg.interactable = !unlocked;
        }

        // 未解锁时按钮 Button.enabled=false（TabControl 的页签切换监听一并失效），点击无任何反馈；
        // 在按钮最上层盖一张透明射线捕获层，仅未解锁时激活，把点击转化为解锁条件飘字提示。
        GameObject lockedClick = this.EnsureShopNavLockedClickCatcher();
        if (lockedClick != null)
        {
            lockedClick.SetActive(!unlocked);
        }

        // 锁住时红点不显示
        if (!unlocked && this.shopNavRedGo != null)
        {
            this.shopNavRedGo.SetActive(false);
        }
    }

    private void BindShopRedEvents(bool bind)
    {
        if (ShopMgr.Instance == null)
        {
            return;
        }
        ShopMgr.Instance.RefreshShop -= this.OnShopStateChanged;
        ShopMgr.Instance.RefreshDailyReward -= this.OnShopStateChanged;
        ShopMgr.Instance.BuyItem -= this.OnShopBuyItem;
        ShopMgr.Instance.ClaimDailyReward -= this.OnShopClaimDailyReward;

        if (bind)
        {
            ShopMgr.Instance.RefreshShop += this.OnShopStateChanged;
            ShopMgr.Instance.RefreshDailyReward += this.OnShopStateChanged;
            ShopMgr.Instance.BuyItem += this.OnShopBuyItem;
            ShopMgr.Instance.ClaimDailyReward += this.OnShopClaimDailyReward;
        }
    }

    private void OnShopBuyItem(ShopItemData _)
    {
        this.RefreshShopNavRed();
    }

    private void OnShopClaimDailyReward(int _)
    {
        this.RefreshShopNavRed();
    }

    private void OnShopStateChanged()
    {
        this.RefreshShopNavRed();
    }

    private void RefreshShopNavRed()
    {
        if (this.shopNavRedGo == null)
        {
            return;
        }
        if (!this.IsShopUnlocked() || ShopMgr.Instance == null)
        {
            this.shopNavRedGo.SetActive(false);
            return;
        }

        bool show = ShopMgr.Instance.HasFreeDailyReward() || ShopMgr.Instance.HasFreeShopItem();
        this.shopNavRedGo.SetActive(show);
    }

    /// <summary>
    /// 外部刷新商城入口状态（用于关卡推进后，主界面已打开但未重新 Show 的场景）
    /// </summary>
    public void RefreshShopEntryState()
    {
        // 可能在 Show 之前被调用：尝试绑定一次按钮引用
        if (this.shopNavBtn == null)
        {
            this.BindShopNavButton();
        }
        this.RefreshShopNavUnlock();
        this.RefreshShopNavRed();
    }

    /// <summary>
    /// 创建（仅一次）商城按钮未解锁时的透明点击捕获层。
    /// 不能改为放开按钮可点击来弹提示：TabControl 给所有页签按钮挂了切换监听，
    /// 且该监听先于本类的解锁门禁执行，会直接切进商城绕过锁。
    /// </summary>
    private GameObject EnsureShopNavLockedClickCatcher()
    {
        if (this.shopNavLockedClickGo != null)
        {
            return this.shopNavLockedClickGo;
        }
        if (this.shopNavBtn == null)
        {
            return null;
        }

        GameObject go = new GameObject("LockedClickCatcher");
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.SetParent(this.shopNavBtn.transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        // 盖在按钮全部内容（含 lock 图标）之上，优先命中射线
        go.transform.SetAsLastSibling();

        Image img = go.AddComponent<Image>();
        img.color = Color.clear; // 纯射线捕获，不绘制
        img.raycastTarget = true;

        EventClick evt = go.AddComponent<EventClick>();
        evt.callBack = this.OnClickLockedShopNav;

        this.shopNavLockedClickGo = go;
        return go;
    }

    private void OnClickLockedShopNav()
    {
        // 解锁条件是“段位”(LevelRef.level，非关卡序号)：优先用配置的段位名(如“黑铁2段”)，
        // 玩家口径即“打到该段位”；取不到段位名时回退为段位序号。
        string divisionName = "";
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.TryGetLevelRefByLevel(SHOP_UNLOCK_NEED_MAX_LEVEL, out LevelRef needRef) && needRef != null)
            {
                divisionName = needRef.scoreName;
            }
        }
        catch { }

        if (!string.IsNullOrEmpty(divisionName))
        {
            PromptMgr.Instance.ShowRollPrompt($"段位达到{divisionName}后解锁商城");
        }
        else
        {
            PromptMgr.Instance.ShowRollPrompt($"段位达到{SHOP_UNLOCK_NEED_MAX_LEVEL}后解锁商城");
        }
    }

    private bool IsShopUnlocked()
    {
        int maxLv = 0;
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
            {
                maxLv = LevelMgr.Instance.data.levelRef.level;
            }
        }
        catch
        {
            maxLv = 0;
        }
        return maxLv >= SHOP_UNLOCK_NEED_MAX_LEVEL;
    }

    private static Transform FindChildByName(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name))
        {
            return null;
        }
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == name)
            {
                return all[i];
            }
        }
        return null;
    }
}
