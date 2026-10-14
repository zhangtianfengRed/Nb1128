using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2025-05-01 19:55
/// </summary>
public class TouchBallMapView : BaseFightCenter
{
    //
    private Transform ui;
    // private Transform ballBox;
    // private Transform buildBox;
    private TouchBallData data;
    //
    private List<Vector3> points;
    //
    // private TouchBallObstacleView obstacleView;
    // private TouchBallCompressView compressView;

    public override void Init()
    {
        base.Init();

        this.data = TouchBallMgr.Instance.data;
        this.points = new List<Vector3>();
    }
    public override void Show()
    {
        base.Show();
        TouchBallMgr.Instance.AddBall += this.OnAddBall;
        TouchBallMgr.Instance.DragItemInMap += this.OnDragItemInBag;
        TouchBallMgr.Instance.ChangeBallSpeed += this.OnChangeBallSpeed;
        TouchBallMgr.Instance.BallGoHome += this.OnBallGoHome;
    }
    public override void Hide()
    {
        base.Hide();
        TouchBallMgr.Instance.AddBall -= this.OnAddBall;
        TouchBallMgr.Instance.DragItemInMap -= this.OnDragItemInBag;
        TouchBallMgr.Instance.ChangeBallSpeed -= this.OnChangeBallSpeed;
        TouchBallMgr.Instance.BallGoHome -= this.OnBallGoHome;

        this.RemoveBuilds();
        this.RemoveMap();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddBall(Vector3 from)
    {
        // string url = UIMgr.URL_UI + "Fight/Ball/Ball01";
        // TouchBallItem item = UIMgr.Instance.AddPrefab<TouchBallItem>(url, this.ballBox.gameObject);


        // Vector3 to = this.GetBallBornPoint();
        // TouchBallItemData itemData = new TouchBallItemData();
        // itemData.isCollisionBuild = TouchBallMgr.Instance.GetIsCollisionBuild((ELevelType)this.mapData.enemyData.levelRef.levelType);
        // item.Show(itemData);

        // this.data.ballItems.Add(item);

        // item.OnAppear(to, from);
    }
    /// <summary>
    /// 获取球出生点
    /// </summary>
    private Vector3 GetBallBornPoint()
    {
        Vector3 pos;
        List<Vector3> newPoints = new List<Vector3>();
        Collider2D collider;
        LayerMask layerMask1 = FightEnum.CompressMask;
        LayerMask layerMask2 = FightEnum.BuildingMask;

        foreach (var item in this.points)
        {
            collider = Physics2D.OverlapPoint(item, layerMask1);
            if (collider != null)
            {
                continue;
            }
            collider = Physics2D.OverlapPoint(item, layerMask2);
            if (collider != null)
            {
                continue;
            }
            newPoints.Add(item);
        }
        if (newPoints.Count == 0)
        {
            newPoints = this.points;
        }
        pos = newPoints[NumberUtils.GetRange(0, newPoints.Count)];
        return pos;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnBallGoHome(TouchBallItem item)
    {
        item.transform.position = this.points[NumberUtils.GetRange(0, this.points.Count)];
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnDragItemInBag(BaseTouchBallDragItem item)
    {
        // item.SetParent(this.buildBox, EDragItemState.Map);
        // item.ItemData.gridState = EDragItemState.Map;
        this.data.useItems.Add(item);

        SoundMgr.Instance.Play(SoundId.TouchBuildSuccess);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeBallSpeed(float val)
    {
        foreach (var item in this.data.ballItems)
        {
            item.itemData.OnChangeBallSpeed(val);
        }
    }
    private void initPoints()
    {
        this.points.Clear();

        Transform box = this.ui.Find("Points");
        int length = box.childCount;
        for (int i = 0; i < length; i++)
        {
            this.points.Add(box.GetChild(i).position);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    private void InitMap()
    {
        // string url = this.mapData.enemyData.levelRef.TouchBallLink;
        string url = UIMgr.URL_UI + "Fight/Card/FightCardUI";
        this.ui = UIMgr.Instance.AddPrefab(url, this.transform.Find("middle").gameObject).transform;
        this.ui.name = "Map";
        this.ui.SetAsFirstSibling();

        // this.ui = transform.Find("middle/Map");

        // this.ballBox = ui.Find("ballBox");
        // this.buildBox = ui.Find("buildBox");

        // this.obstacleView = this.ui.AddComponent<TouchBallObstacleView>();
        // this.obstacleView.Init();
        // this.obstacleView.Show();

        // this.windView = this.ui.AddComponent<TouchBallWindView>();
        // this.windView.Init();
        // this.windView.Show();

        // this.compressView = this.ui.AddComponent<TouchBallCompressView>();
        // this.compressView.Init();
        // this.compressView.Show();

        this.initPoints();
        // this.OnChangeBg();
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeBg()
    // {
    //     Transform box = this.ui.Find("bg/bg/shu");
    //     if (box == null)
    //     {
    //         return;
    //     }
    //     int length = box.childCount;
    //     string url = this.mapData.enemyData.levelRef.shuImg;
    //     for (int i = 0; i < length; i++)
    //     {
    //         box.GetChild(i).gameObject.GetComponent<Image>().sprite = ResMgr.Instance.GetAssetCache<Sprite>(url);
    //     }
    //     box = this.ui.Find("bg2/shu");
    //     if (box != null)
    //     {
    //         length = box.childCount;
    //         for (int i = 0; i < length; i++)
    //         {
    //             box.GetChild(i).gameObject.GetComponent<Image>().sprite = ResMgr.Instance.GetAssetCache<Sprite>(url);
    //         }
    //     }

    //     box = this.ui.Find("bg/bg/heng");
    //     length = box.childCount;
    //     url = this.mapData.enemyData.levelRef.hengImg;
    //     for (int i = 0; i < length; i++)
    //     {
    //         box.GetChild(i).gameObject.GetComponent<Image>().sprite = ResMgr.Instance.GetAssetCache<Sprite>(url);
    //     }
    //     box = this.ui.Find("bg2/heng");
    //     length = box.childCount;
    //     for (int i = 0; i < length; i++)
    //     {
    //         box.GetChild(i).gameObject.GetComponent<Image>().sprite = ResMgr.Instance.GetAssetCache<Sprite>(url);
    //     }

    // }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveMap()
    {
        // this.obstacleView.Hide();
        // this.obstacleView = null;
        // this.windView.Hide();
        // this.windView = null;
        // this.compressView.Hide();
        // this.compressView = null;
        // GameObject.Destroy(this.ui.gameObject);
        this.ui = null;
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveBalls()
    {
        foreach (var item in this.data.ballItems)
        {
            item.Hide();
        }
        this.data.ballItems.Clear();
    }
    private void RemoveBuilds()
    {
        Debug.Log("this.data.useItems=" + this.data.useItems.Count);
        foreach (var item in this.data.useItems)
        {
            item.Hide();
        }
        this.data.useItems.Clear();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        // this.InitMap();
        // this.obstacleView.OnStartFight();
        // this.windView.OnStartFight();
        // this.compressView.OnStartFight();
    }
    public override void OnEndFight()
    {
        base.OnEndFight();

        // this.obstacleView.OnEndFight();
        // this.windView.OnEndFight();
        // this.compressView.OnEndFight();

        this.RemoveBalls();

    }
}