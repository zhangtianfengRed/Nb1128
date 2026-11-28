
using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2023-11-15 11:23
/// </summary>
public class BuffMgr : BaseMgr<BuffMgr>, IMgr
{
    public MapData data;
    private Dictionary<int, BuffRef> buffRefs;

    public event System.Action<BaseBuffData> AddBuff;//
    public event System.Action<BaseBuff> RemoveBuff;//

    public override void Init()
    {
        base.Init();

        this.buffRefs = RefMgr.Instance.GetBuffRefs();
    }
    /// <summary>
    /// 
    /// </summary>
    public BuffRef GetRef(int id)
    {
        return this.buffRefs[id];
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddBuff(BaseBuffData baseBuffData)
    {
        if (FightMgr.Instance?.finalStarSkills.HandleAttackBasedBuff(baseBuffData) == true) return;
        this.AddBuff(baseBuffData);
    }
    public void OnRemoveBuff(BaseBuff baseBuff)
    {
        if (BattleLogger.IsEnabled && baseBuff != null && baseBuff.Data != null && baseBuff.Data.target != null)
        {
            var t = baseBuff.Data.target;
            string tgt = t.livingData != null ? t.livingData.DisplayName : t.gameObject.name;
            string bn = BuffUtil.GetBuffDisplayNameForLog(baseBuff.Data);
            BattleLogger.LogBuffRemove(tgt, bn);
        }
        this.RemoveBuff(baseBuff);
    }
    /// <summary>
    /// 
    /// </summary>
    // public BaseBuffData GetBuffData(EBuffType type, BaseLiving target, float buffVal, float buffTime)
    // {
    //     BaseBuffData buffData = new BaseBuffData();
    //     buffData.buffVal = buffVal;
    //     buffData.target = target;
    //     buffData.buffTime = buffTime;
    //     buffData.type = type;
    //     return buffData;
    // }
    public BaseBuffData GetBuffData(BaseBuffData buffData, BaseLiving target, BaseLiving sourceLiving, float buffVal, float buffTime)
    {
        buffData.buffVal = buffVal;
        buffData.target = target;
        buffData.sourceLiving = sourceLiving;
        buffData.buffTime = buffTime;
        // buffData.type = type;
        return buffData;
    }
    public BaseBuffData GetBuffData(int id, BaseLiving target = null)
    {
        BaseBuffData buffData = null;
        BuffRef buffRef = this.GetRef(id);
        EBuffType buffVal = (EBuffType)buffRef.type;
        switch (buffVal)
        {
            case EBuffType.Burn:
                buffData = new BurnBuffData();
                break;
            case EBuffType.Poison:
                buffData = new PoisonBuffData();
                break;
            // case EBuffType.Move:
            //     buffData = new MoveBuffData();
            //     break;
            default:
                buffData = new BaseBuffData();
                break;

        }
        if (buffData != null)
        {
            buffData.SetRef(buffRef);
            buffData.target = target;
        }
        return buffData;
    }
    /// <summary>
    /// 
    /// </summary>
    // public T AddBuff<T>(BaseLiving target, float buffVal, float buffTime) where T : BaseBuff
    // {
    //     T buff = target.gameObject.GetComponent<T>();
    //     if (buff != null)
    //     {
    //         buff.OnReset();
    //         buff.Data.buffTime = buffTime;
    //     }
    //     else
    //     {
    //         buff = target.gameObject.AddComponent<T>();
    //         BaseBuffData buffData = new MoveBuffData();
    //         buffData.buffVal = buffVal;
    //         buffData.target = target;
    //         buffData.buffTime = buffTime;
    //         buff.Init(buffData);
    //     }
    //     return buff;
    // }
}
