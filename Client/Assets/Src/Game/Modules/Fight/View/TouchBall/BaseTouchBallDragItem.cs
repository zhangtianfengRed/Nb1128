using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 触摸球拖拽物品基类
/// 长工
/// 2025-05-01 16:05
/// </summary>
public class BaseTouchBallDragItem : BaseRole, IPointerDownHandler
{
    public TouchBallDragItemData ItemData => itemData as TouchBallDragItemData;
    //
    private TouchBallDragItemData itemData;
    //
    private Vector2 initPos;
    public Collider2D[] c2D;
    // private Transform pa;
    //
    private RectMask2D rectMask;
    //
    // private RectTransform jobTf;
    // private Image jobMaskImg;
    // private Transform jobBox;
    // private Rigidbody2D rb;
    private RectTransform ui;
    // private Vector3 uiSc;
    //
    // private TextMeshProUGUI lvTxt;

    public override void Init()
    {
        base.Init();
        this.ui = this.transform.GetComponent<RectTransform>();
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
        // this.ui.DOKill();
        StopAllCoroutines();
        this.Dispose();
    }
    public virtual void OnPointerDown(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();

        Debug.Log("OnPointerDown");
        // if (this.itemData.gridState == EHeroGridState.Stone)
        // {
        //     return;
        // }
        // if (FightMgr.Instance.data.isStart) return;
        TouchBallMgr.Instance.OnPointerDown(this);
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetItemData(TouchBallDragItemData itemData)
    {
        this.itemData = itemData;

        // this.InitData();
    }

    /// <summary>
    /// Guide items are created from a configured CardRef after the prefab has
    /// been instantiated.  Refresh the visible icon/name only after that ref
    /// has been bound; the normal random grid placeholders intentionally have
    /// no CardRef at creation time.
    /// </summary>
    public void RefreshVisual()
    {
        if (this.itemData == null || this.itemData.Ref == null)
        {
            Debug.LogError("[TouchBallDragItem] Cannot refresh guide item: CardRef is missing.");
            return;
        }
        this.InitData();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        this.RemoveUI();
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

        this.OnChangeBg(this.itemData.Ref.quality);
        // this.OnChangeExp();
        this.OnChangeNum();
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveUI()
    {
        // if (this.ui == null)
        // {
        //     return;
        // }
        // GameObject.Destroy(this.ui.gameObject);
        // this.ui = null;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddExp()
    {
        // if (this.itemData.touchTime + this.itemData.touchInterval > Time.time)
        // {
        //     return;
        // }
        // this.itemData.touchTime = Time.time;
        SoundMgr.Instance.Play(SoundId.TouchBall);
        FunctionUtils.Vibrate();
        // this.itemData.OnAddExp();

        string url;
        int val = this.itemData.exp;
        // if (this.itemData.Ref.type == (int)EDragItemType.Hero)
        // {
        //     HeroMgr.Instance.OnChangeExp(val);
        //     url = UIMgr.URL_UI + "Fight/Float/BuildingFloatText_Zuanshi";
        // }
        // else
        {
            FightUIMgr.Instance.OnChangeExp(val);
            // url = UIMgr.URL_UI + "Com/Tips/FloatText";
            url = UIMgr.URL_UI + "Fight/Float/BuildingFloatText";
        }
        string str = string.Format("+{0}", val);
        FloatingText2D.ShowView(url, str, this.transform.position, GameUI.Instance.sceneTip);
        // if (this.itemData.touchNum <= 0)
        // {
        //     this.itemData.touchNum = this.itemData.touchMax;
        //     Debug.Log("经验满了");
        //     // SoliderMgr.Instance.OnAddSolider(this.itemData.Ref.heroType, this.itemData.Ref.quality, Vector3Utils.UIToScenesPoint(this.transform.position));
        //     // SoliderMgr.Instance.OnAddSolider(this.itemData.Ref.heroType, this.itemData.Ref.quality, this.transform.position);
        //     // SoundMgr.Instance.Play(SoundId.AddSolider);

        //     // TouchBallMgr.Instance.
        // }
        // this.OnChangeExp();
        // this.OnChangeSize();
        // StopCoroutine(this.OnChangeSize());
        // StartCoroutine(this.OnChangeSize());
    }
    /// <summary>
    /// 
    /// </summary>
    // IEnumerator OnChangeSize()
    // {
    //     this.jobBox.localScale = Vector3.one * 1.3f;
    //     yield return new WaitForEndOfFrame();
    //     yield return new WaitForEndOfFrame();
    //     this.jobBox.localScale = Vector3.one;
    // }

    // public void SetParent(Transform p)
    // {
    //     this.transform.SetParent(p);
    // }
    // public void SetParent(Transform p, EDragItemState state)
    // {
    //     this.transform.SetParent(p);
    //     this.itemData.gridState = state;

    //     // if (state == EDragItemState.Map)
    //     // {
    //     //     this.itemData.touchNum = this.itemData.touchMax;

    //     // }
    //     // else
    //     // {
    //     //     this.itemData.touchNum = 0;
    //     // }
    //     this.OnChangeLayer();
    // }

    /// <summary>
    /// 
    /// </summary>
    public void SetPos(Vector2 vector2)
    {
        this.initPos = vector2;
        this.OnHoming();
        this.OnChangeLayer();
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnHoming()
    {
        // return this.transform.Find("bg/icon").position;
        // return this.transform.position;
        this.transform.localPosition = this.initPos;


    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeLayer()
    {
        if (this.itemData.gridState == EDragItemState.Map)
        {
            // FunctionUtils.SetLayerContainsChildren(this.ui, FightEnum.Building);
            // this.rb.simulated = true;
            // rb.bodyType = this.itemData.bodyType;
            // if (this.itemData.isOpenRb)
            // {
            //     rb.bodyType = RigidbodyType2D.Dynamic;

            // }
            // else
            // {
            //     rb.bodyType = RigidbodyType2D.Static;  // 完全静态
            // }
        }
        else
        {
            // FunctionUtils.SetLayerContainsChildren(this.ui, FightEnum.Building2);
            // this.rb.simulated = false;
            // rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }
    // public virtual bool OnUpQuality()//升阶
    // {
    //     this.AddEffect("Effect/Merge");
    //     this.itemData.SetRef(TouchBallMgr.Instance.GetNextBuildingRefByQuality(this.itemData.Ref));

    //     this.InitData();
    //     this.OnChangeLayer();
    //     this.OnChangeExp();

    //     return false;
    // }
    // public virtual bool OnUp(int exp)//升阶
    // {
    //     this.AddEffect("Effect/Merge");
    //     this.itemData.OnAddExp(exp);
    //     // this.itemData.SetRef(TouchBallMgr.Instance.GetNextBuildingRefByQuality(this.itemData.Ref));

    //     // this.InitData();
    //     this.OnChangeLayer();
    //     this.OnChangeExp();
    //     SoundMgr.Instance.Play(SoundId.TouchBuildUpSuccess);

    //     return false;
    // }

    /// <summary>
    /// 
    /// </summary>
    private void AddEffect(string url)
    {
        // UIMgr.Instance.AddPrefab(url, this.ui.gameObject);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnDrag()
    {
        // this.ui.localScale = this.uiSc;
        // this.ui.DOKill();
        // this.ui.transform.localPosition = Vector3.zero;
        // this.initPos = this.transform.localPosition;
        // this.transform.SetAsLastSibling();
        // FunctionUtils.SetLayerContainsChildren(this.ui, FightEnum.Building2);
        // rb.bodyType = RigidbodyType2D.Kinematic;
        // this.gameObject.SetActive(false);
    }
    public void OnDown()
    {
        // this.OnChangeBg(ETouchBallBuildingState.Default);
        // this.gameObject.SetActive(true);
        this.OnChangeNum();
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnChangeExp()
    {
        // Vector4 padding = this.rectMask.padding;
        // padding.y = this.jobTf.rect.size.y * ((float)this.itemData.touchNum / this.itemData.touchMax);
        // this.rectMask.padding = padding;

        // this.jobMaskImg.fillAmount = (float)(this.itemData.touchMax - this.itemData.touchNum) / this.itemData.touchMax;

        // this.lvTxt.text = this.itemData.exp.ToString();
    }
    /// <summary>
    /// 
    /// </summary>
    public bool isUpQuality(CardRef buildingRef)
    {
        if (this.itemData.Ref.type != buildingRef.type)
        {
            return false;
        }
        if (this.itemData.Ref.gridType != buildingRef.gridType)
        {
            return false;
        }
        return true;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeNum()
    {
        // this.ui.Find("numTxt").GetComponent<TextMeshProUGUI>().text = itemData.cardItemData.num.ToString();
    }

    public void OnChangeBgColor(ETouchBallTouchState state)
    {
        Transform bg = this.ui.Find("bg");
        bg.gameObject.SetActive(state != 0);
        Color color = Color.white;
        switch (state)
        {
            case ETouchBallTouchState.Touch:
                color = Color.green;
                break;
            // case 2:
            //     color = Color.red;
            //     break;
        }
        int length = bg.childCount;
        for (int i = 0; i < length; i++)
        {
            bg.GetComponent<Image>().color = color;
        }
    }

    /// <summary>
    /// 
    /// </summary>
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
    public void DOShake()
    {
        // this.ui.Find("body").DOKill();
        // this.ui.Find("body").DOShakeRotation(0.5F, 20, 10, 30);

        // Vector3 sc = this.uiSc;
        // float time = 0.2f;
        // this.ui.DOScale(this.uiSc * 1.1f, time);
        // this.ui.DOScale(this.uiSc, time).SetDelay(time);
    }
    /// <summary>
    /// 
    /// </summary>
    public void AddForce(Vector2 pow)
    {
        // Vector2 pow = (b - a).normalized;
        // this.rb.AddForce(pow);
        // rb.bodyType = RigidbodyType2D.Dynamic;

        // 施加力
        // rb.AddForce(pow, ForceMode2D.Impulse);

        // 延迟改回Kinematic（使用协程）
        // StartCoroutine(SetBackToKinematic());
    }

    IEnumerator SetBackToKinematic()
    {
        yield return new WaitForFixedUpdate();
        // rb.bodyType = RigidbodyType2D.Kinematic;
    }


    /// <summary>
    /// 
    /// </summary>
    public int GetW()
    {
        // return (int)this.ui.rect.width;
        return TouchBallEnum.GetIconWidth(this.itemData.gridType);

    }
}
