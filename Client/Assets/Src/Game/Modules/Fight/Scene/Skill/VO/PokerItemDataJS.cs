/// <summary>
/// 计数球
/// 长工
/// 2025-03-11 16:30
/// </summary>
public class PokerItemDataJS : BasePokerItemData
{
    //
    public int currNum;

    public override void Init()
    {
        base.Init();

    }
    public override void OnReset()
    {
        base.OnReset();
        this.currNum = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeNum()
    {
        this.currNum++;
    }
    /// <summary>
    /// 是否释放
    /// </summary>
    public bool IsRelease()
    {
        return currNum >= skillRef.para1;
    }
}