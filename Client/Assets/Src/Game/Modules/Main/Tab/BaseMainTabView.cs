/// <summary>
/// 
/// 长工
/// 2024-10-12 11:03
/// </summary>
public class BaseMainTabView : BaseUI
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }
}