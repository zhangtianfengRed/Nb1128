/// <summary>
/// 
/// 长工
/// 2023-10-28 16:29
/// </summary>
public class FightRewordPanel : BasePanel
{
    public override void Init()
    {
        base.Init();

        this.InitView<FightRewordView>("Fight/FightRewordUI", GameUI.Instance.ui);

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
}