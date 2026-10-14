using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-31 10:46
/// </summary>
public class MainViewRight : BaseMainView
{
    private GameObject bagBtnGo;

    public override void Init()
    {
        this.ui = this.transform.Find("right").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.right * 300;

        // 主界面不再显式露出 GM 按钮入口，只保留头像区域点击（如五连点）进入 GM。
        // 这里直接隐藏 GMBtn（即使 Debug/开发包也不展示），避免误触/审核风险。
        Transform gmBtnTf = this.ui.transform.Find("GMBtn");
        if (gmBtnTf != null)
        {
            Button btn = gmBtnTf.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveListener(PanelOpen.GM);
                btn.onClick.AddListener(PanelOpen.GM);
            }
            gmBtnTf.gameObject.SetActive(false);
        }

        Transform bagBtnTf = this.ui.transform.Find("BagBtn");
        if (bagBtnTf != null)
        {
            this.bagBtnGo = bagBtnTf.gameObject;
            Button bagBtn = bagBtnTf.GetComponent<Button>();
            if (bagBtn != null)
            {
                bagBtn.onClick.RemoveListener(PanelOpen.Bag);
                bagBtn.onClick.RemoveListener(PanelOpen.BagAsync);
                bagBtn.onClick.AddListener(PanelOpen.BagAsync);
            }
        }
    }

    /// <summary>
    /// 与 MainViewLeft 设置按钮一致：兵种页等场景下隐藏背包入口。
    /// </summary>
    public void HideBagButton()
    {
        if (this.bagBtnGo != null)
        {
            this.bagBtnGo.SetActive(false);
        }
    }

    public void ShowBagButton()
    {
        if (this.bagBtnGo != null)
        {
            this.bagBtnGo.SetActive(true);
        }
    }

    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
}