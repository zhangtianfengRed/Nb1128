using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-08 15:28
/// </summary>
public class SkillMgr : BaseMgr<SkillMgr>, IMgr
{
    public MapData data;
    //
    public Dictionary<int, SkillRef> skillDic;
    public Dictionary<int, Dictionary<int, SkillRef>> skillDicByTeamId;
    // public Dictionary<int, Dictionary<int, Dictionary<int, SkillRef>>> skillDicByQualityTeamId;
    // public Dictionary<int, Dictionary<int, SkillRef>> skillDicByTeamId;
    public List<SkillRef> skills;
    public List<BaseSkill> skillList;
    public event System.Action<BaseSkillData> AddSkill;//
    // public event System.Action<SkillRef> AddSkillRef;//
    public event System.Action<BaseSkill> RemoveSkill;//
    // public event System.Action<BaseSkillData> AddSkill;//
    public event System.Action RemoveAllHeroSkill;//移除所有英雄技能
    public event System.Action<SkillRef, bool> ChangeSkill;//
    public event System.Action<BasePokerItemData> ChangeUserPokerSkill;//
    public event System.Action<SkillRef> ChangeBonusSkill;//

    public override void Init()
    {
        base.Init();
        this.skills = new List<SkillRef>();
        this.skillDic = RefMgr.Instance.GetSkillRefs();
        this.skillDicByTeamId = new Dictionary<int, Dictionary<int, SkillRef>>();
        foreach (var item in this.skillDic.Values)
        {
            // if (!this.skillDicByTeamId.ContainsKey(item.teamId))
            // {
            //     this.skillDicByTeamId[item.teamId] = new Dictionary<int, SkillRef>();
            // }
            // this.skillDicByTeamId[item.teamId].Add(item.level, item);

            // if (!this.skillDicByQualityTeamId.ContainsKey(item.quality))
            // {
            //     this.skillDicByQualityTeamId[item.quality] = new Dictionary<int, Dictionary<int, SkillRef>>();
            // }
            // if (!this.skillDicByQualityTeamId[item.quality].ContainsKey(item.teamId))
            // {
            //     this.skillDicByQualityTeamId[item.quality][item.teamId] = new Dictionary<int, SkillRef>();
            // }
            // this.skillDicByQualityTeamId[item.quality][item.teamId].Add(item.level, item);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnAddSkillRef(SkillRef skillRef)
    // {
    //     BaseSkillData baseSkillData = new BaseSkillData();
    //     baseSkillData.SetRef(skillRef);
    //     this.OnAddSkill(baseSkillData);
    // }
    public void OnAddSkill(BaseSkillData data)
    {
        this.AddSkill(data);
    }
    public void OnRemoveSkill(BaseSkill data)
    {
        this.RemoveSkill(data);
    }
    public void OnRemoveAllHeroSkill()
    {
        this.RemoveAllHeroSkill();
    }

    /// <summary>
    /// 
    /// </summary>
    public SkillRef GetRef(int id)
    {
        // Debug.Log("SkillMgr.GetRef:" + id);
        return this.skillDic[id];
    }
    public SkillRef GetRef(int teamId, int lv)
    {
        return this.skillDicByTeamId[teamId][lv];
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSkill(int skillId, bool flag)
    {
        this.OnChangeSkill(this.GetRef(skillId), flag);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSkill(SkillRef skillRef, bool flag)
    {
        if (flag)
        {
            this.data.skillData.userSkills.Add(skillRef);
            if (!this.data.skillData.userSkillsById.ContainsKey(skillRef.id))
            {
                this.data.skillData.userSkillsById[skillRef.id] = new List<SkillRef>();
            }
            this.data.skillData.userSkillsById[skillRef.id].Add(skillRef);
            this.OnChangeSkillAttribute(skillRef, true);
        }
        else
        {
            this.data.skillData.userSkills.Remove(skillRef);
            this.data.skillData.userSkillsById[skillRef.id].Remove(skillRef);

        }
        // this.data.skillData.OnChangeAttribute();
        this.ChangeSkill?.Invoke(skillRef, flag);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeSkillAttribute(SkillRef skillRef, bool flag)
    {
        ESkillType eSkillType = (ESkillType)skillRef.type;
        // switch (eSkillType)
        // {
        //     case ESkillType.DFZJ:
        //         this.data.skillData.SetAddAttById(skillRef);
        //         break;
        // }

    }
    /// <summary>
    /// 
    /// </summary>
    public int GetSkillMaxLevel(SkillRef skillRef)
    {
        return this.skillDicByTeamId[skillRef.teamId].Count;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeUserPokerSkill(BasePokerItemData itemData)
    {
        this.ChangeUserPokerSkill?.Invoke(itemData);
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsCanUseSkill(SkillRef skillRef, int times)
    {
        if (!this.data.skillData.userSkillsById.ContainsKey(skillRef.id))
        {
            return true;
        }
        return this.data.skillData.userSkillsById[skillRef.id].Count < times;
    }
    /// <summary>
    /// 是否可以升级
    /// </summary>
    // public bool IsCanUpdate(int teamId)
    // {
    //     if (!this.skillDicByTeamId.ContainsKey(teamId))
    //     {
    //         return false;
    //     }
    //     // int type = this.skillDicByTeamId[teamId][0].type;
    //     if (!this.data.skillData.hasSkillsByTeamId.ContainsKey(teamId))
    //     {
    //         return true;
    //     }
    //     SkillRef skillRef = this.data.skillData.hasSkillsByTeamId[teamId];
    //     if (skillRef.level == this.GetSkillMaxLevel(skillRef))
    //     {
    //         return false;
    //     }
    //     return true;
    // }
    /// <summary>
    /// 是否爆炸
    /// </summary>
    // public SkillRef IsBomb()
    // {
    //     return this.data.skillData.GetSuccessSkillByType(ESkillType.BOMB);
    // }
    /// <summary>
    /// 是否復活
    /// </summary>
    // public SkillRef IsRevive()
    // {
    //     return this.data.skillData.GetSuccessSkillByType(ESkillType.REBIRTH);
    // }

    /// <summary>
    /// 获取技能通过类型
    /// </summary>
    // public SkillRef GetSkillByTeamId(int teamId)
    // {
    //     int lv = 1;
    //     if (this.data.skillData.hasSkillsByTeamId.ContainsKey(teamId))
    //     {
    //         lv = this.data.skillData.hasSkillsByTeamId[teamId].level + 1;
    //     }
    //     return this.skillDicByTeamId[teamId][lv];
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnCheckFight(float delta)
    {
        // 主动技能（BaseSkill）依赖这里的 OnUpdate 推进持续时间/间隔（例如周瑜火域、吕布跳劈等）。
        // 注意：技能在 OnUpdate 内可能会调用 OnRemove()，进而触发 SkillCenter.OnRemoveSkill 修改列表，
        // 因此这里必须倒序遍历，并且对异常做容错，避免“一次技能异常导致整帧战斗逻辑中断”。
        if (this.skillList == null || this.skillList.Count == 0)
        {
            return;
        }

        for (int i = this.skillList.Count - 1; i >= 0; i--)
        {
            BaseSkill item = this.skillList[i];
            if (item == null)
            {
                this.skillList.RemoveAt(i);
                continue;
            }
            try
            {
                item.OnUpdate(delta);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"[SkillMgr] Skill OnUpdate exception: {item.GetType().Name}, err={e}");
            }
        }
    }
}