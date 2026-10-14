/// <summary>
/// 
/// 长工
/// 2024-12-08 16:09
/// </summary>
public class PropListPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<PropListView>("Prop/PropListViewUI", GameUI.Instance.ui);

    }
    public override void Show<T>(T t)
    {
        base.Show(t);
        this.view.Show(t);
    }
    public override void Hide()
    {
        base.Hide();

    }
}