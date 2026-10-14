using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 弹球
/// 长工
/// 2025-04-30 11:22
/// </summary>
public class TouchBallMgr : BaseMgr<TouchBallMgr>, IMgr
{
    //
    public TouchBallData data;
    public MapData mapData;
    //
    private Dictionary<int, CardRef> buildingRefDic;
    private Dictionary<int, List<CardRef>> buildingRefDicByType;
    // private Dictionary<int, BuyRef> buyRefs;
    // private Dictionary<int, BuyRef> buyRefDicByTeamId;
    private List<CardRef> buildingRefs;
    // private Dictionary<int, ObstacleRef> obstacleRefs;


    public event System.Action<BaseTouchBallDragItem> PointerDown;//拖动体拖动
    public event System.Action<BaseTouchBallDragItem> BagItemPointerDown;//受体拖动
    public event System.Action<BaseTouchBallDragItem> DragItemInMap;//拖动物去背包
    // public event System.Action<BaseTouchBallDragItem> DragItemInPending;//拖动物去待定区
    public event System.Action<float> ChangeBallSpeed;//改变球的速度

    public event System.Action<Vector3> AddBall;//添加球
    public event System.Action<TouchBallItem> BallGoHome;//球回到初始位置
    public event System.Action RefreshItem;//刷新item

    // public event System.Action<BaseObstacleItem> RemoveObstacle;//移除障碍物
    // public event System.Action<BaseWindItem> RemoveWind;//移除风
    // public event System.Action StarCompress;//开始挤压

    public override void Init()
    {
        base.Init();

        this.data = new TouchBallData();
        this.buildingRefDic = RefMgr.Instance.GetBuildingRefs();
        this.buildingRefDicByType = new Dictionary<int, List<CardRef>>();
        foreach (var item in this.buildingRefDic.Values)
        {
            if (!this.buildingRefDicByType.ContainsKey(item.gridType))
            {
                this.buildingRefDicByType[item.gridType] = new List<CardRef>();
            }
            this.buildingRefDicByType[item.gridType].Add(item);
        }
        this.buildingRefs = Enumerable.ToList(this.buildingRefDic.Values);
        // Dictionary<int, BuyRef> Refs = RefMgr.Instance.GetBuyRefs();


        // this.obstacleRefs = RefMgr.Instance.GetObstacleRefs();
    }
    public override void InitData()
    {
        base.InitData();
        this.mapData = FightMgr.Instance.data;
    }
    /// <summary>
    /// 
    /// </summary>
    public CardRef GetBuildingRef(int id)
    {
        return this.buildingRefDic[id];
    }
    // public ObstacleRef GetObstacleRef(int id)
    // {
    //     return this.obstacleRefs[id];
    // }
    public CardRef GetNextBuildingRefByQuality(CardRef buildingRef)
    {
        int quality = buildingRef.quality;
        int type = buildingRef.gridType;
        if (this.buildingRefDicByType[type].Count < quality)
        {
            return null;
        }
        return this.buildingRefDicByType[type][quality];
    }

    /// <summary>
    /// 
    /// </summary>
    public bool IsUpBuildingQuality(CardRef buildingRef)
    {
        int quality = buildingRef.quality;
        int type = buildingRef.gridType;
        if (this.buildingRefDicByType[type].Count < quality)
        {
            return false;
        }
        return true;
    }

    // public BuyRef GetBuyRef(int id)
    // {
    //     return this.buyRefs[id];
    // }
    /// <summary>
    /// 
    /// </summary>
    public CardRef GetRangeBuildingRef()
    {
        // int index = NumberUtils.GetWeightIndex<BuildingRef>(this.buildingRefs);
        int index = NumberUtils.GetRange(0, this.buildingRefs.Count);
        return this.buildingRefs[index];
    }
    /// <summary>
    /// 
    /// </summary>
    // public bool CanUseCard(CardRef building, SoliderData itemData)
    // {
    //     SkillRef skillRef = SkillMgr.Instance.GetRef(building.skillID);
    //     ESkillType skillType = (ESkillType)skillRef.type;
    //     bool flag = false;
    //     switch (skillType)
    //     {
    //         case ESkillType.Egg:
    //             flag = true;
    //             break;
    //         case ESkillType.Upgrade:
    //             if (SoliderMgr.Instance.CanUpSolider(itemData.Ref))
    //             {
    //                 flag = true;
    //                 break;
    //             }
    //             break;
    //         default:
    //             break;
    //     }
    //     return flag;
    // }
    /// <summary>
    /// 
    /// </summary>
    public bool CanUseCard(CardRef Ref, Solider role)
    {
        bool flag = false;
        ECardTargetType targetType = (ECardTargetType)Ref.targetType;
        if (targetType == ECardTargetType.Default)
        {
            flag = true;
        }
        else if (targetType == ECardTargetType.Any)
        {
            flag = role != null;
        }
        else if (targetType == ECardTargetType.DesignatedLv)
        {
            if (role != null)
            {
                if (role.ItemData.Ref.level == Ref.targetID)
                {
                    flag = true;
                }
            }
        }
        else if (targetType == ECardTargetType.DesignatedType)
        {
            if (role != null)
            {
                if (role.ItemData.Ref.soliderType == Ref.targetID)
                {
                    flag = true;
                }
            }
        }
        return flag;
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnPointerDown(BaseTouchBallDragItem item)
    {
        this.PointerDown?.Invoke(item);
    }
    public void OnBagItemPointerDown(BaseTouchBallDragItem item)
    {
        this.BagItemPointerDown?.Invoke(item);
    }
    public void OnDragItemInBag(BaseTouchBallDragItem item)
    {
        this.DragItemInMap?.Invoke(item);
    }
    public void OnChangeBallSpeed(float val)
    {
        this.ChangeBallSpeed?.Invoke(val);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddBall(Vector3 pos)
    {
        this.AddBall?.Invoke(pos);
    }
    public void OnBallGoHome(TouchBallItem val)
    {
        this.BallGoHome?.Invoke(val);
    }
    public void OnRefreshItem()
    {
        this.RefreshItem?.Invoke();
    }
    public EFightGridType GetGridItemDataType()
    {
        return (EFightGridType)NumberUtils.GetRange(1, (int)EFightGridType.Type_Max);
    }

    /// <summary>
    /// 
    /// </summary>
    // public void OnRemoveObstacle(BaseObstacleItem val)
    // {
    //     this.RemoveObstacle?.Invoke(val);
    // }
    // public void OnRemoveWind(BaseWindItem val)
    // {
    //     this.RemoveWind?.Invoke(val);
    // }
    // public void OnStarCompress()
    // {
    //     this.StarCompress?.Invoke();
    // }
    /// <summary>
    /// 是否碰撞建筑
    /// </summary>
    // public bool GetIsCollisionBuild(ELevelType type)
    // {
    //     return (type == ELevelType.Default || type == ELevelType.Snow);
    // }
    // public RigidbodyType2D GetBudleRb(ELevelType type)
    // {
    //     RigidbodyType2D bodyType;
    //     if (type == ELevelType.Snow
    //     || type == ELevelType.Wind
    //     || type == ELevelType.Compress)
    //     {
    //         bodyType = RigidbodyType2D.Dynamic;

    //     }
    //     else
    //     {
    //         bodyType = RigidbodyType2D.Static;
    //     }

    //     return bodyType;
    // }

    /// <summary>
    /// 
    /// </summary>
    public void OnStartFight()
    {
        this.data.OnReset();
    }
}