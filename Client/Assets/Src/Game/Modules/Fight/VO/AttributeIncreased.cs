/// <summary>
/// 增伤
/// 长工
/// 2025-03-10 20:04
/// </summary>
public class AttributeIncreased : BaseAttribute
{
    //
    public float attMultiple;
    
    public override void Clear()
    {
        base.Clear();
        this.attMultiple = 1;
    }
}