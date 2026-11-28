using System.Collections.Generic;
using UnityEngine;

/// <summary>
///
/// 长工
/// 2025-12-02 15:51
/// </summary>
public class FightBgMgr : BaseMgr<FightBgMgr>, IMgr
{
    public MapData data;
    public event System.Action StartNextCard;//开始下一个卡牌
    public event System.Action EndNextCard;//结束下一个卡牌

    public override void Init()
    {
        base.Init();

    }
    public override void InitData()
    {
        base.InitData();

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartNextCard()
    {
        this.StartNextCard?.Invoke();
    }
    public void OnEndNextCard()
    {
        this.EndNextCard?.Invoke();
    }
    // 待落地的召唤批次数：每批召唤起飞时 +1，最后一只落地回调时 -1；
    // FightBgCenter.StartAllCards 用它等待全部召唤落地后再开打（带超时兜底）。
    private int pendingSummonBatches;
    public void NotifySummonBatchLaunched()
    {
        this.pendingSummonBatches++;
    }
    public void NotifySummonBatchLanded()
    {
        this.pendingSummonBatches = Mathf.Max(0, this.pendingSummonBatches - 1);
    }
    public void ResetSummonBatches()
    {
        this.pendingSummonBatches = 0;
    }
    public bool AllSummonBatchesLanded
    {
        get { return this.pendingSummonBatches <= 0; }
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItemData GetCellItemData(ERoleCamp camp)
    {
        List<FightBgItemData> itemDatas;
        if (camp == ERoleCamp.A)
        {
            itemDatas = this.data.fightBgData.itemDatasA;
        }
        else
        {
            itemDatas = this.data.fightBgData.itemDatasB;
        }
        // itemDatas = this.data.fightBgData.itemDatas;
        List<FightBgItemData> emptyItemDatas = new List<FightBgItemData>();

        foreach (var item in itemDatas)
        {
            if (item.IsEmpty() || item.HasUnspentCard)
            {
                continue;
            }
            // if (!item.IsUse(camp))
            // {
            //     continue;
            // }

            emptyItemDatas.Add(item);
        }
        if (emptyItemDatas.Count == 0)
        {
            return null;
        }
        return NumberUtils.GetRange(emptyItemDatas);
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItemData GetCellItemDataNoRole(ERoleCamp camp)
    {
        List<FightBgItemData> itemDatas;
        if (camp == ERoleCamp.A)
        {
            itemDatas = this.data.fightBgData.itemDatasA;
        }
        else
        {
            itemDatas = this.data.fightBgData.itemDatasB;
        }
        // itemDatas = this.data.fightBgData.itemDatas;
        List<FightBgItemData> emptyItemDatas = new List<FightBgItemData>();

        foreach (var item in itemDatas)
        {
            if (item.IsEmpty())
            {
                continue;
            }
            if (item.HasCard())
            {
                continue;
            }
            // if (!item.IsUse(camp))
            // {
            //     continue;
            // }

            emptyItemDatas.Add(item);
        }
        if (emptyItemDatas.Count == 0)
        {
            return null;
        }
        return NumberUtils.GetRange(emptyItemDatas);
    }

}
