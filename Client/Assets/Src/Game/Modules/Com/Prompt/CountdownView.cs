using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 倒计时
/// 长工
/// 2024-10-08 17:53
/// </summary>
public class CountdownView : BaseUI
{
    // private GameObject targetObj;
    //
    private int currTime;
    private float livingTime;
    //
    private FunctionUtils.Handler callBack;

    /// <summary>
    /// 
    /// </summary>
    public void InitData(FunctionUtils.Handler callBack, int time)
    {
        // this.targetObj = obj;
        // this.offset = offset;
        this.callBack = callBack;
        this.currTime = 0;
        this.livingTime = time + 1;
        this.Show();
        // TimeManager.Instance.Once(time, this.Hide);
        // this.gameObject.SetActive(true);
        this.InitTxt((int)time);
        // this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + offset;

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitTxt(int num)
    {
        if (this.currTime == num) return;
        this.currTime = num;
        Image numImg = this.transform.Find("numImg").GetComponent<Image>();
        string path = "GUI/Number/Image/H-" + num;
        SpriteLoader.SetSpriteAsync(numImg, path);
    }
    void Update()
    {
        // if (!this.gameObject.activeSelf)
        // {
        //     return;
        // }
        // if (!this.targetObj)
        // {
        //     this.Hide();
        //     return;
        // }
        // if (!this.isShow)
        // {
        //     return;
        // }
        // this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + this.offset;
        this.livingTime -= Time.deltaTime;

        if (this.livingTime < 1)
        {
            this.callBack();
            this.Hide();
            return;
        }
        this.InitTxt((int)this.livingTime);
    }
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
        if (!this.isShow)
        {
            return;
        }
        // this.gameObject.SetActive(false);
        base.Hide();
        this.Dispose();
    }
    private static CountdownView ins;
    public static CountdownView ShowView(FunctionUtils.Handler callBack, int time)
    {
        if (CountdownView.ins == null)
        {
            // PopupView.ins = new PopupView();
            string url = "Prefab/UI/Com/Other/CountdownViewUI";
            CountdownView.ins = UIMgr.Instance.ShowItem<CountdownView>(url, GameUI.Instance.tip);
        }
        CountdownView.ins.InitData(callBack, time);
        // string url = "Prefab/UI/Com/Prompt/Roll/CountdownViewUI";
        // CountdownView ins = UIMgr.Instance.ShowItem<CountdownView>(url, GameUI.Instance.sceneTip);
        // ins.InitData(obj, str, time, offset);
        return ins;
    }
}