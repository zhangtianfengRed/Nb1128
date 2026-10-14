using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-06-28 10:36
/// </summary>
public class PopupMoneyView : BasePopupView
{
    //
    // private bool isButtonShow;
    //
    public override void Init()
    {
        base.Init();
    }
    public override void Show<T>(T t)
    {
        base.Show(t);

        // this.isButtonShow = false;
        // this.InitImg();
        // PlayerMgr.Instance.ChangeMoney += this.InitImg;
    }
    public override void Hide()
    {
        base.Hide();
        // PlayerMgr.Instance.ChangeMoney -= this.InitImg;

    }
    /// <summary>
    /// 
    /// </summary>
    protected override void InitText()
    {
        base.InitText();
        if (this.data.allHandler != null)
        {
            // 按钮下文本统一走 TMP（支持图文混排）；旧 Text 组件仍可兜底
            this.SetText("allBtn/txt", this.data.allStr);
        }
        else
        {
            this.SetText("okBtn/txt", this.data.okStr);
        }
        this.SetText("des2Txt", this.data.doc2);

        this.SetText("moneyBg/moneyTxt", NumberUtils.FormatNumber(this.data.money));
    }
    // 旧的“广告补足货币”逻辑已废弃：广告统一走 AdMgr，且这里的业务不再使用该弹窗分支
    /// <summary>
    /// 
    /// </summary>
    private void InitImg()
    {
        // Transform adIcon = this.transform.Find("okBtn/adIcon");
        // int val = PlayerMgr.Instance.vo.Money;
        // bool flag = val < this.data.money;
        // adIcon.gameObject.SetActive(flag);
        // if (flag && !this.isButtonShow)
        // {
        //     // 广告埋点请走各业务模块/AdMgr 统一处理
        //     this.isButtonShow = true;
        // }
    }
    public static PopupMoneyView ins;
    public static void ShowView(PopupData data)
    {
        if (PopupMoneyView.ins == null)
        {
            string url = "Prefab/UI/Com/Prompt/View/PopupMoneyUI";
            PopupMoneyView.ins = UIMgr.Instance.ShowItem<PopupMoneyView>(url, GameUI.Instance.tip);
        }
        PopupMoneyView.ins.Show(data);
    }
}