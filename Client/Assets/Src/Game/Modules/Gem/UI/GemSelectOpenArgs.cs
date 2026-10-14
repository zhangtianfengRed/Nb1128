using System;

/// <summary>
/// 打开宝石选择弹窗的参数。
/// </summary>
public class GemSelectOpenArgs
{
    public MainSoliderItemData SoliderData;
    public int SlotIndex;
    public int CurrentSocketGemId;
    public Action OnClosedRefresh;
}
