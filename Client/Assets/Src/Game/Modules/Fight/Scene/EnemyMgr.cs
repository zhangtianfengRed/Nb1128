using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-21 16:05
/// </summary>
public class EnemyMgr : BaseMgr<EnemyMgr>, IMgr
{
    public MapData data;
    //
    private EnemyFindTarget findTarget;

    private Dictionary<int, MonsterRef> monsterRefs;
    public event System.Action<Solider> RemoveMonster;//
    public event System.Action StartBrush;//
    public event System.Action<EFightEmoteType> ShowEmote;//

    public override void Init()
    {
        base.Init();
        this.findTarget = new EnemyFindTarget();
        // this.monsterRefs = RefMgr.Instance.GetMonsterRefs();
    }
    public override void InitData()
    {
        base.InitData();
        this.findTarget.data = data;

    }
    public MonsterRef GetMonsterRef(int id)
    {
        return this.monsterRefs[id];
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeLifeBar(LivingBar baseLifeBar, bool isAdd)
    {
        if (isAdd)
        {
            this.data.lifeBars.Add(baseLifeBar);
        }
        else
        {
            this.data.lifeBars.Remove(baseLifeBar);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddData(SoliderData itemData)
    {
        if (itemData == null)
        {
            return;
        }
        if (itemData.camp == ERoleCamp.A)
        {
            this.data.enemyData.soliderDatasA.Add(itemData);
        }
        else
        {
            this.data.enemyData.soliderDatasB.Add(itemData);
        }

        if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
        {
            int soliderType = itemData.Ref != null ? itemData.Ref.soliderType : 0;
            FightMgr.Instance.affixMgr.OnGainSolider(itemData.camp, soliderType, 1);
        }
    }
    /// </summary>
    public void OnRemoveData(SoliderData itemData)
    {
        itemData.SetBgItemData(null);
        if (itemData.camp == ERoleCamp.A)
        {
            this.data.enemyData.soliderDatasA.Remove(itemData);
        }
        else
        {
            this.data.enemyData.soliderDatasB.Remove(itemData);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public FightBgItemData GetCellItemData(ERoleCamp camp, SoliderRef soliderRef)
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
        List<FightBgItemData> emptyItemDatas = new List<FightBgItemData>();
        FightBgItemData currItem = null;
        foreach (var item in itemDatas)
        {
            if (item.IsFull())
            {
                continue;
            }
            if (item.id == soliderRef.soliderType)
            {
                currItem = item;
                break;
            }
            if (item.id != 0)
            {
                continue;
            }
            emptyItemDatas.Add(item);
        }
        if (currItem != null)
        {
            return currItem;
        }
        if (emptyItemDatas.Count == 0)
        {
            return null;
        }
        return NumberUtils.GetRange(emptyItemDatas);
    }

    public void OnRemoveMonster(Solider baseLiving)
    {
        // this.data.enemyData.OnReset();
        this.RemoveMonster(baseLiving);
    }
    public void OnStartBrush()
    {
        // if (!this.data.enemyData.isStartBrushingMonsters)
        // {
        //     return;
        // }
        this.StartBrush();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnShowEmote(EFightEmoteType type)
    {
        this.ShowEmote?.Invoke(type);
    }
    public void OnStartFight()
    {
        // List<HeroData> heros = this.data.enemyData.heroDatas;
        // HeroMgr.Instance.team.OnCheckTeam(heros);

        // this.OnStartAttack();
    }


}