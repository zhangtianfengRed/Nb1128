/// <summary>
/// 
/// 长工
/// 2023-10-10 10:27
/// </summary>
public class FightWinPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<FightWinView>("Fight/FightWinUI");
    }
    public override void Show()
    {
        base.Show();
        // FightMgr.Instance.OnChangeLevelResult(true);
    }
    public override void Hide()
    {
        base.Hide();

    }
}