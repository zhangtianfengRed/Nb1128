using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 货币抬头
/// 长工
/// 2023-11-04 16:01
/// </summary>
public class MoneyHead : BaseUI
{
    //
    private TextMeshProUGUI goldTxt;
    private TextMeshProUGUI diamondTxt;
    private PlayerData data;
    private PlayerVO vo;
    // private Text goldTxt;

    public override void Init()
    {
        base.Init();

        Transform box = this.transform.Find("Box");
        this.goldTxt = box.Find("Gold").GetComponentInChildren<TextMeshProUGUI>();
        this.diamondTxt = box.Find("Diamond").GetComponentInChildren<TextMeshProUGUI>();

        this.data = PlayerMgr.Instance.data;
        this.vo = PlayerMgr.Instance.vo;
        // MainMgr.Instance.data.expPos = this.transform.Find("Charcter/exp").position;
        // MainMgr.Instance.data.moneyPos = this.goldTxt.transform.position;
        // this.vo.Diamond
    }
    public override void Show()
    {

        base.Show();

        // this.transform.SetParent(parent.transform);
        PlayerMgr.Instance.ChangeMoney += this.OnChangeMoney;
        // EquipMgr.Instance.ChangePlayerExp += this.OnChangePlayerExp;
        // EquipMgr.Instance.ChangePlayerLv += this.OnChangePlayerLv;

        this.OnChangeMoney();
        // this.OnChangePlayerExp();
        // this.OnChangePlayerLv(this.vo.Lv);
    }
    public override void Hide()
    {
        base.Hide();
        PlayerMgr.Instance.ChangeMoney -= this.OnChangeMoney;
        // EquipMgr.Instance.ChangePlayerExp -= this.OnChangePlayerExp;
        // EquipMgr.Instance.ChangePlayerLv -= this.OnChangePlayerLv;

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeMoney()
    {
        this.goldTxt.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Money);
        this.diamondTxt.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Diamond);
    }
    private void OnChangePlayerExp()
    {
        Text txt;

        // this.goldTxt.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Money);
        int val = this.vo.Exp;
        int max = this.data.currGradeRef.exp;
        txt = this.transform.Find("Charcter/exp").GetComponent<Text>();
        txt.text = val + "/" + max;
        Image image = this.transform.Find("Charcter/FillArea/Fill").GetComponent<Image>();
        image.fillAmount = (float)val / max;
    }
    private void OnChangePlayerLv(int lv)
    {
        this.transform.Find("Charcter/FrameIcon_l/level").GetComponent<Text>().text = lv.ToString();
    }

    //
    private static MoneyHead ins;

    /// <summary>
    /// 
    /// </summary>
    public static MoneyHead GetView(GameObject parent = null)
    {
        MoneyHead view = MoneyHead.ins;
        if (view == null)
        {
            string url = "Prefab/UI/Main/MoneyHeadUI";
            view = UIMgr.Instance.ShowItem<MoneyHead>(url, parent);
            MoneyHead.ins = view;
            view.Show();
        }
        else
        {
            view.transform.SetParent(parent.transform);
        }
        return view;
    }
}