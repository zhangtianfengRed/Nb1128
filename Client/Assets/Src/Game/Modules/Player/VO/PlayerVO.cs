
public class PlayerVO : BaseVO
{
    private int lv;//人物等级
    private int exp;//人物经验


    private int money;
    public int Money { get => money; set { money = value; this.saveData(); } }
    private int diamond;
    public int Diamond { get => diamond; set { diamond = value; this.saveData(); } }

    // private int propNum;
    // private int taskRefId; //任务ID;
    // private int currtaskNum; //当前任务完成次数;
    private int guideId; //新手ID;
    private int gameTime; //游戏时长;
    private string offlineTime; //下线时间;

    // private int storyPlaceId; //对话景点id;
    // private string moduleOpenTypeList; //功能开放列表;


    public int Lv { get => lv; set { lv = value; this.saveData(); } }
    public int Exp { get => exp; set { exp = value; this.saveData(); } }


    // public int TaskRefId { get => taskRefId; set { taskRefId = value; this.saveData(); } }
    // public int CurrtaskNum { get => currtaskNum; set { currtaskNum = value; this.saveData(); } }
    public int GuideId { get => guideId; set { guideId = value; this.saveData(); } }
    public int GameTime { get => gameTime; set { gameTime = value; this.saveData(); } }
    // public int PropNum { get => propNum; set { propNum = value; this.saveData(); } }

    // public int StoryPlaceId { get => storyPlaceId; set { storyPlaceId = value; this.saveData(); } }

    // public string ModuleOpenTypeList { get => moduleOpenTypeList; set { moduleOpenTypeList = value; this.saveData(); } }

    public string OfflineTime { get => offlineTime; set { offlineTime = value; this.saveData(); } }
    private string name; //名称;
    public string Name { get => name; set { name = value; this.saveData(); } }
    private int headId; 
    public int HeadId { get => headId; set { headId = value; this.saveData(); } }
    private int score;//积分
    public int Score { get => score; set { score = value; this.saveData(); } }
    private int speedAdWatchCount; // 倍速广告观看次数
    public int SpeedAdWatchCount { get => speedAdWatchCount; set { speedAdWatchCount = value; this.saveData(); } }

    // 战斗倍速偏好（1/2/3），用于跨回合/跨战斗保持玩家选择
    private int fightSpeedPref = 1;
    public int FightSpeedPref { get => fightSpeedPref; set { fightSpeedPref = value; this.saveData(); } }

    /// <summary>
    /// 难度波动循环索引（0~6）：
    /// 简单 -> 困难 -> 简单 -> 噩梦 -> 简单 -> 困难 -> 噩梦 -> 循环
    /// 说明：每个“完整对局”（胜利/失败）推进一次；主动退出不推进。
    /// </summary>
    private int difficultyWaveIndex = 0;
    public int DifficultyWaveIndex { get => difficultyWaveIndex; set { difficultyWaveIndex = value; this.saveData(); } }

    /// <summary>
    /// 已解锁的“英雄碎片(ItemId)”列表，逗号分隔（例如 "1001,1002,"）
    /// - 仅用于控制“战斗随机掉落池”是否包含该碎片
    /// - 不影响商店购买/配置发放
    /// </summary>
    private string unlockedFragmentList;
    public string UnlockedFragmentList { get => unlockedFragmentList; set { unlockedFragmentList = value; this.saveData(); } }

    private int tencentRegisterAt;
    public int TencentRegisterAt { get => tencentRegisterAt; set { tencentRegisterAt = value; this.saveData(); } }

    private int tencentLastActiveAt;
    public int TencentLastActiveAt { get => tencentLastActiveAt; set { tencentLastActiveAt = value; this.saveData(); } }

    public PlayerVO(string nameId = "PlayerVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.lv = 1;
        this.exp = 0;
        this.money = 500;
        this.diamond = 0;
        // this.taskRefId = 1001001;
        // this.currtaskNum = 0;
        // this.guideId = (int)EGuideId.ID_10003;
        this.guideId = (int)EGuideId.StartId;
        this.gameTime = 0;
        // this.propNum = 0;
        // this.storyPlaceId = 1001;
        this.offlineTime = "";
        // this.moduleOpenTypeList = "";
        this.name = "玩家";
        this.headId = 1001001;
        this.score = 0;
        this.speedAdWatchCount = 0;
        this.fightSpeedPref = 1;
        this.difficultyWaveIndex = 0;
        this.unlockedFragmentList = "";
        this.tencentRegisterAt = 0;
        this.tencentLastActiveAt = 0;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<PlayerVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<PlayerVO>(this, this.nameId);
    }
}
