using System.Collections.Generic;
using Unity.VisualScripting;

/// <summary>
/// 
/// 长工
/// 2024-10-14 16:41
/// </summary>
public class SkillCenterData : BaseData
{
    // public Dictionary<int, Dictionary<int, SkillRef>> hasSkillsByTypeTeamId;
    // public Dictionary<int, SkillRef> hasSkillsByTeamId;
    // public Dictionary<int, SkillRef> hasFettersSkillsByHeroType;//羁绊技能

    public List<SkillRef> userSkills;
    public Dictionary<int, List<SkillRef>> userSkillsById;
    public Dictionary<int, SkillRef> userSkillsByTeamId;
    public Dictionary<int, SkillRef> userSkillsByTeamType;
    public SkillCenterAttribute peculiarAttribute;//特殊属性
    // 阵营光环：按兵种类型索引的光环技能列表（支持叠加）
    public Dictionary<int, List<SkillRef>> campAuraBySoliderType;
    // public Dictionary<int, SkillBulletAttribute> heroSkillAttribute;
    // public List<FightPokerItemData> userPokerSkills;

    public override void Init()
    {
        base.Init();

        // this.hasSkillsByTypeTeamId = new Dictionary<int, Dictionary<int, SkillRef>>();
        // this.hasSkillsByTeamId = new Dictionary<int, SkillRef>();
        this.peculiarAttribute = new SkillCenterAttribute();
        // this.hasFettersSkillsByHeroType = new Dictionary<int, SkillRef>();
        // this.heroSkillAttribute = new Dictionary<int, SkillBulletAttribute>();
        this.userSkills = new List<SkillRef>();
        this.userSkillsByTeamId = new Dictionary<int, SkillRef>();
        this.userSkillsByTeamType = new Dictionary<int, SkillRef>();
        // this.userPokerSkills = new List<FightPokerItemData>();
        this.userSkillsById = new Dictionary<int, List<SkillRef>>();
        this.campAuraBySoliderType = new Dictionary<int, List<SkillRef>>();
    }
    public override void OnReset()
    {
        base.OnReset();
        this.userSkills.Clear();
        this.userSkillsByTeamId.Clear();
        this.userSkillsByTeamType.Clear();
        this.peculiarAttribute.OnReset();
        foreach (var item in this.userSkillsById.Values)
        {
            item.Clear();
        }
        foreach (var item in this.campAuraBySoliderType.Values)
        {
            item.Clear();
        }
        this.campAuraBySoliderType.Clear();
    }
    public void OnStartNextLevelStep()
    {
        this.peculiarAttribute.OnStartNextLevelStep();
    }
    /// <summary>
    /// 
    /// </summary>
    private void ClearAttributes(List<HeroData> heroDatas)
    {
        foreach (var item in heroDatas)
        {
            item.OnReset();
        }
        // this.allAttribute.Clear();
    }
    public void OnChangeAttribute(List<HeroData> heroDatas)
    {
        this.ClearAttributes(heroDatas);
        // foreach (var item in heroDatas)
        // {
        //     item.OnChangeAttribute(1.0f);
        // }
        ESkillType eSkillType;
        bool isBack;
        foreach (var skill in this.userSkills)
        {
            eSkillType = (ESkillType)skill.type;
            isBack = false;
            foreach (var heroData in heroDatas)
            {

                if (isBack)
                {
                    break;
                }
            }
        }
        foreach (var heroData in heroDatas)
        {
            if (this.peculiarAttribute.addAttById.ContainsKey(heroData.id))
            {
                heroData.OnChangeAddAtt(this.peculiarAttribute.addAttById[heroData.id]);
            }

            if (this.peculiarAttribute.dgAddAttById.ContainsKey(heroData.id))
            {
                heroData.OnChangeAddAtt(this.peculiarAttribute.dgAddAttById[heroData.id]);
            }

            if (this.peculiarAttribute.dgMultiplyAttById.ContainsKey(heroData.id))
            {
                heroData.OnChangeMultipleAtt(this.peculiarAttribute.dgMultiplyAttById[heroData.id]);
            }
        }
    }
    public void OnChangeAttribute(SoliderData data)
    {

    }

