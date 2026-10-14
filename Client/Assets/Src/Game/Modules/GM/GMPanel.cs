/// <summary>
/// 
/// 长工
/// 2022-12-07 10:27
/// </summary>
public class GMPanel : BasePanel
{
    public override void Init()
    {
        if (!DingfengGMAccess.CanOpen) return;
        base.Init();
        this.InitView<GMView>("GM/GMUI", GameUI.Instance.tip);
        if (DingfengGMAccess.IsCurrentProduct && this.view)
        {
            // Above existing top/tip modals, without changing layering for other products.
            UnityEngine.Canvas overlay = this.view.gameObject.AddComponent<UnityEngine.Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 32759;
            this.view.gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        }

    }
    public override void Show()
    {
        if (!DingfengGMAccess.CanOpen) return;
        base.Show();

        // this.view.Show();
    }
    public override void Hide()
    {
        base.Hide();

    }
    public override void Show<T>(T value)
    {
        if (DingfengGMAccess.CanOpen) base.Show(value);
    }
    public override void Show<T, W>(T value, W other)
    {
        if (DingfengGMAccess.CanOpen) base.Show(value, other);
    }
}
