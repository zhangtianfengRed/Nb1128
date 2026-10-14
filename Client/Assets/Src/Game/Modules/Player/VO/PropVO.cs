
public class PropVO : BaseVO
{
    private string itemListStr;//挖掘掉落
    // private string placeDropList;//景点掉落
    // private string equipBagList;//装备列表
    // private int resurrection;//复活石
    // private int medicine;//药

    public string ItemListStr { get => itemListStr; set { itemListStr = value; this.saveData(); } }

    // public string PlaceDropList { get => placeDropList; set { placeDropList = value; this.saveData(); } }
    // public string EquipBagList { get => equipBagList; set { equipBagList = value; this.saveData(); } }
    // public int Resurrection { get => resurrection; set { resurrection = value; this.saveData(); } }
    // public int Medicine { get => medicine; set { medicine = value; this.saveData(); } }

    public PropVO(string nameId = "PropVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.itemListStr = "";
        // this.equipBagList = "";
        // this.resurrection = 2;
        // this.medicine = 10;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<PropVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<PropVO>(this, this.nameId);
    }
}