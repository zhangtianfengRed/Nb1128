using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-03-21 21:48
/// </summary>
public class FightBalanceItem : BaseUI
{
    //
    public BasePropListItemData itemData;
    private bool hasDefaultTextColor;
    private Color defaultTextColor;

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
    private void InitBox()
    {
        Transform box = this.transform;
        Image image;
        image = box.Find("icon").GetComponent<Image>();
        SpriteLoader.SetSpriteAsync(image, itemData.url);

        image.rectTransform.sizeDelta = new Vector2(this.itemData.Ref.iconX, this.itemData.Ref.iconY);
        image.rectTransform.localPosition = new Vector2(this.itemData.Ref.iconPositionX, this.itemData.Ref.iconPositionY);
        // image = box.Find("ragmentagment").GetComponent<Image>();
        // image.gameObject.SetActive(this.itemData.Ref.isFragment == 1);

        TextMeshProUGUI text;
        text = box.Find("Txt").GetComponent<TextMeshProUGUI>();
        // int itemNum = FightStatisticsMgr.Instance.GetDropItemNum(itemData.id);
        text.text = this.itemData.num.ToString();
        if (!this.hasDefaultTextColor)
        {
            this.defaultTextColor = text.color;
            this.hasDefaultTextColor = true;
        }

        text.color = this.itemData != null && this.itemData.Ref != null && this.itemData.Ref.id == (int)EPlayerResourseType.Score && this.itemData.num < 0
            ? Color.red
            : this.defaultTextColor;
    }
}
