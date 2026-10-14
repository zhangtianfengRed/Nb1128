using UnityEngine;

/// <summary>
/// 商城桥接：继承 BaseUI，用于接入现有框架生命周期（Init/Show/Hide）
/// 实际业务逻辑由 MainShopView（MonoBehaviour）实现
/// </summary>
public class MainShopBridgeUI : BaseUI
{
    [SerializeField] private MainShopView shopView;

    public override void Init()
    {
        base.Init();
        if (this.shopView == null)
        {
            this.shopView = this.GetComponentInChildren<MainShopView>(true);
        }
        if (this.shopView != null)
        {
            this.shopView.InitView();
        }
    }

    public override void Show()
    {
        base.Show();
        if (this.shopView != null)
        {
            this.shopView.ShowView();
        }
        else
        {
            this.gameObject.SetActive(true);
        }
    }

    public override void Hide()
    {
        base.Hide();
        if (this.shopView != null)
        {
            this.shopView.HideView();
        }
        else
        {
            this.gameObject.SetActive(false);
        }
    }
}

