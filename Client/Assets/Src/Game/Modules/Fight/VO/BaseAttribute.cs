/// <summary>
/// 属性
/// 长工
/// 2023-08-28 20:36
/// </summary>
public class BaseAttribute
{
    public int speed;//速度
    public int hp;//血量
    public int att;//物理攻击
    public int def;//护甲
    public float avoid;//免伤
    public int dodge;//闪避

    // public int defPenetration;//物理护甲穿透
    // public int parry;//格挡
    // public int antiParry;//无视格挡


    // public int spellatt;//法术攻击
    // public int antispell;//法术抗性
    // public int spellPenetration;//法术穿透


    public int critical;//暴击
    // public int antiCritical;//暴击抗性
    public int criticalMultiple = 2000;//暴击倍率
    public int relationType;//克制类型

    // public float multiple = 1;//属性加成

    /// <summary>
    /// 
    /// </summary>
    public virtual void Clear()
    {
        this.speed = 0;
        this.hp = 0;
        this.att = 0;
        this.def = 0;
        // this.spellatt = 0;
        // this.antispell = 0;

        // this.counter = 0;
        // this.doubleAtt = 0;
        this.critical = 0;
        // this.antiCritical = 0;
        this.criticalMultiple = 2000;
        // this.parry = 0;
        // this.antiParry = 0;
        // this.spellPenetration = 0;
        // this.defPenetration = 0;

        // this.attPer = 0;
        // this.hpPer = 0;

        // this.multiple = 1;
    }
    /// <summary>
    /// 
    /// </summary>
    public void Add(BaseAttribute itemAttribute)
    {
        this.speed += itemAttribute.speed;
        this.hp += itemAttribute.hp;
        //物理
        this.att += itemAttribute.att;
        this.def += itemAttribute.def;
        // this.defPenetration += itemAttribute.defPenetration;
        // this.parry += itemAttribute.parry;
        // this.antiParry += itemAttribute.antiParry;
        //法术
        // this.spellatt += itemAttribute.spellatt;
        // this.antispell += itemAttribute.antispell;
        // this.spellPenetration += itemAttribute.spellPenetration;
        //暴击
        this.critical += itemAttribute.critical;
        // this.antiCritical += itemAttribute.antiCritical;
        this.criticalMultiple += itemAttribute.criticalMultiple;

        // this.attPer += itemAttribute.attPer;
        // this.hpPer += itemAttribute.hpPer;
    }
    /// <summary>
    /// 
    /// </summary>
    public BaseAttribute Copy(BaseAttribute itemAttribute)
    {
        itemAttribute.speed = this.speed;
        itemAttribute.hp = this.hp;
        //物理
        itemAttribute.att = this.att;
        itemAttribute.def = this.def;
        // itemAttribute.defPenetration = this.defPenetration;
        // itemAttribute.parry = this.parry;
        // itemAttribute.antiParry = this.antiParry;
        //法术
        // itemAttribute.spellatt = this.spellatt;
        // itemAttribute.antispell = this.antispell;
        // itemAttribute.spellPenetration = this.spellPenetration;
        //暴击
        itemAttribute.critical = this.critical;
        // itemAttribute.antiCritical = this.antiCritical;
        itemAttribute.criticalMultiple = this.criticalMultiple;

        // itemAttribute.attPer = this.attPer;

        return itemAttribute;
    }
}