    // public SkillRef GetHeroColorSkill(int id)
    // {
    //     if (!this.userSkillsByTeamId.ContainsKey(id))
    //     {
    //         return null;
    //     }
    //     SkillRef skillRef = this.userSkillsByTeamId[id];
    //     return skillRef;
    // }
    /// <summary>
    /// 
    /// </summary>
    public void SPAttribute(SkillRef skillRef, List<HeroData> heros)
    {
        int id;
        foreach (var heroData in heros)
        {
            id = heroData.currRef.id;
            this.peculiarAttribute.SetAddAttById(id, skillRef.para1);
            // if (!this.peculiarAttribute.addAttById.ContainsKey(id))
            // {
            //     this.peculiarAttribute.addAttById[id] = skillRef.para1;
            // }
            // else
            // {
            //     this.peculiarAttribute.addAttById[id] += skillRef.para1;
            // }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetAddAttById(SkillRef skill)
    {
        // ESkillType eSkillType;
        // eSkillType = (ESkillType)skill.type;

        // foreach (var heroData in heroDatas)
        // {
        //     if (this.IsConditionSuccess(skill.targetType, skill.targetID, heroData))
        //     {
        //         switch (eSkillType)
        //         {
        //             case ESkillType.ZQJBL:
        //                 return skill.para1;
        //         }
        //     }
        // }

        this.peculiarAttribute.SetAddAttById(skill.targetID, skill.para1);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnUserCardBySolider(Solider item, CardRef cardRef)
    {
        item.ItemData.bodyPer += cardRef.bodySize / 1000f;
        item.OnChangeBody();
    }
    public void OnUserSkillsBySoliderData(SoliderData ItemData, List<SkillRef> skillRefs)
    {
        foreach (var skillRef in skillRefs)
        {
            this.OnUserSkillBySoliderData(ItemData, skillRef);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnUserSkillBySoliderData(SoliderData ItemData, SkillRef skillRef)
    {
        ESkillType skillType;
        skillType = (ESkillType)skillRef.type;
        switch (skillType)
        {
            // case ESkillType.Egg:
            //     SoliderRef soliderRef = SoliderMgr.Instance.GetRandomSolider();
            //     break;
            case ESkillType.SoliderUpgrade:
                if (!ItemData.IsFinalStar)
                {
                    ItemData.OnChangeAttPer(0.2f);
                    ItemData.OnChangeHpPer(0.2f);
                }
                break;
            case ESkillType.Attack:
                ItemData.OnChangeAttPer(skillRef.para1 / 1000f);
                break;
            case ESkillType.Hp:
                ItemData.OnChangeHpPer(skillRef.para1 / 1000f);
                break;
            case ESkillType.Rebound:
                ItemData.OnChangeReboundPer(skillRef.para1 / 1000f);
                break;
            case ESkillType.Avoid:
                ItemData.avoid = (skillRef.para1 / 1000f);
                break;
            case ESkillType.Acquire:
                ItemData.OnChangeAcquirePer(skillRef.para1 / 1000f);
                break;
            case ESkillType.RecoverHp:
                ItemData.OnChangeRecoverHp(skillRef.para1, skillRef.para2 / 1000f);
                break;
            case ESkillType.ReviveVal:
                ItemData.OnChangeRevivePer(skillRef.para1, skillRef.para2 / 1000f);
                break;
            case ESkillType.AttSpeed:
                ItemData.OnChangeAttSpeedPer(skillRef.para1 / 1000f);
                break;
            case ESkillType.Dodge:
                ItemData.dodge = skillRef.para1;
                break;
            case ESkillType.SoliderMultiple:
                if (ItemData.IsFinalStar)
                    break;
                ItemData.OnChangeAttPer(skillRef.para1 / 1000F);
                ItemData.OnChangeHpPer(skillRef.para2 / 1000F);
                ItemData.bodyPer += skillRef.para3 / 1000F;
                ItemData.OnChangeAttSpeedPer(skillRef.para4 / 1000F);
                ItemData.OnChangeCritical(skillRef.para5);
                ItemData.OnChangeSkillRangePer(skillRef.para6 / 1000F);
                break;
            case ESkillType.CampAura:
                if (ItemData.IsFinalStar)
                    break;
                ItemData.OnChangeAttPer(skillRef.para1 / 1000F);
                ItemData.OnChangeHpPer(skillRef.para2 / 1000F);
                ItemData.bodyPer += skillRef.para3 / 1000F;
                ItemData.OnChangeAttSpeedPer(skillRef.para4 / 1000F);
                ItemData.OnChangeCritical(skillRef.para5);
                ItemData.OnChangeSkillRangePer(skillRef.para6 / 1000F);
                break;
        }

    }
    /// <summary>
    /// 添加阵营光环
    /// </summary>
    public void AddCampAura(SkillRef skillRef, int soliderType)
    {
        if (!this.campAuraBySoliderType.ContainsKey(soliderType))
        {
            this.campAuraBySoliderType[soliderType] = new List<SkillRef>();
        }
        this.campAuraBySoliderType[soliderType].Add(skillRef);
    }
    /// <summary>
    /// 获取指定兵种类型的所有光环（支持叠加）
    /// </summary>
    public List<SkillRef> GetCampAurasBySoliderType(int soliderType)
    {
        if (this.campAuraBySoliderType.ContainsKey(soliderType))
        {
            return this.campAuraBySoliderType[soliderType];
        }
        return null;
    }
    /// <summary>
    /// 对指定兵种应用所有相关光环（累乘处理）
    /// </summary>
    public void ApplyCampAurasToSolider(SoliderData soliderData)
    {
        if (soliderData.IsFinalStar)
            return;
        int soliderType = soliderData.relationType; // 兵种类型
        List<SkillRef> auras = this.GetCampAurasBySoliderType(soliderType);
        if (auras != null && auras.Count > 0)
        {
            // 多个光环叠加：累乘所有倍率
            float totalAttPer = 1f; // 初始值为1，累乘计算
            float totalHpPer = 1f;
            float totalBodyPer = 1f;
            float totalAttSpeedPer = 1f;
            int totalCritical = 0; // 暴击率累加
            float totalSkillRangePer = 1f;
            foreach (var aura in auras)
            {
                totalAttPer *= (1 + aura.para1 / 1000F);
                totalHpPer *= (1 + aura.para2 / 1000F);
                totalBodyPer *= (1 + aura.para3 / 1000F);
                totalAttSpeedPer *= (1 + aura.para4 / 1000F);
                totalCritical += aura.para5;
                totalSkillRangePer *= (1 + aura.para6 / 1000F);
            }
            // 转换为相对倍率（减去1，因为OnChangeAttPer等方法期望的是增量）
            soliderData.OnChangeAttPer(totalAttPer - 1f);
            soliderData.OnChangeHpPer(totalHpPer - 1f);
            soliderData.bodyPer += (totalBodyPer - 1f);
            soliderData.OnChangeAttSpeedPer(totalAttSpeedPer - 1f);
            soliderData.OnChangeCritical(totalCritical);
            soliderData.OnChangeSkillRangePer(totalSkillRangePer - 1f);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnUpgradeSoliderData(SoliderData ItemData)
    {
        SoliderRef Ref = SoliderMgr.Instance.GetNextSoliderRef(ItemData.Ref);
        if (Ref == null)
        {
            return;
        }
        ItemData.SetRef(Ref);
        ItemData.UpdataAttribute();
        if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            FightMgr.Instance.affixMgr.RebuildUnlockAffixRuntimeAndTriggerNew();
        }
    }
    /// <summary>
    /// 获取暴击概率  A+(1-A)*B
    /// </summary>
    // public int GetCritical(int critical)
    // {
    //     if (this.allAttribute.criticals.Count == 0)
    //     {
    //         return critical;
    //     }

    //     this.allAttribute.criticals.Add(critical);
    //     // string str = "";
    //     // foreach (var item in this.attribute.criticals)
    //     // {
    //     //     str += item.ToString() + ",";
    //     // }
    //     // Debug.Log("criticals:" + str);
    //     this.allAttribute.criticals.Sort
    //     (
    //         (a, b) =>
    //         {
    //             return b - a;
    //         }
    //     );
    //     int length = this.allAttribute.criticals.Count - 1;
    //     int val = this.allAttribute.criticals[0], a = 0, b = 0;
    //     for (int i = 0; i < length; i++)
    //     {
    //         a = val;
    //         b = this.allAttribute.criticals[i + 1];
    //         val = a + (1000 - a) * b / 1000;
    //         // Debug.Log("val:" + val);
    //     }
    //     // str = "";
    //     // foreach (var item in this.attribute.criticals)
    //     // {
    //     //     str += item.ToString() + ",";
    //     // }
    //     // Debug.Log("criticals:" + str);
    //     this.allAttribute.criticals.Remove(critical);
    //     // str = "";
    //     // foreach (var item in this.attribute.criticals)
    //     // {
    //     //     str += item.ToString() + ",";
    //     // }
    //     // Debug.Log("criticals:" + str);

    //     return val;
    // }

}
