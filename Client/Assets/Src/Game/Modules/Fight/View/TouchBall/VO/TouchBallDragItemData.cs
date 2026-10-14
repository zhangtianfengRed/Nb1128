using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-01 17:25
/// </summary>
public class TouchBallDragItemData : BaseData
{
    //
    public int id;
    
    //
    public CardRef Ref;
    //
    // public int touchNum;
    // public int touchMax;
    // public float touchInterval;
    // public float touchTime;
    //
    public CardItemData cardItemData;
    
    //
    public int exp;

    public EFightGridType gridType;
    public List<Vector2Int> indexs;
    
    public EDragItemState gridState;
    public RigidbodyType2D bodyType;

    public override void Init()
    {
        base.Init();
        // this.touchInterval = PlayerMgr.Instance.GetGlobalVal(1000005) / 1000f;
        this.gridState = EDragItemState.Pending;
        this.bodyType = RigidbodyType2D.Static;

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetRef(CardRef Ref)
    {
        this.Ref = Ref;

        this.id = Ref.id;
        // this.gridState = EDragItemState.Pending;
        // this.touchMax = Ref.speed;
        // this.exp = Ref.exp;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetItemData(CardItemData itemData)
    {
        this.SetRef(itemData.Ref);
        this.cardItemData = itemData;
        // this.gridState = EDragItemState.Pending;
        // this.touchMax = Ref.speed;
        // this.exp = Ref.exp;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetGridType(EFightGridType gridType)
    {
        this.gridType = gridType;
        this.indexs = TouchBallEnum.GetIndexs(gridType);
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnAddExp()
    // {
    //     this.touchNum--;

    // }
    // public void OnAddExp(int exp)
    // {
    //     this.exp += exp;

    // }
}