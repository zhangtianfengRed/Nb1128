using System.Collections.Generic;
/// <summary>
/// 地图数据
/// 长工
/// 2023-08-18 12:57
/// </summary>
public class MapData : BaseData
{
    public List<BaseLiving> livingsA = new List<BaseLiving>();//活物
    public List<BaseLife> buildA = new List<BaseLife>();//建筑
    public BaseHome homeA;//A

    public List<BaseLiving> livingsB = new List<BaseLiving>(); //b活物
    public BaseHome homeB;//A

    public List<BaseProp> porps = new List<BaseProp>(); //道具
    public List<LivingBar> lifeBars = new List<LivingBar>(); //血条

    //
    public EnemyData enemyData;
    public FightStatisticsDate fightStatisticsDate;
    // public MainCopyData mainCopyData;
    public FightBgData fightBgData;
    public FightUIData fightUIData;
    public SkillCenterData skillData;
    public DrumData drumData;

    //暂停
    public bool isPause;
    public bool isStart;
    public float time;
    public float fightTimeSpeed = 1;
    public bool isSpeedUnlocked = false; // 本局是否已解锁倍速功能

    public override void Init()
    {
        base.Init();
        this.enemyData = new EnemyData();
        this.fightBgData = new FightBgData();
        this.fightStatisticsDate = new FightStatisticsDate();
        this.fightUIData = new FightUIData();
        this.skillData = new SkillCenterData();
        this.drumData = new DrumData();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsMaxSpeed()
    {
        return this.fightTimeSpeed >= 3;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnPrepare()
    {
        this.fightStatisticsDate.OnPrepare();
        this.enemyData.OnPrepare();
    }

    public void OnStartNextLevelStep()
    {
        this.livingsA.Clear();
        this.livingsB.Clear();

        this.enemyData.OnStartNextLevelStep();
        this.fightStatisticsDate.OnStartNextLevelStep();
        this.skillData.OnStartNextLevelStep();
    }
    public void OnStartArrange()
    {
        this.enemyData.OnStartArrange();
    }
    public void OnStartAttack()
    {
        this.enemyData.OnStartAttack();
        // this.enemyData.isLevelStepEnd = false;
        this.isStart = true;
        this.time = 0;
    }
    public void OnStopAttack()
    {
        this.enemyData.OnStopAttack();
    }
    public override void OnReset()
    {
        base.OnReset();

        this.livingsA.Clear();
        this.livingsB.Clear();
        // this.barbetteA.Clear();
        // this.buildA.Clear();
        this.fightBgData.OnReset();
        this.fightUIData.OnReset();
        this.enemyData.OnReset();
        this.skillData.OnReset();
        this.fightStatisticsDate.OnReset();
        this.drumData.OnReset();
        this.isPause = false;
        this.fightTimeSpeed = 1;
        this.isSpeedUnlocked = false;
    }
}