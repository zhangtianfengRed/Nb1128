
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-12-09 21:43
/// </summary>
public class MainUnlockSoliderPanel : BasePanel
{
    private System.Threading.Tasks.Task _ensureViewTask;
    private object _pendingShowParam;
    private int _showGeneration;
    private bool _isReplacingShow;

    public override void Init()
    {
        base.Init();
        // 异步加载（Addressables/Resources 兼容）：避免缓存被清理后同步 ShowItem 找不到资源
        _ensureViewTask = EnsureViewAsync();
    }
    public override void Show<T>(T t)
    {
        // 立即设置 isShow = true，确保 FightSettlementPopupQueue 能正确检测到面板已显示
        // 避免通关奖励弹窗与解锁弹窗同时显示
        this._isReplacingShow = true;
        try
        {
            base.Show(t);
        }
        finally
        {
            this._isReplacingShow = false;
        }
        int generation = ++this._showGeneration;
        object showParam = t;
        this._pendingShowParam = showParam;
        if (this.view == null && (this._ensureViewTask == null || this._ensureViewTask.IsCompleted))
        {
            this._ensureViewTask = this.EnsureViewAsync();
        }
        this.ShowAsync(generation, showParam);
    }
    public override void Hide()
    {
        bool canceledWhileLoading = this.isShow && this._pendingShowParam != null;
        ++this._showGeneration;
        this._pendingShowParam = null;
        base.Hide();
        if (canceledWhileLoading && !this._isReplacingShow)
        {
            FullScreenLoadingOverlay.Hide();
            FightSettlementPopupQueue.NotifyUnlockSoliderClosed();
        }
    }

    private async void ShowAsync(int generation, object showParam)
    {
        try
        {
            if (_ensureViewTask != null) await _ensureViewTask;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"MainUnlockSoliderPanel 加载失败: {e}");
            this.FailPendingShow(generation);
            return;
        }

        if (generation != this._showGeneration || !this.isShow) return;
        if (this.view != null && showParam != null)
        {
            // await 已收敛，交给 View 后不再属于“加载中待显示”；避免 View 自己
            // 正常关闭时被 Hide 误判为加载取消并重复推进结算队列。
            this._pendingShowParam = null;
            try
            {
                this.view.Show(showParam);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"MainUnlockSoliderPanel 展示失败: {e}");
                this.FailPendingShow(generation);
                return;
            }
        }
        else
        {
            this.FailPendingShow(generation);
            return;
        }
    }

    private void FailPendingShow(int generation)
    {
        if (generation != this._showGeneration || !this.isShow) return;
        ++this._showGeneration;
        this._pendingShowParam = null;
        base.Hide();
        FullScreenLoadingOverlay.Hide();
        FightSettlementPopupQueue.NotifyUnlockSoliderClosed();
    }

    private async System.Threading.Tasks.Task EnsureViewAsync()
    {
        if (this.view != null) return;

        var parent = GameUI.Instance != null ? GameUI.Instance.ui : null;
        string key = UIMgr.URL_UI + "Main/Unit/MainUnlockSoliderUI";
        GameObject go = await UIMgr.Instance.AddPrefabAsync(key, parent);
        if (go == null) throw new System.InvalidOperationException($"加载解锁弹窗 Prefab 失败: {key}");

        // 复用 BasePanel.InitView 的去重逻辑（只保留第一个组件实例）
        var exist = go.GetComponents<MainUnlockSoliderView>();
        MainUnlockSoliderView v = null;
        if (exist != null && exist.Length > 0)
        {
            v = exist[0];
            for (int i = 1; i < exist.Length; i++)
            {
                if (exist[i] != null) GameObject.Destroy(exist[i]);
            }
        }
        if (v == null)
        {
            v = go.AddComponent<MainUnlockSoliderView>();
        }
        v.Init();
        this.view = v;
        if (!this.isShow) v.Hide();
    }
}
