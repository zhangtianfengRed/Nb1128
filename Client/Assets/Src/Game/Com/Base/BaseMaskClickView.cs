using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-28 20:52
/// </summary>
public class BaseMaskClickView : BaseView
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
        string url = UIMgr.URL_UI + "Com/Other/MaskClickViewUI";
        GameObject obj = UIMgr.Instance.AddPrefab(url, this.gameObject);

        // GameObject obj = new GameObject();
        // obj.transform.SetParent(this.transform);
        obj.transform.SetSiblingIndex(0);
        // RectTransform rect = obj.AddComponent<RectTransform>();
        // rect.localScale = Vector3.one;
        // rect.localPosition = Vector3.zero;

        // RectTransform rect = this.GetComponent<RectTransform>();
        // Vector3 sizeDelta = this.transform.GetComponent<RectTransform>().sizeDelta;
        // rect.sizeDelta = new Vector2(sizeDelta.x, sizeDelta.y + 400);
        this.bg = obj.GetComponentInChildren<Image>();
        // this.bg.color = new UnityEngine.Color(0, 0, 0, 0.7f);
        // this.bg.name = "bg";
        obj.GetComponentInChildren<Button>().onClick.AddListener(this.OnClickBg);
    }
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
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnClickBg()
    {
        this.OnClose();
    }
}