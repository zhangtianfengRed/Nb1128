using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-12-08 16:17
/// </summary>
public class BasePropListItemData : BaseData
{
    public int num;
    public string url;
    // public string url;
    public int type;
    public ItemRef Ref;
    public Vector3 pos;
    // public HeroRef heroRef;
    public override void Init()
    {
        base.Init();

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(ItemRef Ref)
    {
        this.Ref = Ref;
        this.url = Ref.icon;
    }
    // public void SetHeroRef(HeroRef heroRef)
    // {
    //     this.heroRef = heroRef;
        
    //     this.SetRef(PropMgr.Instance.GetItemRef(heroRef.itemId));
    //     // this.url = Ref.icon;
    // }
}