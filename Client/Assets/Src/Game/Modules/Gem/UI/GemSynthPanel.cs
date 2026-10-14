/// <summary>
/// 宝石一键合成弹窗。
/// </summary>
public class GemSynthPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<GemSynthView>("Gem/GemSynthUI", GameUI.Instance.ui);
    }

    public override async System.Threading.Tasks.Task InitAsync()
    {
        base.Init();
        await this.InitViewAddressableAsync<GemSynthView>(GemAddressables.GemSynthUI, GameUI.Instance.ui);
    }

    public override void Show()
    {
        if (this.view is GemSynthView v)
        {
            v.Show();
        }

        base.Show();
    }
}
