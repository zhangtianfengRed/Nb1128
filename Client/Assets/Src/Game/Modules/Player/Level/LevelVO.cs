/// <summary>
/// 
/// 长工
/// 2024-10-12 11:36
/// </summary>
public class LevelVO : BaseVO
{
    private int levelId;
    public int LevelId { get => levelId; set { levelId = value; this.saveData(); } }
    private int passLevelId;
    public int PassLevelId { get => passLevelId; set { passLevelId = value; this.saveData(); } }
    private int levelStep;
    public int LevelStep { get => levelStep; set { levelStep = value; this.saveData(); } }
    private string levelTreasureList;
    public string LevelTreasureList { get => levelTreasureList; set { levelTreasureList = value; this.saveData(); } }

    public LevelVO(string nameId = "LevelVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.levelId = 1001001;
        this.levelStep = 0;
        this.passLevelId = 0;
        this.levelTreasureList = "";
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<LevelVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<LevelVO>(this, this.nameId);
    }

}