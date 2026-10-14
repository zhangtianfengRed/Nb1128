using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2022-09-05 20:50
/// </summary>
public class GuideEnum
{
    //
    // public static int ID_10001_Index = 2;
    // public static int ID_10004_Index = 1;
    // public static int[] ID_10007_Open_Indexs = new int[] { 3, 6, 8, 11, 12, 13 };
    // public static int ID_10007_Index = 16;
    public static Vector2Int[] CardPoss = new Vector2Int[] { new Vector2Int(4, 1), new Vector2Int(4, 2), new Vector2Int(4, 3) };
    public static Vector2Int[] RolePoss = new Vector2Int[] { new Vector2Int(1, 1), new Vector2Int(1, 3) };
    //
    public static Vector2Int cardPos;
    public static Vector2Int rolePos;
    
}
public enum EGuideId
{
    StartId = 100010,
    ID_10001 = 100010,
    ID_10002 = 100020,
    ID_10003 = 100030,
    ID_10004 = 100040,
    ID_10005 = 100050,
    ID_10006 = 100060,
    ID_10007 = 100070,
    ID_10008 = 100080,

    ID_11002 = 110020,
    ID_11003 = 110030,


    ID_20001 = 200010,
    ID_20002 = 200020,
    ID_20003 = 200030,
    ID_20004 = 200040,
    ID_20005 = 200050,
    ID_20006 = 200060,
    ID_20007 = 200070,

    ID_30001 = 300010,
    ID_30002 = 300020,




    EndId = 400010,
}
public enum EGuideTeamId
{
    ID_1003 = 1003,//获得鱼类引导
    ID_1005 = 1005,//潜水员升级引导
    ID_1006 = 1006,//电梯解锁引导
    ID_1010 = 1010,//潜水员解锁引导
    ID_1012 = 1012,//清理藤壶引导
}
public enum EGuideCoditionType //新手触发类型
{
    Unconditional = 1, //无条件
    DigRubbish, //挖掘垃圾
    FishProp, //鱼类道具
    // FishLv,//鱼群等级
    IncomeLv,//生态等级
    GiantCleanNum,//清理完巨物
    Initiative,//主动激活
}
public enum EGuideParaType //效果类型
{
    Strong, //强引导
    Weak, //弱引导
    Button, //点击按钮
}