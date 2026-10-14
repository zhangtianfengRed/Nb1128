using TMPro;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 活物血条
/// 长工
/// 2023-08-18 12:46
/// </summary>
public class BaseLifeBar : BaseUI
{
    private Image bar;
    private Slider slider;
    // 血量数字复用预制体里默认隐藏的 nameTxt 节点，仅在 BaseHome 开启时懒解析。
    private TextMeshProUGUI hpValueText;
    private bool showHpValueText;
    // 最近一次 SetHp 的血量缓存；SetHpValueTextVisible 开启时 SetHp 可能已执行过，用它立即补写文本。
    private float lastCurrHp;

    public override void Init()
    {
        base.Init();
        this.slider = this.gameObject.GetComponent<Slider>();
        if (this.slider == null)
            this.bar = this.transform.Find("bar").GetComponent<Image>();
    }
    // public override void Show()
    // {
    //     base.Show();

    // }
    // public override void Hide()
    // {
    //     base.Hide();

    // }

    void Start()
    {
        // this.bar = this.transform.Find("bar").GetComponent<Image>();

    }

    /// <summary>
    /// 
    /// </summary>
    public void SetHp(float currHP, float maxHP)
    {
        this.lastCurrHp = currHP;
        float bl = currHP / maxHP;
        if (this.slider == null)
        {
            this.bar.fillAmount = bl;
        }
        else
        {
            this.slider.value = bl;
        }
        if (this.showHpValueText)
        {
            if (this.hpValueText == null)
            {
                this.hpValueText = this.FindHpValueText();
            }
            if (this.hpValueText != null)
            {
                this.WriteHpValueText();
            }
        }
    }
    /// <summary>
    ///
    /// </summary>
    public void SetHpValueTextVisible(bool visible)
    {
        this.showHpValueText = visible;
        if (this.hpValueText == null)
        {
            this.hpValueText = this.FindHpValueText();
        }
        if (this.hpValueText != null)
        {
            this.hpValueText.gameObject.SetActive(visible);
            if (visible)
            {
                this.WriteHpValueText();
            }
        }
    }
    // 血量数字统一按最近缓存血量写，覆盖 SetHp 先于 SetHpValueTextVisible 执行的首次 Show / 血条重建路径。
    // 基地血量数字只显示当前血量（血条左侧展示，不再拼 max）。
    private void WriteHpValueText()
    {
        this.hpValueText.text = NumberUtils.FormatNumber(Mathf.FloorToInt(this.lastCurrHp));
    }
    // nameTxt 节点缺失（如其他血条预制体）时保持 null，不报错。
    private TextMeshProUGUI FindHpValueText()
    {
        Transform txtNode = this.transform.Find("nameTxt");
        if (txtNode == null)
        {
            return null;
        }
        return txtNode.GetComponent<TextMeshProUGUI>();
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetName(string name)
    {
        this.transform.Find("nameTxt").GetComponent<TextMeshProUGUI>().text = name;
    }
}