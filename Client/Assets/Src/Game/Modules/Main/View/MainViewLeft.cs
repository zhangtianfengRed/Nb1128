using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主界面左侧视图
/// 长工
/// 2025-01-XX
/// </summary>
public class MainViewLeft : BaseMainView
{
    private Button setUpBtn;
    private Button sidebarBtn;

    private static bool SIDEBAR_BUTTON_FORCE_HIDDEN => !DouyinSDKMgr.IsSidebarPlatformEnabled;

    public override void Init()
    {
        this.ui = this.transform.Find("left").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.left * 300;

        // 设置按钮（已迁移到left节点）
        this.setUpBtn = this.ui.transform.Find("SetUpBtn")?.GetComponent<Button>();
        if (this.setUpBtn == null)
        {
            // 兼容不同的命名方式
            this.setUpBtn = this.ui.transform.Find("setUpBtn")?.GetComponent<Button>();
        }
        if (this.setUpBtn != null)
        {
            this.setUpBtn.onClick.AddListener(this.ShowSetUp);
        }

        // 侧边栏按钮
        this.sidebarBtn = this.ui.transform.Find("SidebarBtn")?.GetComponent<Button>();
        if (this.sidebarBtn == null)
        {
            // 兼容不同的命名方式
            this.sidebarBtn = this.ui.transform.Find("sidebarBtn")?.GetComponent<Button>();
        }
        if (this.sidebarBtn == null)
        {
            // 尝试其他可能的命名
            this.sidebarBtn = this.ui.transform.Find("DouyinSidebarBtn")?.GetComponent<Button>();
        }

        // 非抖音构建强制隐藏，不能被主界面重新显示。
        if (SIDEBAR_BUTTON_FORCE_HIDDEN && this.sidebarBtn != null)
        {
            this.sidebarBtn.gameObject.SetActive(false);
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
    /// <summary>
    /// 显示设置界面
    /// </summary>
    private void ShowSetUp()
    {
        PanelOpen.SetUp();
    }
    /// <summary>
    /// 隐藏设置和侧边栏按钮
    /// </summary>
    public void HideButtons()
    {
        if (this.setUpBtn != null)
        {
            this.setUpBtn.gameObject.SetActive(false);
        }
        if (this.sidebarBtn != null)
        {
            this.sidebarBtn.gameObject.SetActive(false);
        }
    }
    /// <summary>
    /// 显示设置和侧边栏按钮
    /// </summary>
    public void ShowButtons()
    {
        if (this.setUpBtn != null)
        {
            this.setUpBtn.gameObject.SetActive(true);
        }
        if (this.sidebarBtn != null)
        {
            this.sidebarBtn.gameObject.SetActive(!SIDEBAR_BUTTON_FORCE_HIDDEN &&
                DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.ShouldShowSidebarButton());
        }
    }
}
