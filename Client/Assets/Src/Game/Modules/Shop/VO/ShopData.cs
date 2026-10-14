using System.Collections.Generic;
/// <summary>
/// 商店运行时数据
/// 长工
/// 2025-01-XX
/// </summary>
public class ShopData : BaseData
{
    public Dictionary<int, ShopItemData> shopItems;//商店物品数据 key=shopId
    public Dictionary<int, DailyRewardItemData> dailyRewardItems;//每日奖励物品数据 key=rewardId

    public override void Init()
    {
        base.Init();
        this.shopItems = new Dictionary<int, ShopItemData>();
        this.dailyRewardItems = new Dictionary<int, DailyRewardItemData>();
    }
    public override void OnReset()
    {
        base.OnReset();
        this.shopItems.Clear();
        this.dailyRewardItems.Clear();
    }
}
/// <summary>
/// 商店物品数据
/// </summary>
public class ShopItemData : BaseData
{
    public int shopId;//商店配置ID
    public int itemId;//物品ID
    public int num;//数量
    public int buyCount;//已购买次数
    public ShopRef shopRef;//商店配置引用

    // 最近一次发放的“实际获得”列表（用于解包类物品：显示解包结果而不是包本身）
    public List<PopupData.ItemStack> lastGrantedItems;

    public override void Init()
    {
        base.Init();
    }
    public override void OnReset()
    {
        base.OnReset();
        this.buyCount = 0;
        this.lastGrantedItems = null;
    }
}
/// <summary>
/// 每日奖励物品数据
/// </summary>
public class DailyRewardItemData : BaseData
{
    public int rewardId;//奖励配置ID
    public int itemId;//物品ID
    public int num;//数量
    public DailyRewardRef rewardRef;//奖励配置引用

    public override void Init()
    {
        base.Init();
    }
    public override void OnReset()
    {
        base.OnReset();
    }
}

