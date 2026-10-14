using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-12-07 10:30
/// </summary>
public class Guide10003 : BaseGuide
{
    //
    protected Transform arrowBox; //箭头
    protected Transform from; //
    protected Transform to; //
    //
    private FightBgItem bgItem;

    public override void OnFinish()
    {
        base.OnFinish();
    }
    public override void OnStart(GuideItemData itemData)
    {
        base.OnStart(itemData);
        // this.mainCamera = GameUI.Instance.mainCamera;
        this.arrowBox = this.transform.Find("arrowBox");
        this.arrowBox.gameObject.SetActive(true);
        this.transform.Find("box/arrow").gameObject.SetActive(false);

        // this.from = GameUI.Instance.sceneUI.GetComponentInChildren<RoleDragItem>().transform;
        // this.from = FightDragMgr.Instance.data.items[0].transform;
        // this.to = GameUI.Instance.sceneUI.GetComponentsInChildren<DamagedAreaCell>()[0].transform;
        // DamagedAreaCell[] cells = GameUI.Instance.sceneUI.GetComponentsInChildren<DamagedAreaCell>();
        // int maxBonus = 0;
        // DamagedAreaCell maxCell = null;
        // foreach (var item in cells)
        // {
        //     if(item.itemData.bonus > maxBonus){
        //         maxBonus = item.itemData.bonus;
        //         maxCell = item;
        //     }
        // }
        Vector2Int rolePos = GuideEnum.RolePoss[0];
        Vector2Int cardPos = GuideEnum.CardPoss[0];
        // int index = GuideEnum.ID_10001_Index;
        if (this.itemData.id == (int)EGuideId.ID_10004)
        {
            // index = GuideEnum.ID_10007_Index;
            // time = 0.2f;
            rolePos = GuideEnum.RolePoss[0];
            cardPos = GuideEnum.CardPoss[0];
        }
        else if (this.itemData.id == (int)EGuideId.ID_10003)
        {
            // index = GuideEnum.ID_10004_Index;
            rolePos = GuideEnum.RolePoss[GuideEnum.RolePoss.Length - 1];
            cardPos = GuideEnum.CardPoss[GuideEnum.CardPoss.Length - 1];
        }

        float time = 0.2F;
        FightBgItem bgRole = FightMgr.Instance.data.fightBgData.GetBgItemByXY(rolePos);
        FightBgItem bgCard = FightMgr.Instance.data.fightBgData.GetBgItemByXY(cardPos);

        // 新手的初始蓝兵由布阵流程生成，实际落点可能随初始化顺序变化。
        // 引导拖拽只放行 rolePos；若该格为空，就把现有的蓝兵小队搬到这里，
        // 让“箭头起点、可拖格、士兵显示位置”三者始终一致。
        if (bgRole != null && bgRole.itemData != null && (bgRole.itemData.roles == null || bgRole.itemData.roles.Count == 0))
        {
            FightBgItem sourceBg = null;
            foreach (FightBgItem item in FightMgr.Instance.data.fightBgData.itemsA)
            {
                if (item != null && item.itemData != null && item.itemData.roles != null && item.itemData.roles.Count > 0)
                {
                    sourceBg = item;
                    break;
                }
            }

            if (sourceBg != null && sourceBg != bgRole)
            {
                bgRole.itemData.CopyAndReset(sourceBg.itemData);
                Debug.Log($"[Guide10003] Moved tutorial squad to required drag source {rolePos}.");
            }
        }

        if (bgRole == null || bgCard == null)
        {
            Debug.LogError($"[Guide10003] Tutorial drag cells missing. source={rolePos}, target={cardPos}");
            return;
        }
        this.from = bgRole.transform;
        this.to = bgCard.transform;
        this.bgItem = bgCard;

        GuideEnum.rolePos = rolePos;
        GuideEnum.cardPos = cardPos;
        // this.to = FightDragMgr.Instance.data.bagItems[index].transform;
        TimeManager.Instance.Once(time, this.OnMove);
        this.OnEffect(true);
        // if (time != 0)
        // {
        //     TimeManager.Instance.Once(time, this.OnMove);
        // }
        // else
        // {
        //     this.OnMove();
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnMove()
    {
        Vector3 from = this.from.position;
        from.z = this.arrowBox.position.z;
        Vector3 to = this.to.position;
        to.z = this.arrowBox.position.z;

        this.arrowBox.position = from;
        TweenMgr.DOMove(this.arrowBox, this.arrowBox.position, to, 1).onComplete = this.OnMove;
        // this.arrowBox.DOMove(to.position, 1).onComplete = this.OnMove;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnEffect(bool flag)
    {
        FightBgItem bgItem = this.bgItem;
        bgItem.transform.Find("bg").gameObject.SetActive(!flag);
        bgItem.transform.Find("GuideBg").gameObject.SetActive(flag);
        SpriteRenderer sprite;
        sprite = bgItem.transform.Find("GuideBg").GetComponent<SpriteRenderer>();
        sprite.DOKill();
        if (flag)
        {
            bgItem.transform.Find("GuideBg").GetComponent<SpriteRenderer>().DOFade(0.3f, 0.5f)
                        .SetLoops(-1, LoopType.Yoyo)  // 无限循环，往返模式
            .SetEase(Ease.Linear);
            ;
            // bgItem.transform.Find("GuideBg").GetComponent<SpriteRenderer>().DOFade(1, 1);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnDestroy()
    // {
    //     this.arrowBox.DOKill();
    // }
    public override void Hide()
    {
        this.arrowBox.DOKill();
        this.arrowBox.gameObject.SetActive(false);
        this.OnEffect(false);
        base.Hide();
    }
}
