using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-11-07 21:49
/// </summary>
[System.Serializable]
public class FightBgItemData : BaseData
{
    //
    public Vector2Int XY;
    public Vector3 pos;
    // public bool isEmpty = false; //是否空
    public ERoleCamp camp; //
    // public List<Vector3> points; //
    public List<List<Vector3>> pointss; //
    //
    public int pointIndex;
    public int id;
    public List<Solider> roles; //
    public List<SoliderData> roleDatas; //

    public int maxNum;


    public CardRef cardRef;
    public string cardIcon;
    public int cardPortraitRoleType { get; private set; }
    public bool isOpenCard;
    public bool isUseCard;
    public bool isActivated;//buff是否已激活
    public bool hasWatchedAd;//是否已经看过广告（用于判断是否需要再次观看）
    public SoliderRef soliderRef;
    public SoliderRef summonRef;
    public bool HasFinalStar => this.roleDatas.Count > 0 && this.roleDatas[0].IsFinalStar;
    public bool HasStarSingleton => this.roleDatas.Count > 0 && SoliderData.IsStarSingleton(this.roleDatas[0]?.Ref, this.camp);
    public bool HasUnspentCard => this.HasCard() && !this.isUseCard;

    public override void Init()
    {
        base.Init();
        // this.points = new List<Vector3>();
        this.roles = new List<Solider>();
        this.roleDatas = new List<SoliderData>();
        this.pointss = new List<List<Vector3>>();
    }
    public override void OnReset()
    {
        // this.isEmpty = false;
        this.OnResetRole();
        this.SetCardRef(null);
        this.isUseCard = false;
        this.isActivated = false;
        this.hasWatchedAd = false;
    }
    protected void OnResetRole()
    {
        this.pointIndex = 0;
        this.roles.Clear();
        this.roleDatas.Clear();
        this.id = 0;
        this.soliderRef = null;
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsFull()
    {
        // return this.points.Count == this.pointIndex;
        return this.maxNum <= this.roleDatas.Count;
    }
    public bool IsEmpty()
    {
        return this.roleDatas.Count != 0;
    }
    public bool HasCard()
    {
        return this.isOpenCard;
    }

    /// <summary>
    /// 获取下一个可用位置点（按将加入后的数量所在方案取末位；正式站位以 RefreshRolesLayout 重排为准）
    /// </summary>
    public Vector3 GetPoint()
    {
        this.pointIndex++;
        int scheme = Mathf.Clamp(this.roleDatas.Count, 1, this.pointss.Count);
        List<Vector3> layout = this.pointss[scheme - 1];
        return layout[layout.Count - 1];
    }

    /// <summary>
    /// 按当前士兵数量重排格内全部站位：取 pointss[数量-1] 方案，第 i 个兵站第 i 个点。
    /// 人数变化（加兵/换格）后调用；方案 1~3 为居中排布，4~6 逐级铺开。
    /// </summary>
    public void RefreshRolesLayout()
    {
        int count = this.roles.Count;
        if (count <= 0 || this.pointss == null || this.pointss.Count < count)
        {
            return;
        }
        List<Vector3> layout = this.pointss[count - 1];
        for (int i = 0; i < count; i++)
        {
            Solider role = this.roles[i];
            if (role == null)
            {
                continue;
            }
            role.ItemData.currPos = role.transform.position = layout[i];
            role.OnChangeOrder();
        }
        this.pointIndex = count;
    }
    // public Vector3 GetCurrPoint()
    // {
    //     return this.points[this.pointIndex - 1];
    // }
    /// <summary>
    /// 
    /// </summary>
    public void AddRole(Solider solider)
    {
        this.roles.Add(solider);
    }
    public void AddRoleData(SoliderData val)
    {
        this.roleDatas.Add(val);
    }
    /// <summary>
    /// 
    /// </summary>
    public void RemoveRole(Solider solider)
    {
        this.roles.Remove(solider);
        this.pointIndex--;
    }
    // public void RemoveRoles()
    // {
    //     this.roles.Clear();
    //     this.pointIndex = 0;
    // }

    /// <summary>
    /// 
    /// </summary>
    // public void OutPoint()
    // {
    //     this.pointIndex--;
    //     if (this.pointIndex == 0)
    //     {
    //         this.id = 0;
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public bool IsMy(Vector2Int XY)
    {
        if (this.XY.x == XY.x && this.XY.y == XY.y)
        {
            return true;
        }
        return false;
    }

    /// <summary>
    /// 
    /// </summary>
    public void SetCardRef(CardRef Ref)
    {
        this.cardRef = Ref;
        this.summonRef = null;

        this.isOpenCard = Ref != null;
        if (this.isOpenCard)
        {
            this.isUseCard = false;
            this.isActivated = false;
            // 注意：hasWatchedAd不重置，因为即使卡牌更换，如果之前看过广告，新卡牌也应该记住
            // 但如果需要重置，可以在这里设置 this.hasWatchedAd = false;
            this.SetIcon(Ref.icon);

        }
        else
        {
            this.SetIcon("");
        }
        // this.isEmpty = true;
    }
    /// <summary>
    /// 检查是否可以触发（战斗开始后是否能触发）
    /// 需要满足：1.有卡牌 2.地块上有士兵 3.如果是广告触发需要已激活
    /// </summary>
    public bool CanTrigger()
    {
        if (!this.HasCard())
        {
            return false;
        }
        // 战斗开始时需要地块上有士兵才能触发
        if (this.roles.Count == 0 || this.HasFinalStar)
        {
            return false;
        }
        ECardTriggerType triggerType = (ECardTriggerType)this.cardRef.triggerType;
        if (triggerType == ECardTriggerType.None)
        {
            return true;//无条件触发，有士兵就可以触发
        }
        else if (triggerType == ECardTriggerType.Ad)
        {
            return this.isActivated;//广告触发，需要已激活
        }
        return false;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetIcon(string icon, int portraitRoleType = 0)
    {
        this.cardIcon = icon;
        this.cardPortraitRoleType = portraitRoleType;
    }
    public void SetRef(SoliderRef Ref)
    {
        this.id = Ref.soliderType;
        this.maxNum = SoliderData.GetCellCapacity(Ref, this.camp);
        this.soliderRef = Ref;
    }

    /// <summary>
    /// 
    /// </summary>
    public void Copy(FightBgItemData itemData)
    {
        this.roles.Clear();
        this.roleDatas.Clear();
        this.roles.AddRange(itemData.roles);
        this.roleDatas.AddRange(itemData.roleDatas);
        this.id = itemData.id;
        // this.pointIndex = itemData.pointIndex;
        this.pointIndex = 0;
        this.maxNum = itemData.maxNum;
        this.soliderRef = itemData.soliderRef;

        foreach (var item in this.roles)
        {
            item.ItemData.SetBgItemData(this);
        }
    }
    public void CopyAndUseRole(FightBgItemData itemData)
    {
        this.Copy(itemData);
        // 如果地块有广告触发的卡牌，重置激活状态（因为角色是刚拖放过来的，需要重新激活）
        if (this.HasCard())
        {
            CardRef cardRef = this.cardRef;
            ECardTriggerType triggerType = (ECardTriggerType)cardRef.triggerType;
            if (triggerType == ECardTriggerType.Ad)
            {
                this.isActivated = false; // 重置为未激活，需要重新触发广告
            }
        }
        this.RefreshRolesLayout();
    }

    public void CopyAndReset(FightBgItemData itemData)
    {
        this.CopyAndUseRole(itemData);
        itemData.OnResetRole();
    }

    public bool IsUse(ERoleCamp camp)
    {
        return this.camp == camp;
    }

}
