/// <summary>
/// 
/// 长工
/// 2025-03-11 16:29
/// </summary>
public class BasePokerItemData : BaseData
{
    // public PokerRef pokerRef;
    public SkillRef skillRef;
    public ESkillType type;
    //

    public override void Init()
    {
        base.Init();
        
    }
    /// <summary>
    /// 
    /// </summary>
    // public void SetPokerRef(PokerRef pokerRef)
    // {
    //     this.pokerRef = pokerRef;
    //     this.skillRef = SkillMgr.Instance.GetRef(pokerRef.skillID);
    // }
    // public virtual void SetRef(PokerRef pokerRef, SkillRef skillRef)
    // {
    //     this.pokerRef = pokerRef;
    //     this.skillRef = skillRef;

    //     this.type = (ESkillType)skillRef.type;
    // }
}