using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 文本图片
/// 长工
/// 2022-09-02 15:24
/// </summary>
public class TxtImage : BaseUI
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
        // Text txt = this.transform.GetComponentInChildren<Text>();
        // txt.text = "";
        // txt.DOKill();

        CanvasGroup CG = this.transform.GetComponent<CanvasGroup>();
        CG.alpha = 0;
        CG.DOKill();
        this.transform.DOKill();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt(string str)
    {
        Text txt = this.transform.GetComponentInChildren<Text>();
        // txt.text = "";
        // txt.DOText(str, 1f);
        txt.text = str;
    }
    /// <summary>
    /// 
    /// </summary>
    public void DOTweenAlpha(float delaytime = 0F, float t = 1)
    {
        // Text txt = this.transform.GetComponentInChildren<Text>();
        // txt.text = "";
        // txt.DOText(str, 1f);
        // txt.text = str;

        CanvasGroup CG = this.transform.GetComponent<CanvasGroup>();
        CG.alpha = 1;
        if (delaytime == 0)
        {
            CG.DOFade(0, t);
        }
        else
        {
            CG.DOFade(0, t).SetDelay(delaytime);
        }

        this.transform.localPosition = Vector3.zero;
        if (delaytime == 0)
        {
            this.transform.DOLocalMoveY(60, t);
        }
        else
        {
            this.transform.DOLocalMoveY(60, t).SetDelay(delaytime);
        }
    }
    public static GameObject ShowView(GameObject uiParent, string txt, float delaytime = 0F, float t = 1F)
    {
        GameObject itemUI = UIMgr.Instance.ShowItem(UIMgr.URL_UI + "Space/TxtImage", uiParent);
        TxtImage item = itemUI.AddComponent<TxtImage>();
        item.Init();
        item.InitTxt(txt);
        // item.DOTweenAlpha(delaytime, t);
        return itemUI;
    }
}