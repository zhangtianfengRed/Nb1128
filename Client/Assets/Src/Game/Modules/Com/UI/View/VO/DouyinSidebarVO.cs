/// <summary>
/// 抖音侧边栏任务VO
/// </summary>
public class DouyinSidebarVO : BaseVO
{
    // 任务是否已完成（从侧边栏进入游戏）
    private int isTaskCompleted;
    public bool IsTaskCompleted 
    { 
        get => isTaskCompleted == 1; 
        set 
        { 
            isTaskCompleted = value ? 1 : 0; 
            this.saveData(); 
        } 
    }

    // 奖励是否已领取
    private int isRewardReceived;
    public bool IsRewardReceived 
    { 
        get => isRewardReceived == 1; 
        set 
        { 
            isRewardReceived = value ? 1 : 0; 
            this.saveData(); 
        } 
    }

    // 玩家已成功跳转到侧边栏后，不再提示侧边栏红点（本地持久化）。
    private int isSidebarRedDotDismissed;
    public bool IsSidebarRedDotDismissed
    {
        get => isSidebarRedDotDismissed == 1;
        set
        {
            isSidebarRedDotDismissed = value ? 1 : 0;
            this.saveData();
        }
    }

    public DouyinSidebarVO(string nameId = "DouyinSidebarVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.isTaskCompleted = 0;
        this.isRewardReceived = 0;
        this.isSidebarRedDotDismissed = 0;
    }

    public override void getData()
    {
        PlayerPrefsUtils.GetObj<DouyinSidebarVO>(this, this.nameId);
    }

    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<DouyinSidebarVO>(this, this.nameId);
    }
}

/// <summary>
/// 抖音侧边栏任务Data
/// 配置从Global表读取
/// </summary>
public class DouyinSidebarData
{
    // Global表ID：侧边栏任务奖励金币数量
    private const int GLOBAL_ID_SIDEBAR_TASK_REWARD_COIN = 1000024;

    /// <summary>
    /// 获取任务奖励金币数量（从Global表读取）
    /// </summary>
    public static int GetTaskRewardCoin()
    {
        return PlayerMgr.Instance.GetGlobalVal(GLOBAL_ID_SIDEBAR_TASK_REWARD_COIN);
    }
}
