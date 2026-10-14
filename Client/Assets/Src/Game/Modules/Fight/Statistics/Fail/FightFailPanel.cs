/// <summary>
/// 
/// 长工
/// 2023-08-23 10:38
/// </summary>
public class FightFailPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<FightFailView>("Fight/FightFailUI");
    }
    public override void Show()
    {
        base.Show();
        // FightMgr.Instance.OnChangeLevelResult(false);
    }
    public override void Hide()
    {
        base.Hide();

    }
}