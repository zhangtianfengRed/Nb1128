using System.Threading.Tasks;
using DG.Tweening;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-11-07 23:25
/// </summary>
public class FightBgItem : BaseUI
{
    public FightBgItemData itemData;
    // public FightBgItemData ItemData => itemData;
    //
    // private FightBgItemDrag itemDrag;
    private SpriteRenderer icon;
    private Vector3 iconSize;
    //

    public override void Init()
    {
        base.Init();
        this.icon = this.transform.Find("icon").GetComponent<SpriteRenderer>();
        this.iconSize = this.icon.transform.localScale;

        // BoxCell01 预制体中的 bg2 默认是激活的。该节点的底图没有可用的
        // 格子素材，不能让它参与任何状态显示，否则会在局内形成浅白色块。
        this.OnChangeBgColor(ETouchBallTouchState.Default);
    }
    public override void Show()
    {
        base.Show();
    }
    public override void Hide()
    {
        base.Hide();
        this.OnChangeBgColor(ETouchBallTouchState.Default);
        this.OnHideItem();

    }

    /// <summary>
    /// 改变背景颜色
    /// 整合了触摸状态和触发状态的颜色显示
    /// 所有状态均使用已配置素材的 bg 节点；广告状态额外显示 ADTips 角标
    /// </summary>
    public void OnChangeBgColor(ETouchBallTouchState state)
    {
        Transform bg = this.transform.Find("bg");
        Transform bg2 = this.transform.Find("bg2");
        
        if (bg == null)
        {
            return;
        }
        
        // bg2 是旧预制体遗留的浅色占位底图。广告卡仍通过 ADTips 视频角标
        // 表达，背景统一使用已验证的 bg，避免多个广告格拼成白色色块。
        bg.gameObject.SetActive(true);
        if (bg2 != null)
        {
            bg2.gameObject.SetActive(false);
        }

        SpriteRenderer bgRenderer = bg.GetComponent<SpriteRenderer>();
        if (bgRenderer == null)
        {
            return;
        }

        Color color;
        switch (state)
        {
            case ETouchBallTouchState.Touch:
                color = Color.green;
                break;
            case ETouchBallTouchState.Active:
                color = Color.yellow;
                break;
            // AdUnlocked 不再使用 bg2；保留普通格底色和视频角标即可。
            case ETouchBallTouchState.AdUnlocked:
            case ETouchBallTouchState.Default:
            default:
                color = Color.white;
                break;
        }
        bgRenderer.color = color;
    }

    /// <summary>
    /// 更新buff可触发状态的颜色显示
    /// 根据地块状态决定显示的颜色：
    /// - 如果没有卡牌，显示默认颜色（白色，使用bg节点）
    /// - 如果卡牌已经被使用过，显示默认颜色（白色，使用bg节点）
    /// - 在战斗前，如果是广告地块且未解锁，保留普通格背景并显示广告角标
    /// - 如果可以触发（有士兵且满足触发条件），显示激活颜色（黄色，使用bg节点）
    /// - 否则显示默认颜色（白色，使用bg节点）
    /// </summary>
    public void UpdateTriggerStateColor()
    {
        // 如果没有卡牌，显示默认颜色
        if (!this.itemData.HasCard())
        {
            this.OnChangeBgColor(ETouchBallTouchState.Default);
            return;
        }
        
        // 如果卡牌已经被使用过，显示默认颜色
        if (this.itemData.isUseCard)
        {
            this.OnChangeBgColor(ETouchBallTouchState.Default);
            return;
        }
        
        // 检查是否是广告触发类型的卡牌
        ECardTriggerType triggerType = (ECardTriggerType)this.itemData.cardRef.triggerType;
        bool isAdCard = (triggerType == ECardTriggerType.Ad);
        
        // 如果是广告地块且未激活，显示广告状态；底图仍使用正常的 bg。
        // 注意：只有在未激活时才显示未解锁状态，如果已经看过广告（isActivated = true），即使移开士兵也不显示未解锁状态
        if (isAdCard && !this.itemData.isActivated)
        {
            this.OnChangeBgColor(ETouchBallTouchState.AdUnlocked);
            return;
        }
        
        // 检查战斗开始后是否能触发（需要地块上有士兵且满足触发条件）
        // 只有可触发时才显示激活颜色（黄色），其他所有情况都使用默认颜色（白色）
        if (this.itemData.CanTrigger())
        {
            this.OnChangeBgColor(ETouchBallTouchState.Active);
        }
        else
        {
            this.OnChangeBgColor(ETouchBallTouchState.Default);
        }
    }
    
