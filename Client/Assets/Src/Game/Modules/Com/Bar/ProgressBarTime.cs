using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 进度条
/// 长工
/// 2023-03-23 16:43
/// </summary>
public class ProgressBarTime : BaseUI
{
    private GameObject targetObj;
    //
    private float time;
    private float livingTime;
    //
    private Vector3 offset;
    private Slider bar;
    //
    private FunctionUtils.Handler<GameObject> callBack;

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
        // if (!this.isShow)
        // {
        //     return;
        // }
        this.callBack(this.targetObj);
        base.Hide();
        this.Dispose();

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitData(GameObject obj, float time, Vector3 offset, FunctionUtils.Handler<GameObject> callBack)
    {
        this.targetObj = obj;
        this.offset = offset;
        this.callBack = callBack;
        this.time = time;
        this.Show();
        // TimeManager.Instance.Once(time, this.Hide);
        // this.gameObject.SetActive(true);
        this.InitTxt("");
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + offset;
        this.bar = this.transform.Find("bar").GetComponent<Slider>();
        this.bar.value = 0;

        TimeManager.Instance.FrameLoop(1, int.MaxValue, this.OnChangeBar);
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitTxt(string str)
    {
        Text txt = this.transform.Find("bar/txt").GetComponent<Text>();
        txt.text = str;

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeBar()
    {
        if (!this.isShow)
        {
            return;
        }
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + this.offset;
        this.livingTime += Time.deltaTime;
        if (this.livingTime >= this.time)
        {
            this.Hide();
            return;
        }
        float bl = this.livingTime / this.time;
        this.bar.value = bl;
    }
    // void Update()
    // {
    // }
    public static ProgressBarTime ShowView(GameObject obj, float time, Vector3 offset, FunctionUtils.Handler<GameObject> callBack)
    {
        // if (SpeakPrompt.ins == null)
        // {
        //     // PopupView.ins = new PopupView();
        //     string url = "Prefab/UI/Com/Prompt/Roll/SpeakPromptUI";
        //     SpeakPrompt.ins = UIMgr.Instance.ShowItem<SpeakPrompt>(url, GameUI.Instance.tip);
        // }
        // SpeakPrompt.ins.Show(data);
        string url = "Prefab/UI/Com/Bar/ProgressBarUI";
        ProgressBarTime ins = UIMgr.Instance.ShowItem<ProgressBarTime>(url, GameUI.Instance.sceneTip);
        ins.InitData(obj, time, offset, callBack);
        return ins;
    }
}