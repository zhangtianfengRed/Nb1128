using System.Collections.Generic;
/// <summary>
/// 
/// 长工
/// 2023-06-09 11:05
/// </summary>
public class ModuleOpenData : BaseData
{
    public bool Accelerate;// 加速按钮

    public bool TransportRole;// 运输队
    public bool TransportElevator;// 运输电梯
    public bool Processing;// 研究所
    public bool Sight;//观光通道
    public bool Task;//任务
    public bool Fish;//鱼类
    public bool GiantExplore;//巨物探索
    public bool PlaceRubblishProp;//景点垃圾道具产出
    public bool SlideTips;//上下滑动tips

    //
    // public Dictionary<EOpenType, bool> openList = new Dictionary<EOpenType, bool>();
    public override void OnReset()
    {
        base.OnReset();
        // this.openList.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    // public bool IsOpen(EOpenType type)
    // {
    //     if (!this.openList.ContainsKey(type))
    //     {
    //         return false;
    //     }
    //     return this.openList[type];
    // }
}