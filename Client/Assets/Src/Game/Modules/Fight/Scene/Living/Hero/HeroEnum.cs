using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-11-16 11:19
/// </summary>
public class HeroEnum
{
    // public static int GRID_WIDTH = 5;// 
    // public static int GRID_HEIGHT = 7;//  
    // public static int CELL_WIDTH = 150;// 格子的宽度
    // public static int CELL_HEIGHT = 150;// 格子的高度
    /// <summary>
    /// 
    /// </summary>
    public static Color GetColorByType(int type)
    {
        Color color;
        switch (type)
        {
            case 1:
                color = Color.black;
                break;
            case 2:
                color = Color.red;
                break;
            case 3:
                color = Color.black;
                break;
            case 4:
                color = Color.red;
                break;
            default:
                color = Color.white;
                break;
        }
        return color;
    }
}

public enum EHeroTeam
{
    THS = 101,//同花顺
    ST,//四条
    HL,//葫芦
    ZSSZ,//杂色顺子
    SZ,//3张
    DZ,//对子
    D,//单
    TH,//同花
    LD,//两对
    HJTHS,//皇家同花顺

}
