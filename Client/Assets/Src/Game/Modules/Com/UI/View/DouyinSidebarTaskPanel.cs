/// <summary>
/// 抖音侧边栏任务弹窗Panel
/// </summary>
public class DouyinSidebarTaskPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<DouyinSidebarTaskView>("Com/UI/DouyinSidebarTaskUI", GameUI.Instance.ui);
    }
}

