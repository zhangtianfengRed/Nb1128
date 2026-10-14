/// <summary>
/// 宝石选择弹窗。
/// </summary>
public class GemSelectPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<GemSelectView>("Gem/GemSelectUI", GameUI.Instance.ui);
    }

    public override async System.Threading.Tasks.Task InitAsync()
    {
        base.Init();
        await this.InitViewAddressableAsync<GemSelectView>(GemAddressables.GemSelectUI, GameUI.Instance.ui);
    }

    public override void Show<T>(T t)
    {
        // 先走 BasePanel.ShowFun（若已在显示会先 Hide），再刷新 View，避免 v.Show 建完列表后被 Hide 关掉
        base.Show(t);
        if (this.view is GemSelectView v)
        {
            v.Show(t);
        }
    }
}
