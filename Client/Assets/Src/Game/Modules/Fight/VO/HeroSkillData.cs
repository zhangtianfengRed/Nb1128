/// <summary>
/// 
/// 长工
/// 2023-11-21 16:43
/// </summary>
public class HeroSkillData
{
    public SkillRef Ref;
    public float releaseTime = -1000;//释放的时间
    public float cdTime = 0;

    public virtual void SetRef(SkillRef Ref)
    {
        this.Ref = Ref;
        // this.cdTime = Ref.CD / 1000f;
        this.releaseTime = -1000;
    }
}