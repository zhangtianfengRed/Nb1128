/// <summary>
/// 
/// 长工
/// 2023-01-10 11:38
/// </summary>
public class BaseRole : BaseUI
{
    //
    private static int LivingNum;
    public int id;

    public override void Init<T>(T vo)
    {
        this.id = BaseRole.LivingNum++;
        base.Init(vo);
    }
    public override void Init()
    {
        this.id = BaseRole.LivingNum++;
        base.Init();
    }

    public override void Hide()
    {
        base.Hide();

    }
}