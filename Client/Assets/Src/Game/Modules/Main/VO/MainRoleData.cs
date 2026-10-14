using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2023-10-27 10:54
/// </summary>
public class MainRoleData : BaseData
{
    //
    public List<EquipRef> equipRefs;
    public HeroRef heroRef;
    //
    // public float currMoveSpeed = 1f;
    // public int posIndex = 0;//移动点
    //
    //
    public float currExp;

    public override void Init()
    {
        base.Init();

        this.equipRefs = new List<EquipRef>();
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(HeroRef heroRef)
    {
        this.heroRef = heroRef;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddExp(float exp)
    {
        // this.currExp += exp;
        // if (this.currExp >= this.heroRef.exp)
        // {
        //     this.currExp -= this.heroRef.exp;
            
        //     this.SetRef(HeroMgr.Instance.GetNextLvRef(this.heroRef));
        // }
    }
}