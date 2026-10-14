using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-11-16 10:50
/// </summary>
public class HeroMgr : BaseMgr<HeroMgr>, IMgr
{
    public MapData data;

    public Dictionary<int, HeroRef> heroRefDic;
    public Dictionary<int, Dictionary<int, HeroRef>> heroRefDicByTypeNum;
    // public Dictionary<int, CombinationRef> combinationRefs;
    // public Dictionary<int, CombinationRef> combinationRefsByType;


    public override void Init()
    {
        base.Init();

        // Dictionary<int, HeroRef> Refs = RefMgr.Instance.GetHeroRefs();
        // this.heroRefDic = Refs;
        // this.heroRefDicByTypeNum = new Dictionary<int, Dictionary<int, HeroRef>>();
        // foreach (var item in Refs.Values)
        // {
        //     if (!this.heroRefDicByTypeNum.ContainsKey(item.type))
        //     {
        //         this.heroRefDicByTypeNum[item.type] = new Dictionary<int, HeroRef>();
        //     }
        //     this.heroRefDicByTypeNum[item.type][item.num] = item;
        // }

        // this.combinationRefsByType = new Dictionary<int, CombinationRef>();
        // this.combinationRefs = RefMgr.Instance.GetCombinationRefs();
        // foreach (var item in this.combinationRefs.Values)
        // {
        //     this.combinationRefsByType[item.type] = item;
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    public override void InitData()
    {
        base.InitData();

    }
    /// <summary>
    /// 
    /// </summary>
    public HeroRef GetRef(int id)
    {
        return this.heroRefDic[id];
    }
    // public CombinationRef GetCombinationRefByType(int type)
    // {
    //     return this.combinationRefsByType[type];
    // }
    public bool HasType(int type)
    {
        return this.heroRefDicByTypeNum.ContainsKey(type);
    }
    public HeroRef GetRefBNum(int type, int lv)
    {
        return this.heroRefDicByTypeNum[type][lv];
    }
}