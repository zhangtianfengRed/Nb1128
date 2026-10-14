using UnityEngine;

/// <summary>
/// 新手引导：拖拽
/// 长工
/// 2025-05-23 16:14
/// </summary>
public class GuideTouchBallDragView : TouchBallDragView
{
    // tb_guide_ref 的 para1 在当前新手配置中为 0，不是兵卡 ID。
    private const int TutorialStarterCardId = 3007;

    // public override void Init()
    // {
    //     base.Init();

    // }
    // public override void Show()
    // {
    //     base.Show();

    // }
    // public override void Hide()
    // {
    //     base.Hide();


    // }
    // protected override void OnChangeIntegral()
    // {
    //     base.OnChangeIntegral();
    //     if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10003))
    //     {
    //         int needBuildVal = this.data.GetBuildPrice();
    //         bool flag = FightStatisticsMgr.Instance.HasIntegral(needBuildVal, false);
    //         if (flag)
    //         {
    //             GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10003, this.ui.transform.Find("btnBox/BuyBuildBtn").gameObject);
    //         }
    //     }
    // }

    protected override void OnChangeUseItem(Vector3 vector3)
    {


        // if (this.moveItemCanInMap)
        // {
        //     if (!GuideMgr.Instance.OnFinish(EGuideId.ID_10001))
        //     {
        //         if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10004))
        //         {
        //             if (this.selectItem)
        //             {
        //                 GuideMgr.Instance.OnFinish(EGuideId.ID_10004);
        //             }
        //             else
        //             {
        //                 return;
        //             }

        //         }
        //     }
        // }
        if (this.moveItemCanInMap)
        {
            GuideMgr.Instance.OnFinish(EGuideId.ID_10001);
        }
        // if (this.selectItem)
        // {
        //     GuideMgr.Instance.OnFinish(EGuideId.ID_10004);
        // }

        base.OnChangeUseItem(vector3);
    }
    protected override void OnRefreshItems()
    {
        if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10001))
        {
            // 教学首局沿用原流程：直接给玩家三组可拖动的小兵。
            // 不能复用普通局的三选一招募面板，否则会造成“没有兵就直接开战”。
            int starterId = GuideMgr.Instance.data.itemData.guideRef.para1;
            this.OnRefreshItems(new int[] { starterId, starterId, starterId });

            GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10001);
            return;
        }
        else if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10004))
        {
            int[] buildingIds = new int[]{GuideMgr.Instance.data.itemData.guideRef.para1,
           TouchBallMgr.Instance.GetRangeBuildingRef().id,TouchBallMgr.Instance.GetRangeBuildingRef().id };
            this.OnRefreshItems(buildingIds);
            GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10004);
            return;
        }
        else if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10005))
        {
            this.OnRefreshItems(new int[] { GuideMgr.Instance.data.itemData.guideRef.para1 });
            GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10005);
            return;
        }
        base.OnRefreshItems();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRefreshItems(int[] ids)
    {
        // The guide used to create an old card-style item here.  That creation
        // code was disabled while the normal battle switched to grid-shaped
        // drag items, leaving the tutorial with its prompt but no draggable UI.
        // Create the same item type as the normal battle, but only as many as
        // the current guide step requests.
        int length = ids == null || ids.Length == 0 ? 1 : ids.Length;
        for (int i = 0; i < length; i++)
        {
            var itemData = new TouchBallDragItemData();
            CardRef cardRef;
            try
            {
                int cardId = ids[i] > 0 ? ids[i] : TutorialStarterCardId;
                cardRef = TouchBallMgr.Instance.GetBuildingRef(cardId);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[GuideTouchBall] Missing tutorial soldier card. id={ids[i]}, error={e.Message}");
                continue;
            }

            // Binding a CardRef is essential: a grid type alone has no icon,
            // name or soldier data.  The card itself has no grid shape, so
            // retain the normal battle's random soldier shape.
            itemData.SetRef(cardRef);
            itemData.SetGridType(TouchBallMgr.Instance.GetGridItemDataType());
            itemData.id = this.items.Count + 1;

            string url = TouchBallEnum.GetHeroUrlByType(itemData.gridType);
            var item = UIMgr.Instance.AddPrefab<BaseTouchBallDragItem>(url, this.buildBox.gameObject);
            item.name = "guideBuild" + i;
            this.items[itemData.id] = item;
            item.SetItemData(itemData);
            item.RefreshVisual();
        }

        this.OnRefreshItemsPos();

    }
    public override void OnStartFight()
    {
        base.OnStartFight();


        // this.data.OnReset();
        // this.OnLockBeItems();
        // if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10001))
        // {
        //     this.OnRefreshBeItems(new int[] { GuideEnum.ID_10001_Index, GuideEnum.ID_10001_Index + FightDragEnum.GRID_WIDTH });
        //     this.OnRefreshItems(new HeroRef[]{
        //         HeroMgr.Instance.GetRefByLv(1004,1),
        //         HeroMgr.Instance.GetRefByLv(1004,1)
        //         // HeroMgr.Instance.GetRefByLv(1002,1)
        //     });
        //     GuideMgr.Instance.OnStartGuideById(EGuideId.ID_10001);

        // }
        // else
        // {
        //     this.OnRefreshBeItems();
        //     this.OnRefreshItems(false);
        // }

    }

}
