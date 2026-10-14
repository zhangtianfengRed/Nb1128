using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 说话提示
/// 长工
/// 2023-03-10 11:04
/// </summary>
public class SpeakPrompt : BaseUI
{
    private GameObject targetObj;
    //
    private float time;
    private float livingTime;
    //
    private Vector3 offset;

    /// <summary>
    /// 
    /// </summary>
    public void InitData(GameObject obj, string str, float time, Vector3 offset)
    {
        this.targetObj = obj;
        this.offset = offset;
        this.Show();
        TimeManager.Instance.Once(time, this.Hide);
        // this.gameObject.SetActive(true);
        this.InitTxt(str);
        this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + offset;
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitTxt(string str)
    {
        Text txt = this.transform.Find("box/txt").GetComponent<Text>();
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
    // private static SpeakPrompt ins;
    public static SpeakPrompt ShowView(GameObject obj, string str, float time, Vector3 offset)
    {
        // if (SpeakPrompt.ins == null)
        // {
        //     // PopupView.ins = new PopupView();
        //     string url = "Prefab/UI/Com/Prompt/Roll/SpeakPromptUI";
        //     SpeakPrompt.ins = UIMgr.Instance.ShowItem<SpeakPrompt>(url, GameUI.Instance.tip);
        // }
        // SpeakPrompt.ins.Show(data);
        string url = "Prefab/UI/Com/Prompt/Roll/SpeakPromptUI";
        SpeakPrompt ins = UIMgr.Instance.ShowItem<SpeakPrompt>(url, GameUI.Instance.sceneTip);
        ins.InitData(obj, str, time, offset);
        return ins;
    }
}