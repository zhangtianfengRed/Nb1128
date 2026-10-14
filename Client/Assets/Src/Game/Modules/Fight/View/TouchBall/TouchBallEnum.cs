using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-11-09 17:21
/// </summary>
public class TouchBallEnum
{

    public static int upNum = 3;//升级
    public static int birthNum = 3;//出生
    public static int GRID_WIDTH = 5;// 
    public static int GRID_HEIGHT = 7;//  
    public static int CELL_WIDTH = 150;// 格子的宽度
    public static int CELL_HEIGHT = 150;// 格子的高度
    public static string GetHeroUrlByType(EFightGridType type)
    {
        string url = UIMgr.URL_UI + "Fight/Card/Grid/" + (int)type;
        return url;
    }

    public static int GetIconWidth(EFightGridType type)
    {
        int w = CELL_WIDTH;
        switch (type)
        {
            case EFightGridType.Type1:
            case EFightGridType.Type3:
                w = CELL_WIDTH;
                break;
            case EFightGridType.Type2:
            case EFightGridType.Type5:
            case EFightGridType.Type6:
            case EFightGridType.Type7:
                w = CELL_WIDTH * 2;
                break;
            case EFightGridType.Type4:
                w = CELL_WIDTH * 3;
                break;
        }
        return w;
    }

    public static List<Vector2Int> GetIndexs(EFightGridType type)
    {
        List<Vector2Int> indexs = new List<Vector2Int>();
        // int w = CELL_WIDTH;
        switch (type)
        {
            case EFightGridType.Type1:
                break;
            case EFightGridType.Type2:
                indexs.Add(new Vector2Int(1, 0));
                break;
            case EFightGridType.Type3:
                indexs.Add(new Vector2Int(0, 1));
                break;
            case EFightGridType.Type4:
                indexs.Add(new Vector2Int(-1, 0));
                indexs.Add(new Vector2Int(1, 0));
                break;
            case EFightGridType.Type5:
                indexs.Add(new Vector2Int(0, 1));
                indexs.Add(new Vector2Int(1, 0));
                break;
            case EFightGridType.Type6:
                indexs.Add(new Vector2Int(1, 0));
                indexs.Add(new Vector2Int(1, 1));
                break;
            case EFightGridType.Type7:
                indexs.Add(new Vector2Int(0, 1));
                indexs.Add(new Vector2Int(1, 0));
                indexs.Add(new Vector2Int(1, 1));
                break;
        }
        return indexs;
    }

}
public enum EFightGridType
{
    Type1 = 1,//单独格子
    Type2, //横两格
    Type3,//竖两格
    Type4,//横3格
    Type5,//竖折3格
    Type6,//横提3格
    Type7,//田4格
    Type_Max,
    // Type3,
}