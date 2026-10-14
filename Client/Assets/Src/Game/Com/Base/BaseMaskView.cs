using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 
/// 长工
/// 2022-08-22 20:59
/// </summary>
public class BaseMaskView : BaseView
{
    protected Image bg;
    protected bool isCloseSeaUI = true;
    public override void Init()
    {
        base.Init();

        this.AddMask();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void AddMask()
    {
        GameObject obj = new GameObject();
        obj.transform.SetParent(this.transform);
        obj.transform.SetSiblingIndex(0);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero;

        // RectTransform rect = this.GetComponent<RectTransform>();
        Vector3 sizeDelta = this.transform.GetComponent<RectTransform>().sizeDelta;
        rect.sizeDelta = new Vector2(sizeDelta.x, sizeDelta.y + 400);
        this.bg = obj.AddComponent<Image>();
        this.bg.color = new UnityEngine.Color(0, 0, 0, 0.7f);
        this.bg.name = "bg";
    }
    // public override void Show()
    // {
    //     // if (!this.isShow)
    //     // EventMgr.Dispatcher<bool>(GameEventType.ChangeSpaceUI, false);
    //     // SeaMgr.Instance.OnChangeViewUI(true);
    //     base.Show();
    //     SeaMgr.Instance.OnChangeViewUI(true);
    // }
    // public override void Show<T>(T obj)
    // {
    //     // if (!this.isShow)
    //     //     SeaMgr.Instance.OnChangeViewUI(true);
    //     //     EventMgr.Dispatcher<bool>(GameEventType.ChangeSpaceUI, false);
    //     base.Show(obj);
    //     SeaMgr.Instance.OnChangeViewUI(true);
    //     // EventMgr.Dispatcher<bool>(GameEventType.ChangeSpaceUI, false);
    // }
    protected override void ShowFun()
    {
        base.ShowFun();
        // if (isCloseSeaUI)
        //     SeaMgr.Instance.OnChangeViewUI(true);
    }
    public override void Hide()
    {
        base.Hide();
        // if (isCloseSeaUI)
        //     SeaMgr.Instance.OnChangeViewUI(false);
        // EventMgr.Dispatcher<bool>(GameEventType.ChangeSpaceUI, true);
    }
}