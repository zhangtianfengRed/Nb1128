using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 加载页
/// 长工
/// 2024-10-17 10:28
/// </summary>
public class LoadingView : BaseUI
{
    private Slider slider;
    private Text sliderText;
    private float currTime;
    private float interval;
    private UnityAction call;

    public override void Init()
    {
        base.Init();
        this.slider = this.transform.Find("Slider").GetComponent<Slider>();
        this.sliderText = this.transform.Find("Slider/txt").GetComponent<Text>();
    }
    public override void Show()
    {
        base.Show();
        this.gameObject.SetActive(true);
        this.transform.SetSiblingIndex(this.transform.parent.childCount);// 显示在最上一层

    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }
    /// <summary>
    /// 
    /// </summary>
    public void InitData(float time, UnityAction call)
    {
        this.interval = time;
        this.currTime = 0;
        this.call = call;
        // TimeManager.Instance.Once(time,this.Hide);
        this.Show();
    }
    /// <summary>
    /// 
    /// </summary>
    private void Update()
    {
        this.currTime += Time.deltaTime;
        int percent = (int)((this.currTime / this.interval) * 100);
        this.slider.value = percent;
        this.sliderText.text = percent + "%";
        if (this.currTime >= this.interval)
        {
            this.call();
            this.Hide();
        }
    }
    private static LoadingView ins;
    public static LoadingView ShowView(float time, UnityAction call = null)
    {
        if (LoadingView.ins == null)
        {
            // PopupView.ins = new PopupView();
            string url = "Prefab/UI/Com/Prompt/View/LoadingViewUI";
            LoadingView.ins = UIMgr.Instance.ShowItem<LoadingView>(url, GameUI.Instance.ui);
        }
        // SpeakPrompt.ins.Show(data);
        // if (str == "")
        // {
        //     return null;
        // }
        // string url = "Prefab/UI/Com/Prompt/Roll/ProfessorPromptUI";
        // ProfessorPrompt ins = UIMgr.Instance.ShowItem<ProfessorPrompt>(url, GameUI.Instance.sceneTip);
        ins.InitData(time, call);
        return ins;
    }


}