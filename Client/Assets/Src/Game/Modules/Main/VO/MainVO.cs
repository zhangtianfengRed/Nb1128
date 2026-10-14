using Unity.VisualScripting;

/// <summary>
/// 
/// 长工
/// 2023-10-27 10:39
/// </summary>
public class MainVO : BaseVO
{
    //天赋解锁列表
    private string unlockListStr;
    public string UnlockListStr { get => unlockListStr; set { unlockListStr = value; this.saveData(); } }

    public MainVO(string nameId = "MainVO") : base(nameId)
    {

    }

    public override void OnReset()
    {
        base.OnReset();

        this.unlockListStr = "";
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<MainVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<MainVO>(this, this.nameId);
    }
}