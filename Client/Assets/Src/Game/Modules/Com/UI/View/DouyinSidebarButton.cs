using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 抖音侧边栏按钮组件
/// 如果活动已经完成则不显示按钮
/// </summary>
public class DouyinSidebarButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private GameObject redDot;

    private void Awake()
    {
        if (button == null)
            button = GetComponent<Button>();

        // Red 是 MainUI 中挂在侧边栏按钮下的红点节点；保留序列化引用，
        // 同时兼容旧 Prefab 尚未绑定引用的情况。
        if (redDot == null)
            redDot = transform.Find("Red")?.gameObject;
    }

    private void OnEnable()
    {
        if (!DouyinSDKMgr.IsSidebarPlatformEnabled)
        {
            gameObject.SetActive(false);
            return;
        }

        UpdateButtonVisibility();
        if (!gameObject.activeInHierarchy) return;

        if (button != null)
        {
            button.onClick.RemoveListener(OnButtonClick);
            button.onClick.AddListener(OnButtonClick);
        }

        // 监听奖励领取，用于自动隐藏按钮
        DouyinSDKMgr.Instance.OnTaskRewardReceived -= OnTaskRewardReceived;
        DouyinSDKMgr.Instance.OnTaskRewardReceived += OnTaskRewardReceived;
        DouyinSDKMgr.Instance.OnSidebarRedDotDismissed -= RefreshRedDot;
        DouyinSDKMgr.Instance.OnSidebarRedDotDismissed += RefreshRedDot;
        RefreshRedDot();
    }

    private void OnDisable()
    {
        if (button != null)
            button.onClick.RemoveListener(OnButtonClick);

        // 注意：单例在退出播放模式/销毁时可能为null，这里做保护
        if (DouyinSDKMgr.Instance != null)
        {
            DouyinSDKMgr.Instance.OnTaskRewardReceived -= OnTaskRewardReceived;
            DouyinSDKMgr.Instance.OnSidebarRedDotDismissed -= RefreshRedDot;
        }
    }

    /// <summary>
    /// 更新按钮显示状态
    /// </summary>
    private void UpdateButtonVisibility()
    {
        if (DouyinSDKMgr.Instance == null)
        {
            gameObject.SetActive(false);
            return;
        }

        bool shouldShow = DouyinSDKMgr.Instance.ShouldShowSidebarButton();
        this.gameObject.SetActive(shouldShow);
    }

    /// <summary>
    /// 按钮点击事件
    /// </summary>
    private void OnButtonClick()
    {
        // 打开侧边栏任务弹窗
        PanelOpen.DouyinSidebarTask();
    }

    private void OnTaskRewardReceived()
    {
        UpdateButtonVisibility();
    }

    private void RefreshRedDot()
    {
        if (redDot == null || DouyinSDKMgr.Instance == null) return;
        redDot.SetActive(!DouyinSDKMgr.Instance.IsSidebarRedDotDismissed());
    }
}
