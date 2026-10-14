using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-16 15:50
/// </summary>
[System.Serializable]

public class HeroData : LivingData
{
    //
    public int id;
    public int newId;

    //
    // public EJobType jobType;
    public HeroRef currRef;
    public HeroRef oldRef;
    public BaseAttribute attributeMultiple;//属性倍率
    // public AttributeIncreased attributeIncreased;//增伤值
    // public SkillBulletAttribute skillAttribute;
    // public RoleDragItem gridItem;


    public string name;
    public string url;
    // public List<bool> openSocketList;

    // public bool isZS => this.IsZS();//是否增伤球
    // public bool isJs => this.IsJS();//是否计数球
    // public int jsMax;//计数
    // public int currjsNum;//计数

    public override void Init()
    {
        base.Init();
        // this.equipData = new EquipData();
        // this.skills = new Dictionary<int, HeroSkillData>();
        this.attributeMultiple = new BaseAttribute();
        // this.attributeIncreased = new AttributeIncreased();
        // this.bulletAttribute = new BaseAttribute();
        // this.skillAttribute = new SkillBulletAttribute();
        // this.wItemDatas = new List<HeroWeaponItemData>();
        // this.openSocketList = new List<bool>();
        // this.attMultipleDG = 0;
    }
    public void SetRef(HeroRef Ref)
    {
        this.oldRef = this.currRef = Ref;
        this.id = Ref.id;

        // this.hp = Ref.hp;
        // this.attackspeed = Ref.attspeed / 1000f;
        // this.att = Ref.att;
        // this.criticalMultiple = Ref.criticalMultiple;
        // this.attRange = Ref.range / 1000f;
        // this.attRange = Ref.attackRange / 1000f;
        // this.currMoveSpeed = this.moveSpeed = Ref.speed / 1000f;
        this.currMoveSpeed = 16;
        // this.hpHeight = Ref.hpHeight / 1000f / GameConfig.Instance.uiSize;
        // this.jobType = (EJobType)Ref.type;
        // this.targetType = (ETargetType)Ref.targetType;
        this.livingType = ELivingType.Hero;
        this.att = currRef.attack;
        // this.UpdataAttribute();
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetCurrRef(HeroRef Ref)
    {
        this.currRef = Ref;

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMultipleAtt(int val)
    {
        // this.att = Mathf.FloorToInt(Ref.attack * val);
        this.attributeMultiple.att += (int)val;
    }
    public void OnChangeAddAtt(int val)
    {
        // this.att = Mathf.FloorToInt(Ref.attack * val);
        this.attributeAdd.att += (int)val;
    }
    /// <summary>
    /// 
    /// </summary>
    public void UpdataAttribute()
    {
        // this.att = (int)(Ref.attack * Mathf.Pow(2, this.stackNum - 1) + this.attributeAdd.att) * (this.attributeMultiple.att);
        // this.att = Mathf.CeilToInt(
        //     (currRef.attack + combinationRef.baseScore + this.attributeAdd.att + this.attAddDG) *
        // (this.attributeMultiple.att + combinationRef.bonus));
        this.critical = this.attributeAdd.critical;
        this.criticalMultiple = this.attributeAdd.criticalMultiple;
        // this.equipData.UpdataAttribute();

        // this.Clear();
        // this.UpdataRefAttribute();
        // this.Add(this.equipData.equipAttribute);

        // this.restoreHp = (this.hp * this.multiple + this.attributeAdd.hp) * 0.2f;
    }
    /// <summary>
    /// 
    /// </summary>
    // public void SetWeaponItemData(HeroWeaponItemData itemData)
    // {
    //     this.wItemDatas.Add(itemData);
    // }

    public override void OnReset()
    {
        base.OnReset();
        // this.skills.Clear();
        this.attributeAdd.Clear();
        this.attributeMultiple.Clear();
        // this.isCanAttacked = true;
        // this.OnStartNextLevelStep();
        // this.wItemDatas.Clear();
        // this.reviveHp = 5;

        // this.wItemDatas.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnPrepare()
    {

    }
    public virtual void OnStartNextLevelStep()
    {

        this.OnAttReset();
    }
    public void OnAttReset()//攻击重置
    {
        // this.isZS = false;

        // this.attHurtLivingTime = 0;
        // this.continuousTime = 0;
        // this.continuousNum = 0;
        this.attributeAdd.Clear();
        this.attributeMultiple.Clear();
        // this.attributeIncreased.Clear();
        // this.isJs = false;
        // this.currjsNum = 0;
    }

}