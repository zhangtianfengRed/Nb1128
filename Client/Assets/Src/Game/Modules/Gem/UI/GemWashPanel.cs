/// <summary>
/// 宝石洗炼全屏界面。
/// </summary>
public class GemWashPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<GemWashView>("Gem/GemWashUI", GameUI.Instance.ui);
    }

    public override async System.Threading.Tasks.Task InitAsync()
    {
        base.Init();
        await this.InitViewAddressableAsync<GemWashView>(GemAddressables.GemWashUI, GameUI.Instance.ui);
    }

    public override void Show()
    {
        if (this.view is GemWashView v)
        {
            v.Show();
        }

        base.Show();
    }
}
