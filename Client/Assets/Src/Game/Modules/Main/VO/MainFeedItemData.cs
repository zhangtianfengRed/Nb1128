/// <summary>
/// 
/// 长工
/// 2025-02-11 10:10
/// </summary>
public class MainFeedItemData : BaseData
{
    private static int id = 0;
    //
    public ItemRef itemRef;
    //
    public int index;

    //
    public int currHp;
    public int HpMax;
    public int expMax;
    public float oneHpAddExp;

    public override void Init()
    {
        base.Init();
        this.index = id++;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(ItemRef itemRef)
    {
        this.itemRef = itemRef;
        // this.HpMax = this.currHp = itemRef.para1;
        // this.expMax = itemRef.para2;
        // this.oneHpAddExp = itemRef.para2 / (float)itemRef.para1;
    }
}