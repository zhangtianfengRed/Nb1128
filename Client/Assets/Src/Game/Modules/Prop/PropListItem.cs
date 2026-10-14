using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-12-08 16:16
/// </summary>
public class PropListItem : BaseUI
{
    public BasePropListItemData itemData;
    //
    private GameObject heroObj;

    public override void Init()
    {
        base.Init();

    }
    public override void Show<T>(T t)
    {
        this.itemData = t as BasePropListItemData;
        base.Show(t);

        this.gameObject.SetActive(true);
        this.InitBox();
    }
    public override void Hide()
    {
        base.Hide();
        this.itemData = null;
        this.gameObject.SetActive(false);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveHero()
    {
        if (this.heroObj != null)
        {
            GameObject.Destroy(this.heroObj);
            this.heroObj = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitBox()
    {

        Transform box = this.transform;
        Image image;
        image = box.Find("icon").GetComponent<Image>();

        this.OnRemoveHero();
        Transform heroBox = box.Find("box");
        // if (itemData.heroRef == null)
        // {
        //     image.sprite = ResMgr.Instance.GetAssetCache<Sprite>(itemData.url);
        //     image.rectTransform.sizeDelta = new Vector2(this.itemData.Ref.iconX, this.itemData.Ref.iconY);
        //     image.rectTransform.localPosition = new Vector2(this.itemData.Ref.iconPositionX, this.itemData.Ref.iconPositionY);
        //     image.gameObject.SetActive(true);
        //     heroBox.gameObject.SetActive(false);
        // }
        // else
        // {
        //     image.gameObject.SetActive(false);
        //     heroBox.gameObject.SetActive(true);

        //     string url = this.itemData.heroRef.link;
        //     this.heroObj = UIMgr.Instance.AddPrefab(url, heroBox.gameObject);
        //     this.heroObj.transform.localPosition = new Vector2(this.itemData.heroRef.iconPositionX, this.itemData.heroRef.iconPositionY);
        //     this.heroObj.transform.Find("quality").gameObject.SetActive(false);
        // }

        image = box.Find("ragmentagment").GetComponent<Image>();
        image.gameObject.SetActive(this.itemData.Ref.isFragment == 1);

        TextMeshProUGUI text;
        text = box.Find("txt").GetComponent<TextMeshProUGUI>();
        // int itemNum = FightStatisticsMgr.Instance.GetDropItemNum(itemData.id);
        text.text = this.itemData.num.ToString();


    }

}