using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 教授提示
/// 长工
/// 2023-05-23 20:21
/// </summary>
public class ProfessorPrompt : BaseUI
{
    // private GameObject targetObj;
    //
    private float time;
    // private float livingTime;
    //
    // private Vector3 offset;
    //
    // private float outX;

    public void InitData(string str, float time)
    {
        // this.targetObj = obj;
        // this.offset = offset;
        this.Show();
        // TimeManager.Instance.Once(time, this.Hide);
        // this.gameObject.SetActive(true);
        this.InitTxt(str);
        // this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position);
        Transform dialogBox = this.transform.Find("dialogBox");
        Vector3 pos = dialogBox.localPosition;
        float posX = pos.x;
        pos.x -= 350;
        dialogBox.localPosition = pos;
        dialogBox.DOLocalMoveX(posX, 1f);
        float outX = pos.x;
        dialogBox.DOLocalMoveX(outX, 1f).SetDelay(time).onComplete = this.Hide;
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt(string str)
    {
        Text txt = this.transform.Find("dialogBox/bg/decTxt").GetComponent<Text>();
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
        // if (!this.isShow)
        // {
        //     return;
        // }
        // this.transform.position = Vector3Utils.ScenesToUIPoint(this.targetObj.transform.position) + this.offset;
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
    public static ProfessorPrompt ShowView(string str, float time = 3)
    {
        // if (SpeakPrompt.ins == null)
        // {
        //     // PopupView.ins = new PopupView();
        //     string url = "Prefab/UI/Com/Prompt/Roll/SpeakPromptUI";
        //     SpeakPrompt.ins = UIMgr.Instance.ShowItem<SpeakPrompt>(url, GameUI.Instance.tip);
        // }
        // SpeakPrompt.ins.Show(data);
        if (str == "")
        {
            return null;
        }
        string url = "Prefab/UI/Com/Prompt/Roll/ProfessorPromptUI";
        ProfessorPrompt ins = UIMgr.Instance.ShowItem<ProfessorPrompt>(url, GameUI.Instance.sceneTip);
        ins.InitData(str, time);
        return ins;
    }
}