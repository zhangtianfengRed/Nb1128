/// <summary>
/// 
/// 长工
/// 2023-10-26 19:43
/// </summary>
public class LivingBar : BaseLifeBar
{
    //
    public LifeData data;

    public override void Init()
    {
        base.Init();

    }
    public override void Show<T>(T t)
    {
        this.data = t as LifeData;
        base.Show(t);

    }
    public override void Hide()
    {
        base.Hide();

    }
}