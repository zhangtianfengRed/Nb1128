using System;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2025-11-03 10:42
/// </summary>
public class TouchBallMoveItem : BaseRole
{
    public TouchBallDragItemData ItemData => itemData as TouchBallDragItemData;
    //
    private TouchBallDragItemData itemData;
    private RectTransform ui;
    private GameObject linkObj;
    private Vector3 initPos;
    private float initUISize;
    private float finalUISize;
    private float uiTotalDis;
    // private float uiTotalTime = 0.5f;

    public override void Init()
    {
        base.Init();
        this.ui = this.transform.Find("Box").GetComponent<RectTransform>();
        this.initUISize = this.ui.localScale.x;
        this.finalUISize = initUISize * 0.4f;
    }
    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);

    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
        this.OnRemoveLink();

    }
    /// <summary>
    /// 
    /// </summary>
    public void SetItemData(TouchBallDragItemData itemData)
    {
        this.itemData = itemData;

        this.Show();
        // this.InitData();
        this.InitLink();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        // this.RemoveUI();
        // string url = itemData.Ref.prefeb;
        // this.ui = UIMgr.Instance.AddPrefab(url, this.transform.Find("box").gameObject).GetComponent<RectTransform>();

        // this.uiSc = this.ui.localScale;
        // this.c2D = this.ui.gameObject.GetComponents<Collider2D>();
        // this.rectMask = this.ui.gameObject.GetComponentInChildren<RectMask2D>();
        // // this.ui = this.ui as RectTransform;
        // this.jobTf = this.ui.Find("box/jobMask") as RectTransform;
        // this.jobMaskImg = this.ui.Find("box/job/jobMask").GetComponent<Image>();
        // this.jobBox = this.ui.Find("box/job");
        // this.lvTxt = this.ui.Find("box/lv").GetComponent<TextMeshProUGUI>();
        // this.rb = this.ui.GetComponent<Rigidbody2D>();
        Transform box = this.ui;

        Image iconImg = box.Find("Icon").GetComponent<Image>();
        SpriteLoader.SetSpriteAsync(iconImg, itemData.Ref.icon);
        box.Find("nameTxt").GetComponent<TextMeshProUGUI>().text = itemData.Ref.name;
        box.Find("numTxt").GetComponent<TextMeshProUGUI>().text = "";
        this.OnChangeBg(this.itemData.Ref.quality);
        // this.OnChangeExp();

    }
    public void OnChangeBg(int quality)
    {
        quality--;
        Transform bg = this.ui.Find("bg");
        int length = bg.childCount;
        for (int i = 0; i < length; i++)
        {
            bg.GetChild(i).gameObject.SetActive(i == quality);
        }
        // Color color = Color.white;
        // if (state == ETouchBallBuildingState.Can)
        // {
        //     color = ColorUtils.GetColorByStr("#0CFF00");
        // }
        // else if (state == ETouchBallBuildingState.No)
        // {
        //     color = ColorUtils.GetColorByStr("#FF002A");
        // }
        // if (this.ui.Find("body/di"))
        // {
        //     bool flag = state != ETouchBallBuildingState.Default;
        //     this.ui.Find("body/di").gameObject.SetActive(flag);
        //     if (flag)
        //     {
        //         this.ui.Find("body/di").GetComponent<Image>().color = color;
        //     }
        // }
        // else
        // {
        //     Image[] imgs = this.ui.Find("body").GetComponentsInChildren<Image>();
        //     foreach (var item in imgs)
        //     {
        //         item.color = color;
        //     }
        // }
    }

    /// <summary>
    /// 
    /// </summary>
    private void InitLink()
    {
        this.OnRemoveLink();

        string url = itemData.Ref.link;


        this.linkObj = UIMgr.Instance.AddPrefab(url, FightMgr.Instance.data.enemyData.sceneContainer);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveLink()
    {
        if (this.linkObj != null)
        {
            GameObject.Destroy(this.linkObj);
            this.linkObj = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStart(Vector3 pos)
    {
        this.initPos = pos;
        this.uiTotalDis = FightMgr.Instance.data.fightBgData.dragPoint.y - pos.y;
        this.OnChangePos(pos);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangePos(Vector3 pos)
    {
        this.transform.position = pos;

        // 1. 将目标物体从世界坐标转换到透视相机的视口坐标
        // Vector3 viewportPos = GameUI.Instance.sceneUIcamera.WorldToViewportPoint(pos);

        // viewportPos.z = 10;
        // 2. 现在，将这个视口坐标转换到正交相机的世界坐标
        // Vector3 worldPosForOrthoCam = GameUI.Instance.mainCamera.ViewportToWorldPoint(viewportPos);
        // Ray ray = GameUI.Instance.mainCamera.ViewportPointToRay(viewportPos);
        // Vector3 worldPosForOrthoCam = ray.origin + ray.direction * 1;
        // worldPosForOrthoCam = this.ConvertWithRelativeDepth(GameUI.Instance.sceneUIcamera, GameUI.Instance.mainCamera, pos);
        // 3. 应用这个新位置到我们的调试物体上
        // if (debugOrthoObject != null)
        // {
        //     debugOrthoObject.position = worldPosForOrthoCam;
        // }
        // this.linkObj.transform.position = worldPosForOrthoCam;
        // pos.z = 0;
        // this.linkObj.transform.position = pos;

        this.OnChangeUISize(pos);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeUISize(Vector3 pos)
    {
        // Vector3 pos = FightMgr.Instance.data.fightBgData.dragPoint;
        float changeY = pos.y - this.initPos.y;
        if (changeY < 0) return;
        float bl = changeY / this.uiTotalDis;
        bool flag = bl >= 1;

        this.gameObject.SetActive(!flag);
        this.linkObj.SetActive(flag);
        if (!flag)
        {
            float size = (this.initUISize - (this.initUISize - this.finalUISize) * bl);
            // GameLog.Log("size=" + size);
            this.ui.localScale = Vector3.one * size;

        }
        else
        {
            pos.z = 0;
            this.linkObj.transform.position = pos;
        }
    }
    // Vector3 ConvertWithRelativeDepth(Camera orthographicCam, Camera perspectiveCam, Vector3 objectInOrthoViewPos)
    // {
    //     // 1. 获取物体在正交相机中的视口坐标
    //     Vector3 orthoViewportPos = orthographicCam.WorldToViewportPoint(objectInOrthoViewPos);

    //     // 2. 计算在正交相机中的相对深度（0-1范围）
    //     float normalizedDepth = Mathf.InverseLerp(
    //         orthographicCam.nearClipPlane,
    //         orthographicCam.farClipPlane,
    //         -objectInOrthoViewPos.z // 注意：在正交相机中，z可能是负值
    //     );

    //     // 3. 将这个深度映射到透视相机的范围内
    //     float depthInPerspective = Mathf.Lerp(
    //         perspectiveCam.nearClipPlane,
    //         perspectiveCam.farClipPlane,
    //         normalizedDepth
    //     );

    //     // 4. 使用映射后的深度
    //     Ray ray = perspectiveCam.ViewportPointToRay(orthoViewportPos);
    //     Vector3 worldPosInPerspective = ray.origin + ray.direction * depthInPerspective;
    //     return worldPosInPerspective;
    // }

}