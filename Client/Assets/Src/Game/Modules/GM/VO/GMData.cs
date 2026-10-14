/// <summary>
/// 
/// 长工
/// 2023-06-17 16:33
/// </summary>
public class GMData : BaseData
{
    // ture为跳过
    public bool isSkipGuide = false;
    public override void OnReset()
    {
        base.OnReset();
        this.isSkipGuide = false;
    }
}