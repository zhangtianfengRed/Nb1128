using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-12-03 17:26
/// </summary>
public class Guide10001 : BaseGuide
{
    //
    protected Transform arrowBox; //箭头
    protected Transform from; //
    protected Transform to; //
    public override void OnFinish()
    {
        base.OnFinish();
    }
    public override void OnStart(GuideItemData itemData)
    {
        base.OnStart(itemData);
        // this.mainCamera = GameUI.Instance.mainCamera;
        // this.arrowBox = this.transform.Find("arrowBox");
        // this.arrowBox.gameObject.SetActive(true);
        Transform box = this.transform.Find("box");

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
        // Vector2Int rolePos = GuideEnum.RolePoss[0];
        // Vector2Int cardPos = GuideEnum.CardPoss[0];
        // // int index = GuideEnum.ID_10001_Index;
        BaseHome home;
        Vector3 pos;

        if (this.itemData.id == (int)EGuideId.ID_10001)
        {
            home = FightMgr.Instance.data.homeA;
            pos = home.transform.position;
            pos.z = box.position.z;
            pos.y += 2f;
            box.position = pos;

        }
        else if (this.itemData.id == (int)EGuideId.ID_10002)
        {
            box.Find("arrow1").gameObject.SetActive(true);
            box.Find("arrow").gameObject.SetActive(false);
            home = FightMgr.Instance.data.homeB;
            pos = home.transform.position;
            pos.z = box.position.z;
            pos.y -= 2f;
            box.position = pos;
        }
        // float time = 0.2F;
        // FightBgItem bgRole = FightMgr.Instance.data.fightBgData.GetBgItemByXY(rolePos);
        // FightBgItem bgCard = FightMgr.Instance.data.fightBgData.GetBgItemByXY(cardPos);
        // this.from = bgRole.transform;
        // this.to = bgCard.transform;
        // this.to = FightDragMgr.Instance.data.bagItems[index].transform;
        // TimeManager.Instance.Once(time, this.OnMove);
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
    // private void OnDestroy()
    // {
    //     this.arrowBox.DOKill();
    // }
    public override void Hide()
    {
        Transform box = this.transform.Find("box");
        box.Find("arrow1").gameObject.SetActive(false);
        box.Find("arrow").gameObject.SetActive(true);

        // this.arrowBox.DOKill();
        // this.arrowBox.gameObject.SetActive(false);
        base.Hide();
    }

}