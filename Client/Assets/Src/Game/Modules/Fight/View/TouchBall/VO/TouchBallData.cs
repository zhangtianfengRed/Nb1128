using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-04-30 11:47
/// </summary>
public class TouchBallData : BaseData
{
    //
    public int buildBuyNum;
    public int ballBuyNum;
    //
    public bool isCanDrag;
    // public List<BaseTouchBallDragItem> items;//使用区
    public List<BaseTouchBallDragItem> useItems;//使用区
    public Dictionary<int, BaseTouchBallDragItem> pendingItems;//待选区
    public List<TouchBallItem> ballItems;//球
    public Transform soliderRangeTF;//兵种范围
    //


    public override void Init()
    {
        base.Init();
        // this.items = new List<BaseTouchBallDragItem>();
        this.useItems = new List<BaseTouchBallDragItem>();
        this.pendingItems = new Dictionary<int, BaseTouchBallDragItem>();
        this.ballItems = new List<TouchBallItem>();
    }
    public override void OnReset()
    {
        base.OnReset();

        this.buildBuyNum = 1;
        this.ballBuyNum = 1;
        this.isCanDrag = true;
        this.pendingItems.Clear();
        this.useItems.Clear();
    }
    //
    /// <summary>
    /// 
    /// </summary>
    // public int GetBallPrice()
    // {
    //     return TouchBallMgr.Instance.GetBuyRefByTimes(this.ballBuyNum).ballPrice;
    // }
    // public int GetBuildPrice()
    // {
    //     return TouchBallMgr.Instance.GetBuyRefByTimes(this.buildBuyNum).buildPrice;
    // }
}