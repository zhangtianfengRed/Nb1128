/// <summary>
/// 主界面背包弹窗。
/// </summary>
public class BagPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<BagView>("Bag/BagUI", GameUI.Instance.ui);
    }

    public override async System.Threading.Tasks.Task InitAsync()
    {
        base.Init();
        await this.InitViewAddressableAsync<BagView>(GemAddressables.BagUI, GameUI.Instance.ui);
    }

    public override void Show()
    {
        if (this.view is BagView v)
        {
            v.Show();
        }

        base.Show();
    }
}
