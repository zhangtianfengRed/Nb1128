using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-08-22 21:28
/// </summary>
public class MonsterData : LivingData
{
    //
    [SerializeField]
    public SoliderRef Ref;
    public bool isRepel;//是否击退
    // public float repelTime;//击退时间
    // public float repelInterval = 1;//是否击退
    // public MonsterSetRef Ref;
    public float backSpeed;//後退速度(/1000)
    public float backDis;//击退距离
    public float currbackDis;//当前击退距离
    public int HitDamage;//撞击损血
    public float bodySize = 1;//身体大小
    public Color initColor;//
    public Vector3 targetPos;//目标坐标
    public float currMoveTime;//移动时长
    public float moveTimeMax = 0.5f;//移动时长
    public float power = 0.5f;//li
    public bool isDropPoker;//掉落卡牌

    /// <summary>
    /// 
    /// </summary>
    // public void SetRef(MonsterRef Ref)
    // {
    //     this.Ref = Ref;
    //     this.maxHP = Ref.hp;
    //     this.currMoveSpeed = this.moveSpeed = Ref.speed / 1000f;
    //     this.hpHeight = Ref.hpHeight / 1000f;
    // }
    public virtual void SetRef(SoliderRef Ref)
    {
        this.Ref = Ref;
        this.hp = Ref.hp;
        // this.def = Ref.def;
        this.att = Ref.att;
        this.baseAtt = Ref.att;
        this.currMoveSpeed = this.moveSpeed = Ref.moveSpeed / 1000f * NumberUtils.GetRange(0.9f, 1.1f);

        // this.hpHeight = Ref.hpHeight / 1000f / GameConfig.Instance.uiSize;
        this.SetBaseAttSpeed(Ref.frequency / 1000f);
        // this.attRange = Ref.attackRange / 1000f * NumberUtils.GetRange(0.8f, 1.2f);
        // this.backSpeed = Ref.backSpeed / 1000f;
        // this.backDis = Ref.backDis / 1000f;
        // this.power = Ref.power / 100f;
        // this.HitDamage = Ref.HitDamage;
        this.targetType = (ETargetType)ETargetType.Nearest;
        this.livingType = ELivingType.Monster;
        this.attType = (EAttackType)Ref.type;
        this.initColor = Color.white;
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void SetMultiple(float val)
    {
        this.hp = Mathf.FloorToInt(val * this.hp);
        // this.att = Mathf.FloorToInt(val * this.att);
    }
}