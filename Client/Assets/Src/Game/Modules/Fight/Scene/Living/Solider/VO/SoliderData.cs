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

    public override void Init()
    {
        base.Init();
        this.skillRefs = new List<SkillRef>();
    }
    public virtual void SetRef(SoliderRef Ref)
    {
        this.Ref = Ref;
        this.RefId = Ref.id;
        this.hp = Ref.hp;
        // this.def = Ref.def;
        this.att = Ref.att;
        this.baseAtt = Ref.att;
        this.currMoveSpeed = this.moveSpeed = Ref.moveSpeed / 1000f * NumberUtils.GetRange(0.95f, 1.05f);

        this.SetBaseAttSpeed(Ref.frequency / 1000f);
        this.attRange = Ref.attackRange / 1000f * NumberUtils.GetRange(0.8f, 1.2f);

        this.targetType = (ETargetType)Ref.targetType;
        // this.targetType = (ETargetType)ETargetType.Nearest;
        this.livingType = ELivingType.Solider;
        this.attType = (EAttackType)Ref.type;
        this.soundType = Ref.hitSound;
        this.maxNum = Ref.maxNum;
        this.relationType = Ref.soliderType;
        this.isHero = Ref.isHero;

        // this.initColor = Color.white;
    }
    /// <summary>
    /// 
    /// </summary>
    public void UpdataAttribute()
    {
        this.att = Mathf.FloorToInt(Ref.att * (1 + this.attPer + this.seriesVal + this.synergyVal));
        this.hp = Mathf.FloorToInt(Ref.hp * (1 + this.hpPer + this.seriesVal + this.synergyVal));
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