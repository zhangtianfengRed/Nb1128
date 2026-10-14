/// <summary>
/// 
/// 长工
/// 2025-05-15 09:48
/// </summary>
public class SoliderVO : BaseVO
{
    private int homeBaseLv;
    public int HomeBaseLv { get => homeBaseLv; set { homeBaseLv = value; this.saveData(); } }

    private string soliderLvList;
    public string SoliderLvList { get => soliderLvList; set { soliderLvList = value; this.saveData(); } }

    // 有序八格候选池。以兵种 type 保存，避免兵种升级后引用 id 变化而失效。
    private string candidateSoliderTypeList;
    public string CandidateSoliderTypeList { get => candidateSoliderTypeList; set { candidateSoliderTypeList = value; this.saveData(); } }

    public SoliderVO(string nameId = "SoliderVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.soliderLvList = "";
        this.candidateSoliderTypeList = "";
        this.homeBaseLv = 1;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<SoliderVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<SoliderVO>(this, this.nameId);
    }
}
