/// <summary>
/// 
/// 长工
/// 2023-10-10 10:27
/// </summary>
public class FightBalancePanel : BasePanel
{

    public override void Init()
    {
        base.Init();
        this.InitView<FightBalanceView>("Fight/FightBalanceViewUI");
    }
    public override void Show<T>(T t)
    {
        base.Show(t);
        this.View.Show(t);

        // FightMgr.Instance.OnChangeLevelResult(true);
    }
    public override void Hide()
    {
        base.Hide();

    }
}