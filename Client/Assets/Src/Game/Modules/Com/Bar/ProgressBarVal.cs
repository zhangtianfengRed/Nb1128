using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 进度条
/// 长工
/// 2023-03-23 16:43
/// </summary>
public class ProgressBarVal : BaseUI
{
    private GameObject targetObj;
    //
    // private float livingTime;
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
        // this.callBack(this.targetObj);
        this.Dispose();

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitData(GameObject obj, Vector3 offset)
    {
        this.targetObj = obj;
        this.offset = offset;
        // this.callBack = callBack;
        // this.time = time;
        this.Show();
        // TimeManager.Instance.Once(time, this.Hide);
        // this.gameObject.SetActive(true);
        this.InitTxt("");
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + offset;
        this.bar = this.transform.Find("bar").GetComponent<Slider>();
        this.bar.value = 0;
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitTxt(string str)
    {
        Text txt = this.transform.Find("bar/txt").GetComponent<Text>();
        txt.text = str;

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
        if (!this.isShow)
        {
            return;
        }
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + this.offset;
        // this.livingTime += Time.deltaTime;
        // if (this.livingTime >= this.time)
        // {
        //     this.Hide();
        //     return;
        // }
        // float bl = this.livingTime / this.time;
        // this.bar.value = bl;
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetVal(float bl)
    {
        this.bar.value = bl;
        this.Update();
    }
    public static ProgressBarVal ShowView(GameObject obj, Vector3 offset)
    {
        // if (SpeakPrompt.ins == null)
        // {
        //     // PopupView.ins = new PopupView();
        //     string url = "Prefab/UI/Com/Prompt/Roll/SpeakPromptUI";
        //     SpeakPrompt.ins = UIMgr.Instance.ShowItem<SpeakPrompt>(url, GameUI.Instance.tip);
        // }
        // SpeakPrompt.ins.Show(data);
        string url = "Prefab/UI/Com/Bar/ProgressBarUI";
        ProgressBarVal ins = UIMgr.Instance.ShowItem<ProgressBarVal>(url, GameUI.Instance.sceneTip);
        ins.InitData(obj, offset);
        return ins;
    }
}