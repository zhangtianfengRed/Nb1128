/// <summary>
/// 
/// 长工
/// 2023-07-05 11:54
/// </summary>
public class SDKVO : BaseVO
{
    private string lvCosttime;//等级间隔
    private int beflevel;//等级间隔

    public string LvCosttime { get => lvCosttime; set { lvCosttime = value; this.saveData(); } }

    public int Beflevel { get => beflevel; set { beflevel = value; this.saveData(); } }

    public SDKVO(string nameId = "SDKVO") : base(nameId)
    {
        this.lvCosttime = "";
        this.beflevel = 0;
    }

    public override void OnReset()
    {
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<SDKVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<SDKVO>(this, this.nameId);
    }

}