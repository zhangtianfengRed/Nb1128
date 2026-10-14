/// <summary>
/// 
/// 长工
/// 2025-11-03 19:42
/// </summary>
public class CardItemData:BaseData
{
    //
    public int id;
    
    //
    public CardRef Ref;
    //
    public int num;
    
    public override void Init()
    {
        base.Init();
        
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(CardRef Ref)
    {
        this.Ref = Ref;
        this.id = Ref.id;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeNum(int val)
    {
        this.num += val;
    }
}