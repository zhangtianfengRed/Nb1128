using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-04 11:14
/// </summary>
public class SoliderData : LivingData
{
    [SerializeField]
    public SoliderRef Ref;
    public ERoleCamp camp;
    public BaseSkillData skillData;
    //
    public Vector3 currPos;
    public float seriesVal;//羁绊
    public float synergyVal;//共鸣
    public int maxNum;//单格子上限
    public string linkUrl;//
    public List<SkillRef> skillRefs;
    public bool isKillReinforcement;

    public override void Init()
    {
        base.Init();
        this.skillRefs = new List<SkillRef>();
    }
    public const int StarSquadSize = 6;
    private const int SwordsmanType = 1001;
    public bool IsFinalStar => IsFinalStarRef(this.Ref);
    public bool FusionSkillPending { get; set; }
    private static bool IsFinalStarRef(SoliderRef reference) => reference != null && !reference.isHero && reference.quality >= 3;
    public static bool IsStarSingleton(SoliderRef reference, ERoleCamp camp) => IsFinalStarRef(reference)
        || (reference != null && !reference.isHero && reference.quality == 2
            && (camp == ERoleCamp.A || (camp == ERoleCamp.B && reference.soliderType != SwordsmanType)));
    public static int GetStarStatMultiplier(SoliderRef reference, ERoleCamp camp) => IsStarSingleton(reference, camp) ? StarSquadSize : 1;
    public static int GetCellCapacity(SoliderRef reference, ERoleCamp camp)
    {
        if (IsStarSingleton(reference, camp))
            return 1;
        if (camp == ERoleCamp.A && !reference.isHero && reference.quality == 1)
            return StarSquadSize;
        return reference.maxNum;
    }
    private int StarStatMultiplier => GetStarStatMultiplier(this.Ref, this.camp);

    public virtual void SetRef(SoliderRef Ref)
    {
        this.Ref = Ref;
        this.RefId = Ref.id;
        this.hp = Ref.hp * this.StarStatMultiplier;
        // this.def = Ref.def;
        this.att = Ref.att * this.StarStatMultiplier;
        this.baseAtt = this.att;
        this.currMoveSpeed = this.moveSpeed = Ref.moveSpeed / 1000f * NumberUtils.GetRange(0.95f, 1.05f);

        this.SetBaseAttSpeed(Ref.frequency / 1000f);
        this.attRange = Ref.attackRange / 1000f * NumberUtils.GetRange(0.8f, 1.2f);

        this.targetType = (ETargetType)Ref.targetType;
        // this.targetType = (ETargetType)ETargetType.Nearest;
        this.livingType = ELivingType.Solider;
        this.attType = (EAttackType)Ref.type;
        this.soundType = Ref.hitSound;
        this.maxNum = GetCellCapacity(Ref, this.camp);
        this.relationType = Ref.soliderType;
        this.isHero = Ref.isHero;

        // this.initColor = Color.white;
    }
    /// <summary>
    /// 
    /// </summary>
    public void UpdataAttribute()
    {
        this.att = Mathf.FloorToInt(Ref.att * (1 + this.attPer + this.seriesVal + this.synergyVal)) * this.StarStatMultiplier;
        this.hp = Mathf.FloorToInt(Ref.hp * (1 + this.hpPer + this.seriesVal + this.synergyVal)) * this.StarStatMultiplier;
        this.baseAtt = this.att;
    }
    public override void OnChangeAttPer(float val)
    {
        base.OnChangeAttPer(val);
        // this.att = Mathf.FloorToInt(Ref.att * (1 + this.attPer));
        // this.UpdataAttribute();

    }

    public override void OnChangeHpPer(float val)
    {
        base.OnChangeHpPer(val);
        // this.hp = Mathf.FloorToInt(Ref.hp * (1 + this.hpPer));
        // this.UpdataAttribute();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddSkillRef(SkillRef skillRef)
    {
        this.skillRefs.Add(skillRef);
    }
    /// <summary>
    /// 
    /// </summary>
    // public void SetItemData(BaseLivingData baseLivingData)
    // {
    //     this.attPer = baseLivingData.attPer;
    //     this.hpPer = baseLivingData.hpPer;
    //     this.acquirePer = baseLivingData.acquirePer;
    //     this.recoverHp = baseLivingData.recoverHp;
    //     this.recoverTime = baseLivingData.recoverTime;
    //     this.reviveVal = baseLivingData.reviveVal;
    //     this.reviveHpPer = baseLivingData.reviveHpPer;
    //     this.reboundPer = baseLivingData.reboundPer;
    // }
    public void OnResetTag()
    {
        this.seriesVal = 0;
        this.synergyVal = 0;
    }
    public override void OnReset()
    {
        base.OnReset();
    }

    // public override void OnReset()
    // {
    //     this.seriesVal = 0;
    //     this.synergyVal = 0;
    // }

}