    /// <summary>
    /// 更新ADTips节点的显示状态
    /// 根据地块是否是广告地块来显示或隐藏ADTips节点
    /// </summary>
    public void UpdateADTipsVisibility()
    {
        Transform adTips = this.transform.Find("ADTips");
        if (adTips == null)
        {
            return;
        }
        
        // 检查是否是广告地块
        bool isAdCard = false;
        if (this.itemData != null && this.itemData.HasCard() && this.itemData.cardRef != null)
        {
            ECardTriggerType triggerType = (ECardTriggerType)this.itemData.cardRef.triggerType;
            isAdCard = (triggerType == ECardTriggerType.Ad);
        }
        
        // 根据是否是广告地块来显示或隐藏ADTips节点
        adTips.gameObject.SetActive(isAdCard);
        TencentAdPlacementVisibility.BindWorld(adTips.gameObject, AdMgr.AdBizSlot.FightBuff,
            () => this.itemData != null && this.itemData.camp == ERoleCamp.A &&
                  this.itemData.HasCard() && !this.itemData.hasWatchedAd && !this.itemData.isActivated &&
                  !FightAdHelper.HasAdFreeTicket());
    }
    
    /// <summary>
    /// 隐藏ADTips节点（战斗开始后调用）
    /// </summary>
    public void HideADTips()
    {
        Transform adTips = this.transform.Find("ADTips");
        if (adTips != null)
        {
            adTips.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void InitItemDrag()
    {
        // this.itemDrag = this.gameObject.AddComponent<FightBgItemDrag>();
        // this.itemDrag.Init();
    }
    public void OnStartDrag()
    {
        // if (this.itemDrag)
        // {
        //     this.itemDrag.Show();
        // }
    }
    public void OnStopDrag()
    {
        // if (this.itemDrag)
        // {
        //     this.itemDrag.Hide();
        // }
        this.OnChangeBgColor(ETouchBallTouchState.Default);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnUseCard()
    {
        // if (!this.itemData.HasCard())
        // {
        //     return;
        // }
        // Debug.Log("使用 cardRef.id =" + this.itemData.cardRef.id + " X=" + this.itemData.XY.x + " Y=" + this.itemData.XY.y);
        this.itemData.isUseCard = true;
        SoliderMgr.Instance.OnUseCard(this.itemData);
        // this.itemData.SetCardRef(null);
        this.OnIconEffent();


    }
    /// <summary>
    /// 
    /// </summary>
    private void OnIconEffent()
    {
        float time = PlayerMgr.Instance.GetGlobalVal(1000015) / 1000f;
        float time2 = PlayerMgr.Instance.GetGlobalVal(1000016) / 1000f;

        Vector3 size = this.iconSize * 1.2f;
        Vector3 size2 = this.iconSize;
        this.icon.transform.DOScale(size, time);
        this.icon.transform.DOScale(size2, time2).SetDelay(time);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnShowItem()
    {
        // 每轮布阵都先由当前数据重新计算背景和广告角标；不要复用上一轮
        // prefab/异步图标回调遗留的视觉状态。
        this.UpdateADTipsVisibility();
        this.UpdateTriggerStateColor();

        if (this.itemData.HasCard())
        {
            this.LoadCardIconAsync(this.itemData.cardIcon);
        }
        else
        {
            this.icon.gameObject.SetActive(false);
        }
    }

    private async void LoadCardIconAsync(string cardIconKey)
    {
        if (string.IsNullOrEmpty(cardIconKey))
        {
            return;
        }

        this.icon.sprite = null;
        this.icon.enabled = false;

        Sprite sp = await SpriteLoader.LoadSpriteAsync(cardIconKey);
        if (this == null || this.itemData == null || !this.itemData.HasCard())
        {
            return;
        }

        this.icon.sprite = sp;
        this.icon.enabled = sp != null;
        this.icon.gameObject.SetActive(true);
        this.UpdateADTipsVisibility();
        this.UpdateTriggerStateColor();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnHideItem()
    {
        this.icon.transform.DOKill();
        this.icon.gameObject.SetActive(false);
        this.itemData.SetCardRef(null);
        this.icon.transform.localScale = this.iconSize;
        this.OnChangeBgColor(ETouchBallTouchState.Default);
    }
}
