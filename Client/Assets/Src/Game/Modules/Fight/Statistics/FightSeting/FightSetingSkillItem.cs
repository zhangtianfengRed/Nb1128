using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 战斗设置技能item
/// 长工
/// 2024-10-22 16:51
/// </summary>
public class FightSetingSkillItem : BaseUI
{
    //
    private SkillRef skillRef;

    public override void Init()
    {
        base.Init();

    }
    public override void Show<T>(T t)
    {
        this.skillRef = t as SkillRef;
        base.Show();

        this.gameObject.SetActive(true);
        this.OnShowStars(skillRef);
        this.InitText();
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }
    private void InitText()
    {
        TextMeshProUGUI txtPro;

        txtPro = this.transform.Find("skillBox/txt").GetComponentInChildren<TextMeshProUGUI>();
        txtPro.text = this.skillRef.name;

        Image img;
        img = this.transform.Find("skillBox/icon").GetComponentInChildren<Image>();
        SpriteLoader.SetSpriteAsync(img, this.skillRef.icon);
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnShowStars(SkillRef skillRef)
    {

        Transform stars = this.transform.Find("Stars");
        if (SkillMgr.Instance.GetSkillMaxLevel(skillRef) == 1)
        {
            stars.gameObject.SetActive(false);
            return;
        }
        stars.gameObject.SetActive(true);
        int length = stars.childCount;
        for (int i = 0; i < length; i++)
        {
            if (skillRef.level > i)
            {
                stars.GetChild(i).GetComponent<Image>().color = Color.white;
            }
            else
            {
                stars.GetChild(i).GetComponent<Image>().color = Color.black;
            }
        }
    }

}