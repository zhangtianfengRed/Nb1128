/// <summary>
/// 
/// 长工
/// 2023-10-28 16:52
/// </summary>
public class FightRewordItemData : BaseData
{
    //
    public float multiple;
    public int roleType;
    public SkillRef Ref;
    public EFightRewordType type;

}
public enum EFightRewordType
{
    Skill,//防御
    Attribute,//属性
}