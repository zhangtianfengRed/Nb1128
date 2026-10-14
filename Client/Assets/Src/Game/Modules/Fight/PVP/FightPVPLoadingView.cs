using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2025-06-23 20:07
/// </summary>
public class FightPVPLoadingView : BaseView
{
    private static bool nextShowIsFeedPreview;
    //
    private List<Transform> scaleList;
    private Transform matchNode;
    private Transform vsNode;
    //
    private bool isStartCheck;
    private Transform checkBox;
    private Transform checkIcon;
    private Button cancelBtn;
    //
    private Coroutine showRoutine;
    private Coroutine preloadRoutine;
    private Coroutine matchOverlayRoutine;
    private Coroutine returnToMainRoutine;
    private TimeTaskDelegate matchTimerCallback;
    private TimeTaskDelegate enterFightCallback;
    private AsyncOperation mainUnloadOperation;
    private bool isReturningToMain;

    // 匹配完成后 -> 进入战斗前的加载遮罩控制：
    // - 匹配完成后先等 1 秒
    // - 若 1 秒后仍未完成预加载，则显示全屏加载遮罩（避免“空等/误以为卡死”）
    // 单调递增的 View session；Reset/退出只增不归零，旧协程/回调永远不能撞上重进后的 token。
    private int matchLoadToken;
    private bool matchLoadFinished;
    private bool matchOverlayShown;
    private bool isFeedPreviewOnly;
    private float matchWatchdogDeadlineRealtime = -1f;

    private const float MATCH_DURATION_SECONDS = 2f;
    // 旧微信宿主已有永久停在“匹配中”的反馈，而全局 unscaled task 是唯一推进点；
    // 由当前 View 自己用 realtime 再兜一层，避免该回调未推进时无限等待。
    private const float MATCH_WATCHDOG_GRACE_SECONDS = 1f;
    private const float MAIN_UNLOAD_TIMEOUT_SECONDS = 5f;

    //
    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.FightPVPLoading;

        this.cancelBtn = this.transform.Find("cancelBtn").GetComponent<Button>();
        this.cancelBtn.onClick.AddListener(OnOutFight);

        // 中央展示：匹配中显示 Match，匹配成功显示 VS
        // 兼容：部分旧 prefab 可能仍用 Title 做匹配提示（优先 Match，其次 Title）
        this.matchNode = this.transform.Find("Match") ?? this.transform.Find("Title");
        this.vsNode = this.transform.Find("VS");

        this.scaleList = new List<Transform>();
        // 不再控制 Title，改为控制 Match/VS
        TryAddScaleTarget(this.matchNode);
        TryAddScaleTarget(this.transform.Find("B"));
        TryAddScaleTarget(this.transform.Find("A"));
        TryAddScaleTarget(this.transform.Find("cancelBtn"));

