/// <summary>
/// 
/// 长工
/// 2024-09-27 10:34
/// </summary>
public class ThreeChoiceItemData : BaseData
{
    //
    public ChoiceRef Ref;
    public BaseWeaponRef targetRef;
    // public EWeaponBagItemType bagItemType;


    //
    public int index;
    // public int id;

    //需要金币
    public int price;
    public string name;
    public string des;
    public string iconUrl;
    public int quality = 1;//品质
    //
    public SkillRef skillRef;

    public EChoiceType type;
    public override void Init()
    {
        base.Init();

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(ChoiceRef Ref)
    {
        this.Ref = Ref;
        this.name = Ref.name;
        this.type = (EChoiceType)Ref.type;

    }
    /// <summary>
    /// 
    /// </summary>
    // public void SetWeapon(WeaponRef weaponRef)
    // {
    //     this.iconUrl = weaponRef.icon;
    //     this.price = weaponRef.price;
    //     this.des = weaponRef.des;
    //     this.targetRef = weaponRef;
    //     this.type = EChoiceType.Weapon;
    //     this.quality = 1;
    // }
    /// </summary>
    // public void SetFrontweapon(FrontWeaponRef weaponRef)
    // {
    //     this.iconUrl = weaponRef.icon;
    //     this.price = weaponRef.price;
    //     this.des = weaponRef.des;
    //     this.targetRef = weaponRef;
    //     this.type = EChoiceType.Frontweapon;
    //     this.quality = 1;
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnFree()
    {
        this.price = 0;
    }
}
