using UnityEngine;
using UnityEngine.UI;

public class BaseView : BaseUI
{
    public PanelId panelId;

    public override void Init()
    {
        base.Init();

        this.setZise();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void setZise()
    {
        RectTransform rect = this.GetComponent<RectTransform>();
        if (rect)
        {
            // rect.localScale = new Vector3(1, 1, 1);
            // rect.sizeDelta = new Vector2(GameConfig.Instance.gameUIWidth, GameConfig.Instance.gameUIHeight);
            rect.localScale = Vector3.one;
            rect.localPosition = Vector3.zero; // 注意PosZ也要设置，否则有可能会不显示
            rect.sizeDelta = this.transform.parent.GetComponent<RectTransform>().sizeDelta;
            // rect.sizeDelta = UIMgr.Instance.canvas.transform.GetComponent<RectTransform>().sizeDelta;

        }
    }

    protected virtual void InitClose(string name = "closeBtn")
    {
        Transform t = this.transform.Find(name);
        if (t == null)
        {
            Debug.LogWarning($"[BaseView] InitClose: 找不到关闭按钮节点 '{name}'，已跳过绑定。view={this.name}");
            return;
        }
        Button close = t.GetComponent<Button>();
        if (close == null)
        {
            close = t.gameObject.AddComponent<Button>();
        }
        close.onClick.AddListener(this.OnClose);
    }

    protected virtual void OnClose()
    {
        PanelMgr.Instance.HidePanel(panelId);
    }
    protected override void ShowFun()
    {
        base.ShowFun();
        this.gameObject.SetActive(true);
        this.transform.SetSiblingIndex(this.transform.parent.childCount);// 显示在最上一层
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
    }
    public virtual GameObject GetParent()
    {
        return GameUI.Instance.ui;
    }
    protected virtual void OnChangeRed()
    {
    }
}
