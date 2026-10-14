using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-27 12:39
/// </summary>
public class ThreeChoiceMgr : BaseMgr<ThreeChoiceMgr>, IMgr
{
    //
    private MapData data;

    //
    private Dictionary<int, ChoiceRef> choiceRefDic;

    //
    private Dictionary<int, List<ChoiceRef>> choiceRefDicByTime;
    private Dictionary<int, Dictionary<int, List<ChoiceRef>>> choiceRefDicByTimesType;
    private List<ChoiceNumsRef> choiceNumsRefs;

    public event System.Action<ThreeChoiceItem> BuyItem;//

    public override void Init()
    {
        base.Init();

        this.choiceRefDic = RefMgr.Instance.GetChoiceRefs();

        // this.choiceRefDicByTimesType = new Dictionary<int, Dictionary<int, List<ChoiceRef>>>();
        this.choiceRefDicByTime = new Dictionary<int, List<ChoiceRef>>();
        foreach (var item in this.choiceRefDic.Values)
        {
            if (!this.choiceRefDicByTime.ContainsKey(item.time))
            {
                this.choiceRefDicByTime[item.time] = new List<ChoiceRef>();
            }
            this.choiceRefDicByTime[item.time].Add(item);
            // if (!this.choiceRefDicByTimesType.ContainsKey(item.time))
            // {
            //     this.choiceRefDicByTimesType[item.time] = new Dictionary<int, List<ChoiceRef>>();
            // }
            // if (!this.choiceRefDicByTimesType[item.time].ContainsKey(item.type))
            // {
            //     this.choiceRefDicByTimesType[item.time][item.type] = new List<ChoiceRef>();
            // }
            // this.choiceRefDicByTimesType[item.time][item.type].Add(item);
        }
        this.choiceNumsRefs = new List<ChoiceNumsRef>();
        Dictionary<int, ChoiceNumsRef> Refs = RefMgr.Instance.GetChoiceNumsRefs();
        foreach (var item in Refs.Values)
        {
            this.choiceNumsRefs.Add(item);
            if (item.card4 != 0)
            {
                item.cards = new int[] { item.card1, item.card2, item.card3, item.card4 };
            }
            else if (item.card3 != 0)
            {
                item.cards = new int[] { item.card1, item.card2, item.card3 };

            }
            else if (item.card2 != 0)
            {
                item.cards = new int[] { item.card1, item.card2 };

            }
            else if (item.card1 != 0)
            {
                item.cards = new int[] { item.card1 };
            }
            // 初始化额外卡牌数组（如果配置了额外卡牌范围）
            if (item.extraCardNum > 0 && item.extraCardMinId > 0 && item.extraCardMaxId > 0)
            {
                item.extraCards = new int[item.extraCardNum];
            }
        }

    }
    public override void InitData()
    {
        base.InitData();
        this.data = FightMgr.Instance.data;

    }
    /// <summary>
    /// 
    /// </summary>
    public ChoiceRef GetRef(int id)
    {
        return this.choiceRefDic[id];
    }
    public ChoiceNumsRef GetChoiceNumsRefByTimes(int times)
    {
        if (this.choiceNumsRefs == null || this.choiceNumsRefs.Count <= 0)
        {
            return null;
        }
        if (times < 0) times = 0;
        // times 是“第几次/第几轮”的计数，作为 list 下标必须在 [0, Count-1]
        if (times >= this.choiceNumsRefs.Count)
        {
            times = this.choiceNumsRefs.Count - 1;
        }
        return this.choiceNumsRefs[times];
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnBuyItem(ThreeChoiceItem item)
    {
        this.BuyItem.Invoke(item);
    }
    /// <summary>
    /// 
    /// </summary>
    private int GetTimes(int times)
    {
        // 注意：Dictionary 的 Keys 遍历顺序不保证有序。
        // 这里需要返回“>=times 的最小 key”，否则会出现例如 times=3 却命中 50 的卡池，导致第三回合卡牌异常。
        int bestKey = int.MaxValue;
        foreach (var key in this.choiceRefDicByTime.Keys)
        {
            if (key >= times && key < bestKey)
            {
                bestKey = key;
            }
        }

        if (bestKey != int.MaxValue)
        {
            return bestKey;
        }

        // 兜底：如果 times 超过了配置的最大 key，则使用最大 key（沿用最后一个卡池）
        if (this.choiceRefDicByTime.Count > 0)
        {
            return this.choiceRefDicByTime.Keys.Max();
        }

        return 0;
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnAddWeapon(ThreeChoiceItemData itemData)
    // {
    // if (itemData.type == EChoiceType.Weapon)
    //     {
    //         WeaponMgr.Instance.OnAddWeaponById(itemData.targetRef.id);
    //     }
    //     else if (itemData.type == EChoiceType.Frontweapon)
    //     {
    //         FrontWeaponMgr.Instance.OnAddWeaponById(itemData.targetRef.id);
    //     }
    //     else if (itemData.type == EChoiceType.Skill)
    //     {
    //         // FrontWeaponMgr.Instance.OnAddWeaponById(itemData.Ref.weaponId);
    //         // SkillMgr.Instance.OnChangeSkill(itemData.targetRef as SkillRef, true);
    //     }

    //     // CompoundMgr.Instance.OnIssuingCards(10);

    // }

    /// <summary>
    /// 
    /// </summary>
    public ChoiceRef GetChoiceRefByTime(int time, Dictionary<int, int> typeAndLvDic, List<int> threeChoiceIds, List<int> excludeChoiceIds = null)
    {
        time = this.GetTimes(time);
        List<ChoiceRef> optionalRefs = this.choiceRefDicByTime[time];
        // 正常卡池不产出广告触发卡（triggerType=Ad）；广告卡只通过“额外卡”范围产出
        List<ChoiceRef> selectedRefs = this.GetSelectedRefsExcludeAd(optionalRefs, typeAndLvDic, excludeChoiceIds);
        // List<BaseWeightRef> weaponRefs = this.GetWeaponRefs(selectedRefs, threeChoiceIds);
        int index = NumberUtils.GetWeightIndex(selectedRefs);
        // string str = "";
        // foreach (var item in selectedRefs)
        // {
        //     str += "id:" + item.id + " weight:" + item.weight;
        // }
        // Debug.Log("ThreeChoice=" + str);
        ChoiceRef choiceRef = selectedRefs[index];
        if (threeChoiceIds.IndexOf(choiceRef.id) == -1)
        {
            threeChoiceIds.Add(choiceRef.id);
        }
        return choiceRef;
    }
    /// <summary>
    /// 
    /// </summary>
    public CardRef GetCardRef(ChoiceRef choiceRef)
    {
        CardRef Ref;

        Ref = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);

        return Ref;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeItemDatasByType(List<ThreeChoiceItemData> itemDatas, EChoiceType type)
    {

        // if (type == EChoiceType.Hero)
        // {
        //     this.OnChangeItemDatasHero(itemDatas, this.data.enemyData.heroDatas);
        // }
        // else if (type == EChoiceType.Skill)
        // {
        //     this.OnChangeSkillItemDatas(itemDatas);
        // }
        // else if (type == EChoiceType.Poker)
        // {
        //     this.OnChangePokerItemDatas(itemDatas);
        // }
    }
    public void OnChangeItemDatasHero(List<ThreeChoiceItemData> itemDatas, int times)
    {
        int length;
        times = this.GetTimes(times);
        List<ChoiceRef> optionalRefs = this.choiceRefDicByTimesType[times][(int)EChoiceType.Hero];
        List<ChoiceRef> selectedRefs = new List<ChoiceRef>();
        SoliderRef soliderRef;
        foreach (var item in optionalRefs)
        {
            soliderRef = SoliderMgr.Instance.GetCurrSoliderRefByType(item.itemId);
            if (SoliderMgr.Instance.IsUnlock(soliderRef))
                selectedRefs.Add(item);
        }

        length = itemDatas.Count;
        int[] indexs = NumberUtils.GetWeightIndex<ChoiceRef>(selectedRefs, length);
        // List<BaseBagItemData> weapons = DictionaryUtils.GetRandomList(WeaponBagMgr.Instance.data.weaponDic, length);
        ThreeChoiceItemData itemData;
        for (int i = 0; i < length; i++)
        {
            itemData = itemDatas[i];
            itemData.SetRef(selectedRefs[indexs[i]]);
        }

    }

    public void OnChangeSkillItemDatas(List<ThreeChoiceItemData> itemDatas)
    {
        int length;

        List<ChoiceRef> selectedRefs = new List<ChoiceRef>();
        List<ChoiceRef> optionalRefs = this.choiceRefDicByTime[(int)EChoiceType.Skill];



        // selectedRefs.AddRange(this.GetCanUseSkill(this.data.skillData.userSkills));
        // SkillRef skillRef;
        // foreach (var item in optionalRefs)
        // {
        //     if (item.times != 0)
        //     {
        //         skillRef = SkillMgr.Instance.GetRef(item.weaponId);
        //         if (!SkillMgr.Instance.IsCanUseSkill(skillRef, item.times))
        //         {
        //             continue;
        //         }
        //     }
        //     if (item.isPreCondition)
        //     {
        //         skillRef = SkillMgr.Instance.GetRef(item.weaponId);
        //         if (!HeroMgr.Instance.teamPreCondition.OnCheckPreCondition(this.data.enemyData.heroDatas, skillRef.para2, skillRef.para1))
        //         {
        //             continue;
        //         }
        //     }
        //     selectedRefs.Add(item);
        // }
        length = itemDatas.Count;
        int[] indexs = NumberUtils.GetWeightIndex<ChoiceRef>(selectedRefs, length);
        // List<BaseBagItemData> weapons = DictionaryUtils.GetRandomList(WeaponBagMgr.Instance.data.weaponDic, length);
        ThreeChoiceItemData itemData;
        for (int i = 0; i < length; i++)
        {
            itemData = itemDatas[i];
            itemData.SetRef(selectedRefs[indexs[i]]);
        }
    }


    /// <summary>
    /// 
    /// </summary>
    private List<ChoiceRef> GetCanUseSkill(List<SkillRef> list)
    {
        int length2 = list.Count;
        int[] ids = new int[length2];
        for (int i = 0; i < length2; i++)
        {
            ids[i] = list[i].id;
        }
        List<ChoiceRef> selectedRefs = this.GetCanUseChoiceRef(EChoiceType.Skill, ids);
        return selectedRefs;
    }
    /// <summary>
    /// 
    /// </summary>
    private List<ChoiceRef> GetCanUseChoiceRef(EChoiceType type, int[] outIds)
    {
        List<ChoiceRef> optionalRefs = this.choiceRefDicByTime[(int)type];
        if (outIds == null || outIds.Length == 0)
        {
            return optionalRefs;
        }

        List<ChoiceRef> selectedRefs = new List<ChoiceRef>();
        int length = optionalRefs.Count;
        ChoiceRef choiceRef;
        for (int i = 0; i < length; i++)
        {
            choiceRef = optionalRefs[i];
            if (Array.IndexOf(outIds, choiceRef.itemId) != -1)
            {
                continue;
            }
            selectedRefs.Add(choiceRef);
        }
        return selectedRefs;
    }
    /// <summary>
    /// 
    /// </summary>
    private List<ChoiceRef> GetSelectedRefs(List<ChoiceRef> optionalRefs, Dictionary<int, int> typeAndLvDic, List<int> excludeChoiceIds = null)
    {
        // 默认不排除广告触发卡（用于“额外卡”范围抽取等逻辑）
        return this.GetSelectedRefsImpl(optionalRefs, typeAndLvDic, excludeChoiceIds, excludeAdTriggerCard: false);
    }

    /// <summary>
    /// 正常卡池抽取用：排除广告触发卡（triggerType=Ad）
    /// </summary>
    private List<ChoiceRef> GetSelectedRefsExcludeAd(List<ChoiceRef> optionalRefs, Dictionary<int, int> typeAndLvDic, List<int> excludeChoiceIds = null)
    {
        List<ChoiceRef> selectedRefs = this.GetSelectedRefsImpl(optionalRefs, typeAndLvDic, excludeChoiceIds, excludeAdTriggerCard: true);
        if (selectedRefs.Count == 0)
        {
            // 兜底：如果配置导致非广告卡都被过滤光，回退到不排除广告卡，避免后续权重抽取崩溃。
            // 如需严格禁止广告卡，请确保配置中正常卡池存在非Ad卡。
            GameLog.Log("正常卡池过滤广告卡后为空，已回退到允许广告卡（请检查Choice/卡牌配置）");
            selectedRefs = this.GetSelectedRefsImpl(optionalRefs, typeAndLvDic, excludeChoiceIds, excludeAdTriggerCard: false);
        }
        return selectedRefs;
    }

    private List<ChoiceRef> GetSelectedRefsImpl(List<ChoiceRef> optionalRefs, Dictionary<int, int> typeAndLvDic, List<int> excludeChoiceIds, bool excludeAdTriggerCard)
    {
        List<ChoiceRef> selectedRefs = new List<ChoiceRef>();
        CardRef cardRef;
        foreach (var item in optionalRefs)
        {
            if (item.weight == 0)
            {
                continue;
            }
            // 排除额外卡牌的Choice ID
            if (excludeChoiceIds != null && excludeChoiceIds.Contains(item.id))
            {
                continue;
            }
            if (item.itemId != 0)
            {
                // soliderData = this.GetSoliderDataByType(item.preTeamId, soliderDatas);
                // if (soliderData == null)
                // {
                //     continue;
                // }
                cardRef = TouchBallMgr.Instance.GetBuildingRef(item.itemId);
                if (excludeAdTriggerCard)
                {
                    ECardTriggerType triggerType = (ECardTriggerType)cardRef.triggerType;
                    if (triggerType == ECardTriggerType.Ad)
                    {
                        continue;
                    }
                }
                ECardTargetType targetType = (ECardTargetType)cardRef.targetType;
                if (targetType == ECardTargetType.DesignatedType)
                {
                    if (!typeAndLvDic.ContainsKey(cardRef.targetID))
                    {
                        continue;
                    }
                }
            }
            selectedRefs.Add(item);
            // soliderRef = SoliderMgr.Instance.GetCurrSoliderRefByType(item.itemId);
        }
        return selectedRefs;
    }
    /// <summary>
    /// 获取选项的
    /// </summary>

    private List<BaseWeightRef> GetWeaponRefs(List<ChoiceRef> optionalRefs, List<int> threeChoiceIds)
    {
        List<BaseWeightRef> weaponRefs = new List<BaseWeightRef>();
        BaseWeightRef weaponRef;
        foreach (var item in optionalRefs)
        {
            // if (item.weight == 0)
            // {
            //     continue;
            // }
            weaponRef = new BaseWeightRef();
            weaponRef.id = item.id;
            if (threeChoiceIds.IndexOf(weaponRef.id) == -1)
            {
                weaponRef.weight = item.firstWeight;
            }
            else
            {
                weaponRef.weight = item.weight;
            }
            weaponRefs.Add(weaponRef);
            // soliderRef = SoliderMgr.Instance.GetCurrSoliderRefByType(item.itemId);
        }
        return weaponRefs;
    }

    /// <summary>
    /// 
    /// </summary>
    private ChoiceRef GetRandomChoiceRef(List<ChoiceRef> refs)
    {
        if (refs.Count == 0)
        {
            GameLog.Log("获取choiceRef为空");
            return null;
        }
        int weights = 0;
        int length = refs.Count;
        for (int i = 0; i < length; i++)
        {
            weights += refs[i].weight;
        }
        int random = NumberUtils.GetRange(0, weights);
        int index = 0;
        for (int i = 0; i < length; i++)
        {
            if (random <= refs[i].weight)
            {
                index = i;
                break;
            }
            random -= refs[i].weight;
        }
        return refs[index];
    }
    /// <summary>
    /// 从指定范围中选择额外卡牌
    /// </summary>
    public List<ChoiceRef> GetExtraCardRefsFromRange(int minId, int maxId, int count, Dictionary<int, int> typeAndLvDic)
    {
        List<ChoiceRef> extraRefs = new List<ChoiceRef>();
        List<ChoiceRef> candidateRefs = new List<ChoiceRef>();
        
        // 从Choice表中筛选出指定范围内的卡牌
        foreach (var item in this.choiceRefDic.Values)
        {
            if (item.id >= minId && item.id <= maxId)
            {
                candidateRefs.Add(item);
            }
        }
        
        // 过滤符合条件的卡牌
        List<ChoiceRef> selectedCandidates = this.GetSelectedRefs(candidateRefs, typeAndLvDic);
        
        // 如果候选卡牌数量不足，返回所有可用的
        if (selectedCandidates.Count == 0)
        {
            GameLog.Log($"指定范围[{minId}-{maxId}]内没有可用的卡牌");
            return extraRefs;
        }
        
        // 随机选择指定数量的卡牌（不重复）
        List<ChoiceRef> availableRefs = new List<ChoiceRef>(selectedCandidates);
        for (int i = 0; i < count && availableRefs.Count > 0; i++)
        {
            int index = NumberUtils.GetWeightIndex(availableRefs);
            extraRefs.Add(availableRefs[index]);
            availableRefs.RemoveAt(index);
        }
        
        return extraRefs;
    }
}
public enum EChoiceType
{
    Hero = 1,
    // Frontweapon,
    // Assistant,//辅助
    Skill,//技能
    // Poker,//小丑牌
}