/// <summary>
/// 
/// 长工
/// 2023-06-17 16:28
/// </summary>
public class GMVO : BaseVO
{
    //跳过新手
    private int skipGuide;
    private int showFps;
    private int isClearData;

    public int SkipGuide { get => skipGuide; set { skipGuide = value; this.saveData(); } }

    public int ShowFps { get => showFps; set { showFps = value; this.saveData(); } }

    public int IsClearData { get => isClearData; set { isClearData = value; this.saveData(); } }

    public GMVO(string nameId = "GMVO") : base(nameId)
    {

    }

    public override void OnReset()
    {
        this.skipGuide = 0;
        this.showFps = 0;
        this.isClearData = 0;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<GMVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<GMVO>(this, this.nameId);
    }

}