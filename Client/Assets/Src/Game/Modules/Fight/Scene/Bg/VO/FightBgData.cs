using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-11-09 11:56
/// </summary>
public class FightBgData : BaseData
{
    //
    // public Vector3 obstaclePos;
    // public Vector3 obstaclePos2;
    // public int obstacleVal;
    // public int allObstacleVal;
    // public bool isFirst;
    // public int obstacleMax = 10;
    // public Transform obstacleTf;
    public List<Vector3> trackPoints;//轨道
    public int startAngle;//发射角度  
    public Vector3 startPoint;//发射开始点 
    public Vector3 dragPoint;//拖动感应线 

    // public Vector3 failedLinePos;//失败线点 
    // public Vector3 endPoint;//  
    //
    public List<FightBgItem> itemsA;
    public List<FightBgItemData> itemDatasA;
    public List<FightBgItemData> itemDatasB;

    public override void Init()
    {
        base.Init();
        this.trackPoints = new List<Vector3>();
        this.itemDatasA = new List<FightBgItemData>();
        this.itemDatasB = new List<FightBgItemData>();
        this.itemsA = new List<FightBgItem>();
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnReset()
    {
        // this.obstacleVal = 0;
        // this.allObstacleVal = 0;
        // this.isFirst = true;
        foreach (var item in this.itemDatasA)
        {
            item.OnReset();
        }
        foreach (var item in this.itemDatasB)
        {
            item.OnReset();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItemData GetBgItemDataByXY(FightBgItemData itemData, Vector2Int vec)
    {
        foreach (var item in itemDatasA)
        {
            if (item.IsMy(vec))
            {
                return item;
            }
        }
        return null;
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItemData GetBgItemDataByXYB(FightBgItemData itemData, Vector2Int vec)
    {
        foreach (var item in itemDatasB)
        {
            if (item.IsMy(vec))
            {
                return item;
            }
        }
        return null;
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItem GetBgItemByXY(FightBgItemData itemData, Vector2Int vec)
    {
        foreach (var item in itemsA)
        {
            if (item.itemData.XY.x == itemData.XY.x + vec.x && item.itemData.XY.y == itemData.XY.y + vec.y)
            {
                return item;
            }
        }
        return null;
    }
    public FightBgItem GetBgItemByXY(Vector2Int vec)
    {
        foreach (var item in itemsA)
        {
            if (item.itemData.IsMy(vec))
            {
                return item;
            }
        }
        return null;
    }
}