using TMPro;

/// <summary>
/// 桌面快捷方式专用视图；与侧边栏弹窗使用相同布局，但标题和面板标识独立。
/// </summary>
public class DesktopShortcutTaskView : DouyinSidebarTaskView
{
    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.DesktopShortcutTask;
    }

    public override void Show()
    {
        base.Show();
        var title = transform.Find("titlebar/Text (TMP)")?.GetComponent<TextMeshProUGUI>();
        if (title != null) title.text = "添加到桌面";
    }
}
