using DG.Tweening;
using UnityEngine.UI;
/// <summary>
/// 新手文本弹窗
/// 长工
/// 2022-09-05 20:44
/// </summary>
public class GuideTxtView : BaseGuideItem
{
    //

    // public override void Init()
    // {
    //     base.Init();

    // }
    // public override void Show<T>(T t)
    // {
    //     base.Show(t);
    //     this.InitTxt();
    // }
    // public override void Hide()
    // {
    //     base.Hide();

    // }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt()
    {
        Text txt = this.transform.Find("txt").GetComponent<Text>();
        txt.text = "";
        // txt.DOText(this.Ref.para, 6f).OnComplete(() =>
        // {
        //     this.OnClose();
        // });
    }
}