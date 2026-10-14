using DG.Tweening;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
/// <summary>
/// 黑幕
/// 长工
/// 2022-08-19 19:37
/// </summary>
public class BlackCurtainView : BaseUI
{
    //
    private Image bg;
    //
    private UnityAction callBack;

    // public BlackCurtainView()
    // {

    // }
    public override void Init()
    {
        base.Init();
        // this.panelId = PanelId.BlackCurtain;

        this.bg = this.transform.Find("bg").GetComponent<Image>();

    }
    public override void Show<T>(T t)
    {
        base.Show();
        // this.bg = this.transform


    }
    public override void Hide()
    {
        base.Hide();

        this.gameObject.SetActive(false);
        // PanelMgr.Instance.HidePanel(this.panelId);
        // this.bg.DOColor(new Color(0, 0, 0, 0F), 0.5f);
    }
    /// <summary>
    /// 
    /// </summary>
    public void ShowColor(bool flag, float time, float delaytime)
    {
        this.gameObject.SetActive(true);
        if (flag)
        {
            this.bg.color = new Color(0, 0, 0, 0F);
            this.bg.DOColor(new Color(0, 0, 0, 1F), time).SetDelay(delaytime);
        }
        else
        {
            this.bg.color = new Color(0, 0, 0, 1F);
            this.bg.DOColor(new Color(0, 0, 0, 0F), time).SetDelay(delaytime).OnComplete(() =>
            {
                this.Hide();
            });
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnInterlude(float showTime, float hideTime, UnityAction callBack, float delaytime = 0F)
    {
        this.gameObject.SetActive(true);
        this.bg.color = new Color(0, 0, 0, 0F);
        this.bg.DOColor(new Color(0, 0, 0, 1F), showTime);
        this.bg.DOColor(new Color(0, 0, 0, 0F), hideTime).SetDelay(delaytime + showTime).OnComplete(() =>
            {
                this.Hide();
                callBack?.Invoke();
            });
    }
    private static BlackCurtainView ins;
    // public static void ShowView(float t, float delaytime = 0F)
    // {
    //     BlackCurtainPanel panel = PanelMgr.Instance.ShowPanel<BlackCurtainPanel>(PanelId.BlackCurtain) as BlackCurtainPanel;
    //     BlackCurtainView view = panel.View as BlackCurtainView;
    //     view.ShowColor(true, t, delaytime);
    // }
    // public static void HideView(float t, float delaytime = 0F)
    // {
    //     BlackCurtainPanel panel = PanelMgr.Instance.ShowPanel<BlackCurtainPanel>(PanelId.BlackCurtain) as BlackCurtainPanel;
    //     BlackCurtainView view = panel.View as BlackCurtainView;
    //     view.ShowColor(false, t, delaytime);
    // }

    public static void ShowInterlude(float showTime, float hideTime, UnityAction callBack, float delaytime = 0F)
    {
        BlackCurtainView view = BlackCurtainView.GetView();
        view.OnInterlude(showTime, hideTime, callBack, delaytime);
    }
    public static void ShowView(float t, float delaytime = 0F)
    {
        BlackCurtainView view = BlackCurtainView.GetView();
        view.ShowColor(true, t, delaytime);
    }
    public static void HideView(float t, float delaytime = 0F)
    {
        BlackCurtainView view = BlackCurtainView.GetView();
        view.ShowColor(false, t, delaytime);
    }
    /// <summary>
    /// 
    /// </summary>
    private static BlackCurtainView GetView()
    {
        BlackCurtainView view = BlackCurtainView.ins;
        if (view == null)
        {
            string url = "Prefab/Com/Prompt/BlackCurtainUI";
            view = UIMgr.Instance.AddPrefab<BlackCurtainView>(url, GameUI.Instance.tip);
            BlackCurtainView.ins = view;
        }
        return view;
    }

}