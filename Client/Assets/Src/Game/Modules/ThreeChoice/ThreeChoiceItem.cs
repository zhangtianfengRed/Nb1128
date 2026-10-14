using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-09-27 10:07
/// </summary>
public class ThreeChoiceItem : BaseUI
{
    //
    public ThreeChoiceItemData itemData;
    private Vector2 size;
    private Vector2 localPos;
    private Image bgImg;
    private Color bgDefaultColor = Color.white;
    private Color bgSelectedColor = new Color(1f, 0.9f, 0.3f, 1f);

    public override void Init()
    {
        base.Init();

        Button btn;
        Transform bg = this.transform.Find("Box/bg");
        btn = bg.GetComponent<Button>();
        this.bgImg = bg.GetComponent<Image>();
        if (this.bgImg != null) this.bgDefaultColor = this.bgImg.color;
        // btn = this.transform.Find("buyBtn").GetComponentInChildren<Button>();
        btn.onClick.AddListener(this.OnBuy);
        // Stars
        // this.size = this.transform.Find("skillBox/icon").GetComponentInChildren<Image>().rectTransform.sizeDelta;
        // this.localPos = this.transform.Find("skillBox/icon").GetComponentInChildren<Image>().rectTransform.localPosition;


    }
    public override void Show<T>(T t)
    {
        this.itemData = t as ThreeChoiceItemData;
        base.Show(t);

        this.InitData();
        this.InitText();
        // this.OnShowStars();
        // this.OnChangeBg();
    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        // string url = this.itemData.targetRef.link;
        // GameObject obj = UIMgr.Instance.AddPrefab(url, this.transform.Find("box").gameObject);



    }
    /// <summary>
    /// 
    /// </summary>
    private void InitText()
    {

        Transform box = this.transform.Find("Box");
        TextMeshProUGUI txtPro;

        // HeroRef heroRef = this.itemData.targetRef as HeroRef;
        // SkillRef skillRef = SkillMgr.Instance.data.skillData.GetHeroColorSkill(heroRef.id);
        SkillRef skillRef = this.itemData.skillRef;

        txtPro = box.Find("nameTxt").GetComponent<TextMeshProUGUI>();
        txtPro.text = this.itemData.name;

        txtPro = box.Find("desTxt").GetComponent<TextMeshProUGUI>();
        // 兼容“招募”模式：即便 skillRef 为空也显示描述（由 itemData.des 决定）
        if (!string.IsNullOrEmpty(this.itemData.des))
            txtPro.text = this.itemData.des;
        else if (skillRef != null)
            txtPro.text = this.itemData.des;
        else
            txtPro.text = "";

        Image img;
        img = box.Find("IconBox/Bg/Icon").GetComponent<Image>();
        SpriteLoader.SetSpriteAsync(img, this.itemData.iconUrl);

        // img.rectTransform.sizeDelta = new Vector2(heroRef.iconX, heroRef.iconY);
        // img.rectTransform.localPosition = new Vector2(heroRef.iconPositionX, heroRef.iconPositionY);


        // txtPro = this.transform.Find("nameTxt").GetComponent<TextMeshProUGUI>();
        // txtPro.text = this.itemData.name;
        // if (this.itemData.price == 0)
        // {
        //     txtPro.text = "FREE";
        //     txtPro.color = Color.white;
        // }
        // else
        // {
        //     txtPro.text = NumberUtils.FormatNumber(this.itemData.price);
        //     if (FightStatisticsMgr.Instance.HasIntegral(this.itemData.price))
        //     {
        //         txtPro.color = Color.white;
        //     }
        //     else
        //     {
        //         txtPro.color = Color.red;
        //     }
        // }

        // txtPro = this.transform.Find("Text_Info").GetComponent<TextMeshProUGUI>();
        // txtPro.text = this.itemData.des;



        // Image img;
        // img = this.transform.Find("Box/Icon").GetComponentInChildren<Image>();
        // img.sprite = ResMgr.Instance.GetAssetCache<Sprite>(this.itemData.iconUrl);

        // BaseWeaponRef Ref = (this.itemData.targetRef as BaseWeaponRef);
        // img.rectTransform.sizeDelta = new Vector2(Ref.iconX, Ref.iconY);
        // img.rectTransform.localPosition = new Vector2(Ref.iconPositionX, Ref.iconPositionY);


        // bool isFree = this.itemData.price == 0;
        // Transform box = this.transform.Find("buyBtn/needBox");
        // box.gameObject.SetActive(!isFree);
        // box = this.transform.Find("buyBtn/free");
        // box.gameObject.SetActive(isFree);
    }

    public void SetSelected(bool selected)
    {
        if (this.bgImg == null) return;
        this.bgImg.color = selected ? bgSelectedColor : bgDefaultColor;
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeBg()
    // {
    //     Transform bg = this.transform.Find("bg");
    //     int length = bg.childCount;
    //     for (int i = 0; i < length; i++)
    //     {
    //         bg.GetChild(i).gameObject.SetActive(this.itemData.quality == (i + 1));
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnShowStars()
    // {
    //     Transform stars = this.transform.Find("Stars");
    //     SkillRef skillRef = this.itemData.targetRef as SkillRef;
    //     if (skillRef == null)
    //     {
    //         stars.gameObject.SetActive(false);
    //     }
    //     else
    //     {
    //         if (SkillMgr.Instance.GetSkillMaxLevel(skillRef) == 1)
    //         {
    //             stars.gameObject.SetActive(false);
    //             return;
    //         }
    //         stars.gameObject.SetActive(true);
    //         int length = stars.childCount;
    //         for (int i = 0; i < length; i++)
    //         {
    //             if (skillRef.level - 1 > i)
    //             {
    //                 stars.GetChild(i).GetComponent<Image>().color = Color.white;
    //             }
    //             else
    //             {
    //                 stars.GetChild(i).GetComponent<Image>().color = Color.black;
    //             }
    //         }
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public Transform GetIcon()
    {
        return this.transform.Find("skillBox");
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnBuy()
    {
        ThreeChoiceMgr.Instance.OnBuyItem(this);
    }
}