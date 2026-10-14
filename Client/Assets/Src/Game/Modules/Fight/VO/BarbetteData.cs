/// <summary>
/// 炮台数据
/// 长工
/// 2022-10-26 17:20
/// </summary>
public class BarbetteData : BaseData
{
    //
    public BaseAttribute attribute;

    //攻击范围
    public float attRange = 4.0f;
    public float attRangeLimit = -999f;
    // public float att = 30;//攻击力
    public float attInterval = 0.2F;//攻击间隔
    public float continuousInterval = 0;//连发间隔
    public float continuousTime = 0;//连发间隔
    public int continuousMax = 1;//连发数量
    public int continuousNum = 0;//

    public float attHurtIntervalTime = 0.5F;//攻击伤害间隔
    public float attHurtLivingTime = 3;//攻击伤害间隔
                                       // public bool attHurtStart = false;//
    public ETargetType targetType;//目标类型
                                  // public ETargetType targetType;//目标类型
    public float hitForce;//命中力

    public override void Init()
    {
        base.Init();
        this.targetType = ETargetType.Nearest;

    }
    public override void OnReset()
    {
        // this.attHurtStart = false;
        this.attHurtLivingTime = 0;
        this.continuousTime = 0;
        this.continuousNum = 0;
    }
}