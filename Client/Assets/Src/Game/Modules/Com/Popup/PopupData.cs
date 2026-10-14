/// <summary>
/// 
/// 长工
/// 2023-06-28 10:37
/// </summary>
public class PopupData
{
    public AdMgr.AdBizSlot rewardedSlot = AdMgr.AdBizSlot.Unknown;
    public struct ItemStack
    {
        public int itemId;
        public int num;
        public ItemStack(int itemId, int num)
        {
            this.itemId = itemId;
            this.num = num;
        }
    }

    public string tlile = "提示";
    /// <summary>
    /// 描述前缀：
    /// - 广告：观看广告可获得
    /// - 购买：是否花费
    /// </summary>
    public string doc;
    /// <summary>
    /// 描述中缀（可选）：购买场景用于显示“获得”
    /// </summary>
    public string doc2;

    /// <summary>
    /// 花费列表（购买场景）
    /// </summary>
    public System.Collections.Generic.List<ItemStack> costItems;
    /// <summary>
    /// 获得列表（广告/购买场景）
    /// </summary>
    public System.Collections.Generic.List<ItemStack> gainItems;
    public string okStr = "确定";
    public string allStr = "三倍领取";
    public string cancelStr = "取消";
    public int money = 0;
    public FunctionUtils.Handler allHandler;
    public FunctionUtils.Handler okHandler;
    public FunctionUtils.Handler cancelHandler;

}
