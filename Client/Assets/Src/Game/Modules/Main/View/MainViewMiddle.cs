using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>
/// 
/// 长工
/// 2024-10-11 20:36
/// </summary>
public class MainViewMiddle : BaseMainView
{
    //
    private BaseMainTabView view;
    private Dictionary<EMainTab, BaseMainTabView> views;
    private MainViewLeft leftView;
    private MainViewRight rightView;
    private int tabSwitchToken;
    //
    // private MainGrazingView grazingView;

    public override void Init()
    {
        this.ui = this.transform.Find("middle").gameObject;
        base.Init();
        // this.outVec = this.initVec + Vector3.up * 300;
        this.views = new Dictionary<EMainTab, BaseMainTabView>();
        // 获取MainViewLeft引用
        MainView mainView = this.transform.parent.GetComponent<MainView>();
        if (mainView != null)
        {
            this.leftView = mainView.GetComponent<MainViewLeft>();
        }
        if (this.leftView == null)
        {
            this.leftView = this.transform.parent.GetComponentInChildren<MainViewLeft>();
        }
        if (mainView != null)
        {
            this.rightView = mainView.GetComponent<MainViewRight>();
        }
        if (this.rightView == null)
        {
            this.rightView = this.transform.parent.GetComponentInChildren<MainViewRight>();
        }
        // this.InitGrazing();
    }
    /// <summary>
    /// 
    /// </summary>
    // private void InitGrazing()
    // {
    //     string url = UIMgr.URL_UI + "Main/Grazing/MainGrazingUI";
    //     this.grazingView = UIMgr.Instance.AddPrefab<MainGrazingView>(url, this.ui.transform.Find("Box").gameObject);
    // }
    public override void Show()
    {
        base.Show();

        if (this.view && !this.view.IsShow)
        {
            this.view.Show();
        }
        // this.grazingView.Show();
    }
    public override void Hide()
    {
        this.CancelPendingSwitch();
        base.Hide();
        if (this.view)
        {
            this.view.Hide();
        }
        // this.grazingView.Hide();

    }
    public void CancelPendingSwitch()
    {
        ++this.tabSwitchToken;
    }

    private void OnDisable()
    {
        this.CancelPendingSwitch();
    }

    private void OnDestroy()
    {
        this.CancelPendingSwitch();
    }
    /// <summary>
    /// Tab 切换（优化版）：
    /// - 若目标 tab 需要异步加载，则不提前隐藏当前 tab；先显示全屏加载 overlay，加载完成后再切换。
    /// - 切换真正完成后，通过回调通知外层更新主界面信息层显隐。
    /// </summary>
    public void OnChangeTab(EMainTab targetTab, Action<EMainTab> onTabCommitted = null)
    {
        // token 防抖：避免快速切换 tab 时，异步回调又把旧 tab 的 view 创建出来
        int token = ++this.tabSwitchToken;

        // 已存在：直接切换（不需要 overlay）
        if (this.views != null && this.views.TryGetValue(targetTab, out var existing) && existing != null)
        {
            CommitSwitch(existing, targetTab, onTabCommitted);
            return;
        }

        switch (targetTab)
        {
            case EMainTab.Store:
                SwitchToStoreAsync(token, onTabCommitted);
                return;
            case EMainTab.Solider:
                SwitchToSoliderAsync(token, onTabCommitted);
                return;
            case EMainTab.Fight:
                {
                    var v = this.AddView<MainLevelView>(UIMgr.URL_UI + "Main/MainLevelUI");
                    if (v != null)
                    {
                        this.views[targetTab] = v;
                        CommitSwitch(v, targetTab, onTabCommitted);
                    }
                    return;
                }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private T AddView<T>(string url) where T : BaseMainTabView
    {
        T view = UIMgr.Instance.ShowItem<T>(url, this.ui.gameObject);
        return view;
    }

    private void CommitSwitch(BaseMainTabView newView, EMainTab tab, Action<EMainTab> onTabCommitted)
    {
        // 先隐藏旧 tab（真正切换时才隐藏，避免“加载中就把当前界面藏了”）
        if (this.view != null && this.view != newView)
        {
            this.view.Hide();
        }

        this.view = newView;
        if (this.view != null && !this.view.IsShow)
        {
            this.view.Show();
        }

        // 根据切换的界面控制按钮显示/隐藏（在真正切换完成后再改）
        if (this.leftView != null)
        {
            if (tab == EMainTab.Solider) this.leftView.HideButtons();
            else this.leftView.ShowButtons();
        }
        if (this.rightView != null)
        {
            if (tab == EMainTab.Solider) this.rightView.HideBagButton();
            else this.rightView.ShowBagButton();
        }

        onTabCommitted?.Invoke(tab);
    }

    private async void SwitchToStoreAsync(int token, Action<EMainTab> onTabCommitted)
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            // 预热：保证 Prefab/Main/MainShopUI 已经在 ResMgr 缓存里
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(UIMgr.URL_UI + "Main/MainShopUI");

            // 异步期间可能已经切走了，或者 view 被销毁
            if (this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }
            if (token != this.tabSwitchToken)
            {
                return;
            }

            if (this.views.ContainsKey(EMainTab.Store))
            {
                CommitSwitch(this.views[EMainTab.Store], EMainTab.Store, onTabCommitted);
                return;
            }

            var v = this.AddView<MainShopTabView>(UIMgr.URL_UI + "Main/MainShopUI");
            if (v != null)
            {
                this.views[EMainTab.Store] = v;
                CommitSwitch(v, EMainTab.Store, onTabCommitted);
            }
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    private async void SwitchToSoliderAsync(int token, Action<EMainTab> onTabCommitted)
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            // 预热：把士兵页相关 prefab 写入 ResMgr 缓存（否则从 Resources 路径将找不到）
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(UIMgr.URL_UI + "Main/Unit/MainSoliderUI");
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(UIMgr.URL_UI + "Main/Unit/MainSoliderItemUI");
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(UIMgr.URL_UI + "Main/Unit/MainUnlockSoliderUI");
            await ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(UIMgr.URL_UI + "Main/Unit/MainSoliderInfoUI");

            // 异步期间可能已经切走了，或者 view 被销毁
            if (this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            {
                return;
            }
            if (token != this.tabSwitchToken)
            {
                return;
            }

            if (this.views.ContainsKey(EMainTab.Solider))
            {
                CommitSwitch(this.views[EMainTab.Solider], EMainTab.Solider, onTabCommitted);
                return;
            }

            var v = this.AddView<MainSoliderView>(UIMgr.URL_UI + "Main/Unit/MainSoliderUI");
            if (v != null)
            {
                this.views[EMainTab.Solider] = v;
                CommitSwitch(v, EMainTab.Solider, onTabCommitted);
            }
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

}
