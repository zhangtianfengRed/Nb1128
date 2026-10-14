/// <summary>
/// 
/// 长工
/// 2023-06-08 20:32
/// </summary>
public class GuideData : BaseData
{
    //
    public bool isStart;
    public bool isGuide = true;

    //
    // public GuideRef guideRef;
    public GuideItemData itemData;
    // public GuideItemData nextItemData;
    //
    // public Dictionary<int, int> dropProps = new Dictionary<int, int>();

    /// <summary>
    /// 
    /// </summary>
    public override void Init()
    {
        base.Init();
        // this.dropProps[1] = 2;
        // this.dropProps[2] = 1001;
        // this.dropProps[4] = 1;
        // this.dropProps[10] = 1013;

        this.itemData = new GuideItemData();
        // this.nextItemData = new GuideItemData();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsGuidePropType(int type)
    {
        if (type == 1001 || type == 1013)
        {
            return true;
        }
        return false;
    }
}