        this.checkBox = this.transform.Find("B/QueryBox/CheckBox");
        this.checkIcon = this.checkBox.Find("Icon");
    }
    public override void Show()
    {
        base.Show();
        this.ResetState();
        this.isFeedPreviewOnly = nextShowIsFeedPreview;
        nextShowIsFeedPreview = false;
        if (this.isFeedPreviewOnly)
        {
            this.ShowFeedPreview();
            return;
        }
        // 战斗门：在这里统一做预加载，避免业务层触发零散异步/或同步 WaitForCompletion
        this.showRoutine = StartCoroutine(ShowAsync());

    }
    /// <summary>
    /// Opens the existing matching layout for a feed-card preview. The flag is
    /// consumed by the next Show call so ordinary PVP entry remains unchanged.
    /// </summary>
    public static void OpenFeedPreview()
    {
        nextShowIsFeedPreview = true;
        PanelOpen.FightPVPLoading();
    }

    private void ShowFeedPreview()
    {
        try
        {
            // This prepares only the matching presentation.  InitCheckBox is
            // intentionally not called, so no match timer or battle can run.
            FightMgr.Instance.OnPrepare();
            this.InitData();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[FightPVPLoading] Feed preview preparation failed: " + e.Message);
        }

        this.SetMatchingState();
        this.isStartCheck = true;
        this.InitEffent();
    }

    public override void Hide()
    {
        base.Hide();
        this.ResetState();

    }
    
    private void ResetState()
    {
        // 取消上一次的异步流程/计时器/Tween，避免二次进入状态残留
        if (this.showRoutine != null)
        {
            StopCoroutine(this.showRoutine);
            this.showRoutine = null;
        }
        if (this.preloadRoutine != null)
        {
            // StopCoroutine 不会自动释放 Addressables handle；取消入口时必须先回收本轮临时/缓存资源。
            if (FightUnitAddressablesPreloader.IsPreloading)
                FightUnitAddressablesPreloader.CancelPreload("FightPVPLoadingView.ResetState");
            StopCoroutine(this.preloadRoutine);
            this.preloadRoutine = null;
        }
        if (this.matchOverlayRoutine != null)
        {
            StopCoroutine(this.matchOverlayRoutine);
            this.matchOverlayRoutine = null;
        }
        StopAllCoroutines();
        if (this.matchTimerCallback != null)
        {
            TimeManager.Instance.RemoveLoop(this.matchTimerCallback);
            this.matchTimerCallback = null;
        }
        if (this.enterFightCallback != null)
        {
            TimeManager.Instance.RemoveLoop(this.enterFightCallback);
            this.enterFightCallback = null;
        }

        // Reset flags
        this.isStartCheck = false;
        this.isFeedPreviewOnly = false;
        this.matchWatchdogDeadlineRealtime = -1f;
        this.matchLoadFinished = false;
        this.matchLoadToken++;
        this.mainUnloadOperation = null;
        this.isReturningToMain = false;
        this.returnToMainRoutine = null;
        if (this.matchOverlayShown)
        {
            this.matchOverlayShown = false;
            FullScreenLoadingOverlay.Hide();
        }

        // Reset UI active state
        SetMatchingState();

        Transform b = this.transform.Find("B");
        if (b != null)
        {
            Transform queryBox = b.Find("QueryBox");
            Transform box = b.Find("Box");
            if (queryBox != null) queryBox.gameObject.SetActive(true);
            if (box != null) box.gameObject.SetActive(false);
        }

        // Reset rotations
        if (this.checkBox != null) this.checkBox.localEulerAngles = Vector3.zero;
        if (this.checkIcon != null) this.checkIcon.localEulerAngles = Vector3.zero;

        // Kill and reset tweens/scales
        if (this.vsNode != null) this.vsNode.DOKill();
        if (this.matchNode != null) this.matchNode.DOKill();
        if (this.scaleList != null)
        {
            for (int i = 0; i < this.scaleList.Count; i++)
            {
                Transform tf = this.scaleList[i];
                if (tf == null) continue;
                tf.DOKill();
                tf.localScale = Vector3.one;
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        // OnPrepare 已在 ShowAsync 中调用
        EnemyData enemyData = FightMgr.Instance.data.enemyData;
        this.InitTxt(this.transform.Find("A/Box"), enemyData.playerDataA);
        this.InitTxt(this.transform.Find("B/Box"), enemyData.playerDataB);

    }

    private IEnumerator ShowAsync()
    {
        try
    {
        // 1) 准备战斗数据（生成双方阵容、策略等）
        FightMgr.Instance.OnPrepare();
        // 2) 正常展示 UI / 动画 / 倒计时（先走模拟匹配表现）
        // 匹配状态：显示 Match，隐藏 VS
        SetMatchingState();
        this.InitData();
        this.InitEffent();
        this.InitCheckBox();

        }
        catch (System.Exception e)
        {
            Debug.LogError("[FightPVPLoading] ShowAsync 异常，自动退出匹配界面并清理资源。err=" + e);
            OnOutFight();
            yield break;
        }

        // 重要：ShowAsync 仍作为协程入口，即使这里只做一次性初始化，也需要保持为“迭代器方法”
        // 否则编译器会报 CS0161（not all code paths return a value）
        yield break;
    }

    /// <summary>
    /// 
    /// </summary>
    private void InitEffent()
    {
        int length = this.scaleList.Count;
        Transform tf;
        float time = 0.2f;
        for (int i = 0; i < length; i++)
        {
            tf = this.scaleList[i];
            if (tf == null)
            {
                continue;
            }
            tf.localScale = Vector3.zero;
            tf.DOScale(Vector3.one, time).SetDelay(i * time).SetEase(Ease.OutBack);
        }
    }

    private void TryAddScaleTarget(Transform tf)
    {
        if (tf != null)
        {
            this.scaleList.Add(tf);
        }
    }

    private void SetMatchingState()
    {
        if (this.matchNode != null)
        {
            this.matchNode.gameObject.SetActive(true);
        }
        if (this.vsNode != null)
        {
            this.vsNode.gameObject.SetActive(false);
        }
    }

    private void SetMatchedState()
    {
        if (this.matchNode != null)
        {
            this.matchNode.gameObject.SetActive(false);
        }
        if (this.vsNode != null)
        {
            this.vsNode.gameObject.SetActive(true);
            // Match -> VS 的切换做一次轻量弹出效果
            this.vsNode.localScale = Vector3.zero;
            this.vsNode.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt(Transform box, FightPlayerData playerData)
    {
        box.Find("nameTxt").GetComponent<TextMeshProUGUI>().text = playerData.name;
        box.Find("Text_Info").GetComponent<TextMeshProUGUI>().text = playerData.score.ToString();
        Image playerIcon = box.Find("IconBox/InnerMask/icon").GetComponent<Image>();
        SpriteLoader.SetSpriteAsync(playerIcon, playerData.icon);
    }
    /// <summary>
    /// QueryBox
    /// </summary>
    private void InitCheckBox()
    {
        Transform A = this.transform.Find("B");
        A.Find("QueryBox").gameObject.SetActive(true);
        A.Find("Box").gameObject.SetActive(false);
        this.isStartCheck = true;
        this.matchWatchdogDeadlineRealtime = Time.realtimeSinceStartup
            + MATCH_DURATION_SECONDS
            + MATCH_WATCHDOG_GRACE_SECONDS;
        // 用 Unscaled：避免 Time.timeScale=0（暂停/切场）导致匹配永远不结束
        int token = this.matchLoadToken;
        this.matchTimerCallback = () => this.TryCompleteMatch(token);
        TimeManager.Instance.OnceUnscaled(MATCH_DURATION_SECONDS, this.matchTimerCallback);
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitB()
    {
        this.TryCompleteMatch(this.matchLoadToken);
    }

    private void TryCompleteMatch(int token)
    {
        // TimeManager 与 View watchdog 都可能触发；只允许第一个进入完整切换流程。
        if (!this.IsCurrentMatchSession(token) || !this.isStartCheck) return;
        this.isStartCheck = false;
        this.matchWatchdogDeadlineRealtime = -1f;
        if (this.matchTimerCallback != null)
        {
            TimeManager.Instance.RemoveLoop(this.matchTimerCallback);
            this.matchTimerCallback = null;
        }

        // 匹配成功：显示 VS，隐藏 Match
        SetMatchedState();
        Transform A = this.transform.Find("B");
        A.Find("QueryBox").gameObject.SetActive(false);
        A.Find("Box").gameObject.SetActive(true);

        // 预加载放在“模拟匹配表现之后”：先展示 VS，再开始预加载，完成后再进入战斗
        if (this.preloadRoutine != null)
        {
            StopCoroutine(this.preloadRoutine);
            this.preloadRoutine = null;
        }
        // 匹配完成后：1 秒后若仍在加载，则显示全屏加载遮罩
        this.matchLoadToken++;
        this.matchLoadFinished = false;
        if (this.matchOverlayRoutine != null)
        {
            StopCoroutine(this.matchOverlayRoutine);
            this.matchOverlayRoutine = null;
        }
        this.matchOverlayRoutine = StartCoroutine(ShowOverlayIfStillLoadingAfterDelay(this.matchLoadToken, 1.0f));

        this.preloadRoutine = StartCoroutine(PreloadThenEnterFight(this.matchLoadToken));

    }

    private IEnumerator ShowOverlayIfStillLoadingAfterDelay(int token, float delaySeconds)
    {
        float d = Mathf.Max(0f, delaySeconds);
        if (d > 0.001f)
            yield return new WaitForSecondsRealtime(d);
        else
            yield return null;

        // 面板已关闭/切走/或 token 过期
        if (this == null || this.gameObject == null || !this.gameObject.activeInHierarchy)
            yield break;
        if (token != this.matchLoadToken)
            yield break;
        if (this.matchLoadFinished)
            yield break;

        // 1 秒后仍未完成加载：显示遮罩
        this.matchOverlayShown = true;
        // 注意：这里不要拦截点击，否则 cancelBtn 会点不到，反而更“卡死”
        FullScreenLoadingOverlay.Show("加载战斗中...", blockRaycasts: false);
    }

    private IEnumerator PreloadThenEnterFight(int token)
    {
        try
    {
        // 必须先把 Match -> VS 的状态提交给 Unity UI，至少完整渲染一帧后才启动 Addressables。
        yield return null;
        if (!this.IsCurrentMatchSession(token))
            yield break;

        // 完整预载前先释放 Main。PanelOpen.Main 可在取消时按既有流程重建；
        // 等待卸载完成，避免 Main + Fight preload + Fight 实例在同一峰值重叠。
        this.mainUnloadOperation = MainUIResourceReleaser.UnloadForFight();
        float mainUnloadDeadline = Time.realtimeSinceStartup + MAIN_UNLOAD_TIMEOUT_SECONDS;
        while (this.mainUnloadOperation != null && !this.mainUnloadOperation.isDone)
        {
            yield return null;
            if (!this.IsCurrentMatchSession(token))
                yield break;
            if (Time.realtimeSinceStartup >= mainUnloadDeadline)
            {
                Debug.LogWarning("[FightPVPLoading] stage=MainUnload status=Timeout; preload not started.");
                BeginReturnToMain();
                yield break;
            }
        }
        this.mainUnloadOperation = null;
        yield return null;
        if (!this.IsCurrentMatchSession(token))
            yield break;

        // BGM 预热仍保留，但延后到 Main 卸载完成后，避免与主界面常驻资源叠峰。
        SoundMgr.Instance.PrewarmBgmByFlag(false);

        // 预加载本局可能用到的兵种 prefab（Addressables），写入 ResMgr 缓存
        yield return FightUnitAddressablesPreloader.PreloadForEnemyData(FightMgr.Instance.data.enemyData);

            if (!this.IsCurrentMatchSession(token))
                yield break;

            // 预加载失败：不进入战斗，并确保资源正确清理（缓存 + Addressables handle）
            if (!FightUnitAddressablesPreloader.LastPreloadSucceeded)
            {
                string error = FightUnitAddressablesPreloader.LastPreloadError;
                Debug.LogError("[FightPVPLoading] 预加载失败，已阻止进入战斗。err=" + error);
                // 失败可恢复：释放本轮资源、返回入口，并让玩家在网络恢复后再次点击开战。
                PlatformMgr.Instance.ShowAddressablesLoadRetryHint(error);
                OnOutFight();
                this.preloadRoutine = null;
                yield break;
            }

        PanelOpen.Fight();

        // 进入战斗后立刻关闭该加载面板（下一帧执行，确保 FightPanel 已创建完成）
        // FightPanel 的 OnStart 已改为 OnceUnscaled(0) 延迟启动，因此这里也用 0，保证“先关遮罩，再开始战斗逻辑”。
        this.enterFightCallback = () => this.OnInFight(token);
        TimeManager.Instance.OnceUnscaled(0f, this.enterFightCallback);
        this.preloadRoutine = null;
        }
        finally
        {
            // 标记加载结束，并在必要时关闭遮罩（只关闭本 view 打开的那一次）
            if (token == this.matchLoadToken)
            {
                this.matchLoadFinished = true;
                if (this.matchOverlayShown)
                {
                    this.matchOverlayShown = false;
                    FullScreenLoadingOverlay.Hide();
                }
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void Update()
    {
        if (this.isStartCheck)
        {
            this.checkBox.localEulerAngles += new Vector3(0, 0, 10f);
            this.checkIcon.localEulerAngles -= new Vector3(0, 0, 10f);

            // 不依赖 TimeManager/LateUpdate 的匹配阶段保底。正常路径会在 2 秒触发 InitB；
            // 仅当旧微信宿主漏掉该回调时，3 秒 deadline 才接管。
            if (this.matchWatchdogDeadlineRealtime > 0f
                && Time.realtimeSinceStartup >= this.matchWatchdogDeadlineRealtime)
            {
                Debug.LogWarning("[FightPVPLoading] Match timer watchdog fallback fired.");
                this.TryCompleteMatch(this.matchLoadToken);
            }
        }
    }
    /// <summary>
    /// 进入
    /// </summary>
    private void OnInFight(int token)
    {
        if (!this.IsCurrentMatchSession(token)) return;
        this.enterFightCallback = null;

        // PanelOpen.FightBalance(NumberUtils.GetSuccessProbability(5000) ? EFightBalanceType.Win : EFightBalanceType.Fail);

        // PanelOpen.ThreeChoice();

        this.OnClose();
    }

    private bool IsCurrentMatchSession(int token)
    {
        return CanAdvanceMatchSession(
            token,
            this.matchLoadToken,
            this != null && this.gameObject != null && this.gameObject.activeInHierarchy);
    }

    public static bool CanAdvanceMatchSession(int callbackToken, int currentToken, bool viewActive)
    {
        return viewActive && callbackToken == currentToken;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnOutFight()
    {
        BeginReturnToMain();
    }

    private void BeginReturnToMain()
    {
        if (this.isReturningToMain) return;
        this.isReturningToMain = true;
        // 先让 timer/coroutine/token 全部失效；旧回调不得推进新会话或继续预载。
        this.matchLoadToken++;
        this.isStartCheck = false;
        this.matchWatchdogDeadlineRealtime = -1f;
        if (this.enterFightCallback != null)
        {
            TimeManager.Instance.RemoveLoop(this.enterFightCallback);
            this.enterFightCallback = null;
        }
        if (this.matchTimerCallback != null)
        {
            TimeManager.Instance.RemoveLoop(this.matchTimerCallback);
            this.matchTimerCallback = null;
        }

        if (FightUnitAddressablesPreloader.IsPreloading)
            FightUnitAddressablesPreloader.CancelPreload("FightPVPLoadingView.BeginReturnToMain");

        // 取消进入战斗：释放可能已完成的预加载（以及下载依赖），避免占用内存。
        // RoundRecruit/RoundSkill UI 使用 Addressables 资源；若面板仍被缓存复用，WebGL 下可能出现白图/引用丢失。
        PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);
        // 暂不 fire-and-forget UnloadUnusedAssets；返回协程会先等 Main unload 收敛，再统一卸载并等待。
        FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(false);

        // 如果已显示遮罩，退出时及时关闭
        if (this.matchOverlayShown)
        {
            this.matchOverlayShown = false;
            FullScreenLoadingOverlay.Hide();
        }

        this.returnToMainRoutine = StartCoroutine(ReturnToMainAfterUnload());
    }

    private IEnumerator ReturnToMainAfterUnload()
    {
        // 不能在旧 Main 的卸载操作仍运行时重建 Main，否则会出现卸载/重建竞态。
        while (this.mainUnloadOperation != null && !this.mainUnloadOperation.isDone)
            yield return null;
        this.mainUnloadOperation = null;

        AsyncOperation finalUnload = Resources.UnloadUnusedAssets();
        while (finalUnload != null && !finalUnload.isDone)
            yield return null;

        this.returnToMainRoutine = null;
        PanelOpen.Main();
        this.OnClose();
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnClose()
    {
        base.OnClose();
        this.ResetState();

    }
}
