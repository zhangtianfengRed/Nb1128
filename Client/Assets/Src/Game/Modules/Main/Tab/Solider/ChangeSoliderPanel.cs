using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 编辑队伍界面（changeSoliderUI）面板。
/// 异步加载 Prefab 并挂载 ChangeSoliderView；关闭由 View 的按钮驱动。
/// </summary>
public class ChangeSoliderPanel : BasePanel
{
    private Task ensureViewTask;

    public override void Init()
    {
        base.Init();
        this.ensureViewTask = this.EnsureViewAsync();
    }

    public override Task InitAsync()
    {
        this.Init();
        return this.ensureViewTask ?? Task.CompletedTask;
    }

    public override void Show()
    {
        base.Show();
        if (this.view == null && (this.ensureViewTask == null || this.ensureViewTask.IsCompleted))
        {
            this.ensureViewTask = this.EnsureViewAsync();
        }
        this.ShowWhenReady();
    }

    private async void ShowWhenReady()
    {
        if (this.ensureViewTask != null)
        {
            try
            {
                await this.ensureViewTask;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"ChangeSoliderPanel 加载失败: {e}");
                return;
            }
        }
        if (this.isShow && this.view != null && !this.view.gameObject.activeSelf)
        {
            this.view.Show();
        }
    }

    private async Task EnsureViewAsync()
    {
        if (this.view != null) return;

        var parent = GameUI.Instance != null ? GameUI.Instance.ui : null;
        string key = UIMgr.URL_UI + "Main/Unit/changeSoliderUI";
        GameObject go = await UIMgr.Instance.AddPrefabAsync(key, parent);
        if (go == null) throw new System.InvalidOperationException($"加载编辑队伍 Prefab 失败: {key}");

        var exist = go.GetComponents<ChangeSoliderView>();
        ChangeSoliderView v = null;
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
            v = go.AddComponent<ChangeSoliderView>();
        }
        v.Init();
        this.view = v;
        if (!this.isShow) v.Hide();
    }
}
