using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2023-08-23 10:34
/// </summary>
public class FightFailView : BaseMaskView
{
    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.FightFail;

        Button btn;

        btn = this.transform.Find("bottom/nextBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnNext);

        // btn = this.transform.Find("Button_Continue").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnNext);

        // btn = this.transform.Find("Button_Gem").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnNext);

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnNext()
    {
        this.OnClose();

        // RoundRecruit/RoundSkill UI 使用 Addressables 资源；退出战斗时若释放预加载资源而面板仍被缓存复用，
        // WebGL 下可能出现“引用丢失/白图”。这里先销毁面板实例再释放资源。
        PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);

        // 退出战斗：先清空对象池实例，再释放预加载资源并触发 UnloadUnusedAssets（避免池内实例依赖被卸载）。
        FightPoolMgr.Instance.ClearAll(true);
        FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(true);
        PanelMgr.Instance.DisposePanelIfExists(PanelId.Fight);
        PanelOpen.Main();

        // FightMgr.Instance.OnStartFight();
    }
}