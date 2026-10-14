
/// <summary>
/// 
/// 长工
/// 2024-09-23 19:14
/// </summary>
public class PaoBulletData : BulletData
{
    // public int rotateSpeed;
    // public float sputterRange;
    public BaseAttribute sputterAttribute;
    public BaseAttribute bulletAttribute;
    public BaseWeaponRef Ref;
    //
    // public bool isShock;//是否二次傷害
    // public float shockInterval;//傷害間隔
    // public int buffId;//buffId
    public int burstTargetNum;//碎片,额外增加的伤害目标数量

    // public int extraTarget;//额外弹道
    // public int puncture;//穿刺
    // public SkillRef thunderstrike;//召唤天雷
    // public Dictionary<EBuffType, BaseBuffData> buffDatas;
    public SkillBulletAttribute skillAttribute;

}