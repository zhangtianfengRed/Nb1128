using System.Collections.Generic;
using Unity.VisualScripting;

/// <summary>
/// 战斗玩家数据
/// 长工
/// 2025-12-05 11:56
/// </summary>
public class FightPlayerData : BaseData
{
    //
    public string name;
    public string icon;
    public int score;
    public Dictionary<int, int> typeAndLvDic;
    public List<int> threeChoiceIds;
    // public List<int> newSoliderTypes;//新兵种出现
    public List<BaseWeightRef> newSoliderWeightRefs;//新兵种出现

    public override void Init()
    {
        base.Init();
        this.typeAndLvDic = new Dictionary<int, int>();
        this.threeChoiceIds = new List<int>();
        // this.newSoliderTypes = new List<int>();
        this.newSoliderWeightRefs = new List<BaseWeightRef>();
    }
    public override void OnReset()
    {
        this.typeAndLvDic.Clear();
        this.threeChoiceIds.Clear();
        this.newSoliderWeightRefs.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetTypeAndLvDic(Dictionary<int, int> typeAndLvDic)
    {
        int lv;
        int type;
        // int quality = 1;
        // Dictionary<int, Dictionary<int, SoliderRef>> refss = DictionaryUtils.RandomValue(this.soliderRefsByTypeQualityLv);
        SoliderRef soliderRef;
        BaseWeightRef baseWeightRef;
        foreach (var item in typeAndLvDic)
        {
            type = item.Key;
            lv = item.Value;
            soliderRef = SoliderMgr.Instance.GetSoliderRefByTypeLv(type, lv);
            baseWeightRef = new BaseWeightRef();
            baseWeightRef.id = soliderRef.id;
            baseWeightRef.weight = soliderRef.firstWeight;
            this.newSoliderWeightRefs.Add(baseWeightRef);
        }
    }
    /// <summary>
    /// 改变新兵种的权重
    /// </summary>
    public void OnChangeNewSoliderWeight(SoliderRef soliderRef)
    {
        BaseWeightRef baseWeightRef = null;
        foreach (var item in this.newSoliderWeightRefs)
        {
            if (item.id == soliderRef.id)
            {
                baseWeightRef = item;
                break;
            }
        }
        baseWeightRef.weight = soliderRef.weight;

    }
}