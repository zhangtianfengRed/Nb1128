public class PlayerEnum
{
    public static readonly float updateIntrevalTime = 1f;
    public static readonly int HundredMillionKM = 10000;
    public static readonly int LightYears = 100000000;
    public static readonly int JobNum = 5;//职业
    // public static float GetParaTime(EPara ePara)
    // {
    //     int parament = PlayerEnum.GetParaInt(ePara);
    //     float paramentf = parament / 1000F;
    //     return paramentf;
    // }
    // public static int GetParaInt(EPara ePara)
    // {
    //     string parament = PlayerEnum.GetParaString(ePara);
    //     parament = StringUtils.SpriteToString(parament, '.')[0];
    //     return int.Parse(parament);
    // }
    // public static float GetParaFloat(EPara ePara)
    // {
    //     string parament = PlayerEnum.GetParaString(ePara);
    //     // parament = StringUtils.Sprite(parament, '.')[0];
    //     return float.Parse(parament);
    // }
    // public static string GetParaString(EPara ePara)
    // {
    //     // int para;
    //     string parament = (RefMgr.Instance.GetParaRefs()[(int)ePara].parament);

    //     return parament;

    // }
    /// <summary>
    /// 
    /// </summary>
    public static string GetJobName(int jobType)
    {
        string str = "职业";
        EJobType eType = (EJobType)(jobType);

        switch (eType)
        {
            case EJobType.Priest:
                str = "牧师";
                break;
            case EJobType.Warrior:
                str = "战士";
                break;
            case EJobType.Master:
                str = "法师";
                break;
            case EJobType.Robber:
                str = "盗贼";
                break;
            case EJobType.Hunter:
                str = "猎人";
                break;
        }
        return str;
    }
}
public enum EPlayerResourseType
{
    Gold = 1,//能源
    Dimond,//舱体
    Score,//积分
    // Solar,//太阳能
    // Soil, //土壤
    // Metal,//金属
    // Food,//食物
    // Coral,//珊瑚
}

public enum EPlayerActionName
{
    Celebrate,
    Idle1,
    Idle2,
    Idle3,
    Talk,
}
public enum EPropType
{
    // Item,//食材道具
    Feed = 1,//食材道具
    Egg,//蛋
    Gogga,//虫子

    Hammer,
    Money,
    Exp,
    Equip,
    Resource,
    Medicine,//药物
    Rebirth,//复活石
    Item,//食材道具
    Card,//卡牌
    Gem,//宝石
}




public enum EJobType//职业类型
{
    Priest = 1,// 1:牧师
    Warrior,// 2:战士
    Master,// 3:法师
    Robber,// 4:盗贼
    Hunter,// 5:猎人
}
public enum ETipsType
{
    Skill = 1,
}
