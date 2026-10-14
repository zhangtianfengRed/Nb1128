/// <summary>
/// 
/// 长工
/// 2023-10-25 19:58
/// </summary>
public class BackstabSkillData : BaseSkillData
{
    public int hurtNum = 1;//伤害次数
    public int hurtNumMax = 1;//伤害次数

    public override void SetRef(SkillRef Ref)
    {
        base.SetRef(Ref);
        this.Ref = Ref;
        this.hurtNum = 0;
        this.hurtNumMax = Ref.para1;
    }
}