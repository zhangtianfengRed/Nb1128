using UnityEngine;

/// <summary>
/// 商城Tab（挂在 MainViewMiddle 下，行为对齐 MainLevelView/MainSoliderView）
/// 真实业务逻辑由 MainShopView(MonoBehaviour) 实现
/// </summary>
public class MainShopTabView : BaseMainTabView
{
    [SerializeField] private MainShopView shopView;

    public override void Init()
    {
        base.Init();

        // 让自身在 middle 下全屏铺满
        RectTransform rt = this.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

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
    }

    public override void Hide()
    {
        if (this.shopView != null)
        {
            this.shopView.HideView();
        }
        base.Hide();
    }
}

