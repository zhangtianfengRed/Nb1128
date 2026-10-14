/// <summary>
/// “添加到桌面”专用弹窗。外观复用侧边栏任务弹窗的副本，便于后续独立调整。
/// </summary>
public class DesktopShortcutTaskPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        this.InitView<DesktopShortcutTaskView>("Com/UI/DesktopShortcutTaskUI", GameUI.Instance.ui);
    }
}
