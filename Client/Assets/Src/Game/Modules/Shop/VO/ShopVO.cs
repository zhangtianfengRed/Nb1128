/// <summary>
/// 商店数据VO
/// 长工
/// 2025-01-XX
/// </summary>
public class ShopVO : BaseVO
{
    private string lastRefreshDate;//最后刷新日期
    private string shopItemsStr;//商店物品列表（格式：shopId,itemId,num,buyCount;...）
    private string dailyRewardDate;//每日奖励最后刷新日期
    private string dailyRewardItemsStr;//每日奖励物品列表（格式：rewardId,itemId,num;...）
    private int dailyRewardCurrRound;//当前奖励轮次

    public string LastRefreshDate { get => lastRefreshDate; set { lastRefreshDate = value; this.saveData(); } }
    public string ShopItemsStr { get => shopItemsStr; set { shopItemsStr = value; this.saveData(); } }
    public string DailyRewardDate { get => dailyRewardDate; set { dailyRewardDate = value; this.saveData(); } }
    public string DailyRewardItemsStr { get => dailyRewardItemsStr; set { dailyRewardItemsStr = value; this.saveData(); } }
    public int DailyRewardCurrRound { get => dailyRewardCurrRound; set { dailyRewardCurrRound = value; this.saveData(); } }

    public ShopVO(string nameId = "ShopVO") : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.lastRefreshDate = "";
        this.shopItemsStr = "";
        this.dailyRewardDate = "";
        this.dailyRewardItemsStr = "";
        this.dailyRewardCurrRound = 0;
    }
    public override void getData()
    {
        PlayerPrefsUtils.GetObj<ShopVO>(this, this.nameId);
    }
    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<ShopVO>(this, this.nameId);
    }
    public override void OnResetBySecondDay()
    {
        base.OnResetBySecondDay();
        // 每日重置时清空商店物品，等待刷新
        this.shopItemsStr = "";
        // 每日重置时清空每日奖励，等待刷新
        this.dailyRewardItemsStr = "";
        this.dailyRewardCurrRound = 0;
    }
}

