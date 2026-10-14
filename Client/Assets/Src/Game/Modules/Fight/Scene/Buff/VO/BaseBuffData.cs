/// <summary>
/// 
/// 长工
/// 2023-08-23 15:17
/// </summary>
public class BaseBuffData : BaseData
{
    //
    public EBuffType type;
    public float buffVal;
    public float buffTime;
    public string buffName;
    public string buffLink;
    public bool isCover;
    //
    public BaseLiving sourceLiving;
    public BaseLiving target;
    public BuffRef Ref;
    // public SkillRef skillRef;

    /// <summary>
    /// 
    /// </summary>
    public virtual void SetRef(BuffRef Ref)
    {
        this.Ref = Ref;
        this.type = (EBuffType)Ref.type;
        this.buffLink = Ref.link;
        this.buffTime = Ref.para1 / 1000f;
        this.buffVal = Ref.para2 / 1000f;
    }
}