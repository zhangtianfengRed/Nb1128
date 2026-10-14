using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using P8SDKTT;

/// <summary>
/// 抖音侧边栏任务弹窗View
/// 包含奖励显示和按钮控制
/// </summary>
public class DouyinSidebarTaskView : BaseMaskView
{
    [Header("UI组件")]
    private Transform rewardParent; // 奖励父节点
    private TextMeshProUGUI rewardTmp; // 自定义奖励文本（reward/rewardTmp），格式：x{0}
    private ItemNodeView rewardItemNode; // 奖励展示节点（统一用 ItemNodeView）
    private Button openSidebarBtn; // 打开侧边栏按钮
    private Button receiveRewardBtn; // 领取奖励按钮
    private Button closeBtn; // 关闭按钮
    private TextMeshProUGUI taskDescText; // 任务描述文本

    private DouyinSDKMgr sidebarMgr;
    private bool isTaskCompleted = false;
    private Coroutine refreshCoroutine;
    private bool isDesktopShortcutTask;
    private static bool desktopShortcutRequestInFlight;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.DouyinSidebarTask;

        sidebarMgr = DouyinSDKMgr.Instance;

        // 初始化UI组件
        InitUIComponents();

        // 绑定事件
        BindEvents();

        // 监听任务完成，自动刷新界面
        sidebarMgr.OnTaskCompleted -= OnTaskCompleted;
        sidebarMgr.OnTaskCompleted += OnTaskCompleted;
    }

    public override void Show()
    {
        base.Show();
        // 此面板会被复用；每次显示时都重新读取入口模式，避免桌面弹窗影响后续侧边栏弹窗。
        isDesktopShortcutTask = DesktopShortcutTaskContext.ConsumeDesktopTaskFlag();
        if (!isDesktopShortcutTask && !DouyinSDKMgr.IsSidebarPlatformEnabled)
        {
            base.Hide();
            return;
        }
        // Hide() unsubscribes; a cached panel must subscribe again when reopened.
        sidebarMgr.OnTaskCompleted -= OnTaskCompleted;
        sidebarMgr.OnTaskCompleted += OnTaskCompleted;
        UpdateUI();

        // 任务完成由 DouyinSDKMgr -> OnTaskCompleted 事件驱动刷新
        // 这里做一次主动刷新，避免 UI 打开时状态滞后
        sidebarMgr.RefreshLaunchFromSidebar();
        UpdateUI();
        TrackEntryShown();
    }

    public override void Hide()
    {
        base.Hide();
        if (sidebarMgr != null)
            sidebarMgr.OnTaskCompleted -= OnTaskCompleted;

    }

    /// <summary>
    /// 初始化UI组件
    /// </summary>
    private void InitUIComponents()
    {
        // 查找奖励显示区域
        rewardParent = this.transform.Find("reward");
        if (rewardParent == null)
        {
            // 如果没有reward节点，尝试查找其他可能的节点
            rewardParent = this.transform.Find("Reward");
        }

        // 奖励 ItemNodeView：优先使用（由你替换 reward 节点 prefab 后会命中）
        rewardItemNode = rewardParent != null ? rewardParent.GetComponentInChildren<ItemNodeView>(true) : null;

        // 自定义奖励TMP（优先）
        rewardTmp = this.transform.Find("reward/rewardTmp")?.GetComponent<TextMeshProUGUI>();
        if (rewardTmp == null)
        {
            rewardTmp = this.transform.Find("Reward/rewardTmp")?.GetComponent<TextMeshProUGUI>();
        }

        // 查找按钮
        openSidebarBtn = this.transform.Find("openSidebarBtn")?.GetComponent<Button>();
        if (openSidebarBtn == null)
        {
            openSidebarBtn = this.transform.Find("OpenSidebarBtn")?.GetComponent<Button>();
        }

        receiveRewardBtn = this.transform.Find("receiveRewardBtn")?.GetComponent<Button>();
        if (receiveRewardBtn == null)
        {
            receiveRewardBtn = this.transform.Find("ReceiveRewardBtn")?.GetComponent<Button>();
        }

        closeBtn = this.transform.Find("closeBtn")?.GetComponent<Button>();
        if (closeBtn == null)
        {
            closeBtn = this.transform.Find("CloseBtn")?.GetComponent<Button>();
        }
        if (closeBtn == null)
        {
            closeBtn = this.transform.Find("bg/closeBtn")?.GetComponent<Button>();
        }
        if (closeBtn == null)
        {
            closeBtn = this.transform.Find("bg/CloseBtn")?.GetComponent<Button>();
        }

        // 查找任务描述文本
        taskDescText = this.transform.Find("taskDesc")?.GetComponent<TextMeshProUGUI>();
        if (taskDescText == null)
        {
            taskDescText = this.transform.Find("TaskDesc")?.GetComponent<TextMeshProUGUI>();
        }
    }

    /// <summary>
    /// 绑定事件
    /// </summary>
    private void BindEvents()
    {
        // 点击遮罩关闭（自动生成的bg在BaseMaskView里创建）
        if (bg != null)
        {
            var maskBtn = bg.GetComponent<Button>();
            if (maskBtn == null) maskBtn = bg.gameObject.AddComponent<Button>();
            maskBtn.transition = Selectable.Transition.None;
            maskBtn.onClick.RemoveAllListeners();
            maskBtn.onClick.AddListener(OnCloseClick);
        }

        if (openSidebarBtn != null)
        {
            openSidebarBtn.onClick.AddListener(OnOpenSidebarClick);
        }

        if (receiveRewardBtn != null)
        {
            receiveRewardBtn.onClick.AddListener(OnReceiveRewardClick);
        }

        if (closeBtn != null)
        {
            closeBtn.onClick.AddListener(OnCloseClick);
        }
        // 如果没有关闭按钮：不再强制调用 InitClose（会依赖节点存在）
        // 已有点击遮罩(bg)关闭的兜底逻辑
    }

    /// <summary>
    /// 更新UI显示
    /// </summary>
    private void UpdateUI()
    {
        if (isDesktopShortcutTask)
        {
            UpdateDesktopShortcutUI();
            return;
        }

        isTaskCompleted = sidebarMgr.IsTaskCompleted();
        bool isRewardReceived = sidebarMgr.IsRewardReceived();

        // 更新奖励显示
        UpdateRewardDisplay();

        // 更新按钮显示
        UpdateButtonDisplay();

        // 更新任务描述
        UpdateTaskDescription();
    }

    private void UpdateDesktopShortcutUI()
    {
        if (openSidebarBtn != null) openSidebarBtn.gameObject.SetActive(true);
        if (receiveRewardBtn != null) receiveRewardBtn.gameObject.SetActive(false);
        if (openSidebarBtn != null)
        {
            TextMeshProUGUI actionText = openSidebarBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            openSidebarBtn.interactable = !DesktopShortcutButton.IsAdded && !desktopShortcutRequestInFlight;
            if (actionText != null) actionText.text = DesktopShortcutButton.IsAdded ? "已领取" : "添加到桌面";
        }
        if (taskDescText != null)
            taskDescText.text = DesktopShortcutButton.IsAdded
                ? "已添加到手机桌面"
                : "添加成功后可获得20个随机英雄碎片";
    }

    /// <summary>
    /// 更新奖励显示
    /// </summary>
    private void UpdateRewardDisplay()
    {
        int rewardAmount = DouyinSidebarData.GetTaskRewardCoin();

        // 统一奖励展示：优先用 ItemNodeView（金币）
        if (rewardItemNode != null)
        {
            rewardItemNode.SetItem((int)EPlayerResourseType.Gold, rewardAmount);
            if (rewardTmp != null) rewardTmp.gameObject.SetActive(false);
            return;
        }

        if (rewardTmp != null)
        {
            rewardTmp.text = $"x{rewardAmount}";
            rewardTmp.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning("[DouyinSidebarTaskView] 找不到奖励展示节点（ItemNodeView 或 reward/rewardTmp），奖励将无法显示");
        }
    }

    private void OnTaskCompleted()
    {
        UpdateUI();
    }

    // 已移除轮询刷新：统一由 DouyinSDKMgr 的 OnShowWithDict 事件驱动任务完成

    /// <summary>
    /// 更新按钮显示
    /// </summary>
    private void UpdateButtonDisplay()
    {
        if (openSidebarBtn != null)
        {
            TextMeshProUGUI actionText = openSidebarBtn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (actionText != null) actionText.text = "打开侧边栏";
        }
        bool isRewardReceived = sidebarMgr.IsRewardReceived();

        if (isRewardReceived)
        {
            // 奖励已领取，隐藏所有按钮
            if (openSidebarBtn != null)
            {
                openSidebarBtn.gameObject.SetActive(false);
            }
            if (receiveRewardBtn != null)
            {
                receiveRewardBtn.gameObject.SetActive(false);
            }
        }
        else if (isTaskCompleted)
        {
            // 任务已完成，显示领取奖励按钮
            if (openSidebarBtn != null)
            {
                openSidebarBtn.gameObject.SetActive(false);
            }
            if (receiveRewardBtn != null)
            {
                receiveRewardBtn.gameObject.SetActive(true);
            }
        }
        else
        {
            // 任务未完成，显示打开侧边栏按钮
            if (openSidebarBtn != null)
            {
                openSidebarBtn.gameObject.SetActive(true);
            }
            if (receiveRewardBtn != null)
            {
                receiveRewardBtn.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 更新任务描述
    /// </summary>
    private void UpdateTaskDescription()
    {
        if (taskDescText != null)
        {
            if (sidebarMgr.IsRewardReceived())
            {
                taskDescText.text = "任务已完成，奖励已领取";
            }
            else if (isTaskCompleted)
            {
                taskDescText.text = "任务已完成，点击领取奖励";
            }
            else
            {
                string gameName = AdBuildRuntimeConfig.IsNaoProduct ? NaoSidebarBranding.GameName : "主公来对战";
                taskDescText.text = $"任务条件：从抖音侧边栏进入游戏\n任务步骤：\n1.点击按钮打开侧边栏\n2.从打开的侧边栏点击{gameName}进入游戏";
            }
        }
    }

    /// <summary>
    /// 打开侧边栏按钮点击
    /// </summary>
    private void OnOpenSidebarClick()
    {
        if (isDesktopShortcutTask)
        {
            if (AdBuildRuntimeConfig.IsNaoProduct)
            {
                PromptMgr.Instance.ShowRollPrompt("当前版本暂未开放添加桌面奖励");
                return;
            }
            if (DesktopShortcutButton.IsAdded)
            {
                PromptMgr.Instance.ShowRollPrompt("桌面添加奖励已领取");
                return;
            }
            if (desktopShortcutRequestInFlight)
            {
                PromptMgr.Instance.ShowRollPrompt("正在等待添加到桌面结果");
                return;
            }

            desktopShortcutRequestInFlight = true;
            TrackRewardFlow("desktop_shortcut", "click", null);
            try
            {
                P8SDK.AddShortcut(new CallbackOption
                {
                    success = OnDesktopShortcutSucceeded,
                    fail = OnDesktopShortcutFailed
                });
            }
            catch (System.Exception exception)
            {
                desktopShortcutRequestInFlight = false;
                TrackRewardFlow("desktop_shortcut", "failure", "platform_invoke_exception");
                Debug.LogError($"[DouyinSidebarTaskView] 添加到桌面调用异常: {exception.Message}");
                PromptMgr.Instance.ShowRollPrompt("添加到桌面失败，请稍后重试");
                UpdateUI();
            }
            return;
        }

        sidebarMgr.NavigateToSidebar(
            onSuccess: () =>
            {
                Debug.Log("[DouyinSidebarTaskView] 成功跳转到侧边栏");
            },
            onFailed: (errorCode, errorMessage) =>
            {
                Debug.LogError($"[DouyinSidebarTaskView] 跳转失败: {errorCode} - {errorMessage}");
                PromptMgr.Instance.ShowRollPrompt("打开侧边栏失败");
            }
        );
    }

    /// <summary>
    /// 领取奖励按钮点击
    /// </summary>
    private void OnReceiveRewardClick()
    {
        if (!isTaskCompleted)
        {
            PromptMgr.Instance.ShowRollPrompt("任务未完成");
            return;
        }

        TrackRewardFlow("sidebar_revisit", "click", null);
        if (!sidebarMgr.TryReceiveTaskReward(out int rewardAmount))
        {
            TrackRewardFlow("sidebar_revisit", "failure", "reward_unavailable");
            PromptMgr.Instance.ShowRollPrompt("奖励领取失败，请稍后重试");
            return;
        }

        TrackRewardFlow("sidebar_revisit", "success", null);
        PopupRewardView.ShowView(new PopupData
        {
            tlile = "领取成功",
            doc = "已获得侧边栏复访奖励",
            okStr = "确定",
            gainItems = new List<PopupData.ItemStack>
            {
                new PopupData.ItemStack((int)EPlayerResourseType.Gold, rewardAmount)
            }
        });

        // 关闭弹窗（走PanelMgr保证面板状态同步）
        PanelMgr.Instance.HidePanel(panelId);
    }

    private void OnDesktopShortcutSucceeded()
    {
        if (!desktopShortcutRequestInFlight && DesktopShortcutButton.IsAdded)
        {
            return;
        }

        desktopShortcutRequestInFlight = false;
        if (!DesktopShortcutButton.TryGrantShortcutReward(out List<PopupData.ItemStack> grantedItems, out string error))
        {
            TrackRewardFlow("desktop_shortcut", "failure", error);
            PromptMgr.Instance.ShowRollPrompt(error);
            UpdateUI();
            return;
        }

        TrackRewardFlow("desktop_shortcut", "success", null);
        PopupRewardView.ShowView(new PopupData
        {
            tlile = "添加成功",
            doc = "已获得添加桌面奖励",
            okStr = "确定",
            gainItems = grantedItems
        });
        UpdateUI();
    }

    private void OnDesktopShortcutFailed()
    {
        desktopShortcutRequestInFlight = false;
        TrackRewardFlow("desktop_shortcut", "failure", "platform_callback_failed");
        PromptMgr.Instance.ShowRollPrompt("添加到桌面失败，请稍后重试");
        UpdateUI();
    }

    private void TrackEntryShown()
    {
        if (isDesktopShortcutTask)
        {
            if (!DesktopShortcutButton.IsAdded)
            {
                TrackRewardFlow("desktop_shortcut", "show", null);
            }
            return;
        }

        if (sidebarMgr != null && sidebarMgr.IsTaskCompleted() && !sidebarMgr.IsRewardReceived())
        {
            TrackRewardFlow("sidebar_revisit", "show", null);
        }
    }

    private static void TrackRewardFlow(string entryType, string phase, string error)
    {
        if (DataReportMgr.Instance == null) return;

        Dictionary<string, object> props = new Dictionary<string, object>
        {
            { "entry_type", entryType },
            { "page", "douyin_sidebar_task" },
            { "module", "douyin_growth_reward" }
        };
        if (!string.IsNullOrEmpty(error)) props["error"] = error;
        DataReportMgr.Instance.TrackEvent($"douyin_{entryType}_reward_{phase}", props);
    }

    /// <summary>
    /// 关闭按钮点击
    /// </summary>
    private void OnCloseClick()
    {
        PanelMgr.Instance.HidePanel(panelId);
    }
}
