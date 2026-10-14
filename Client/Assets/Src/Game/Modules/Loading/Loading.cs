using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Loading : MonoBehaviour
{
    // public string scenceName = "Main";

    private AsyncOperation async;

    public Slider m_pProgress;
    // public TextMeshProUGUI meshProUGUI;
    public Text t_pProgress;
    public Text promptTxt;
    public Button ageBtn;

    // 统一对外展示的进度（0~100）。部分构建流水线会把 warning 当 error，因此避免“赋值但未使用”的字段。
    private int progress;

    [Header("Loading UX")]
    [Tooltip("最短展示 Loading 的秒数（用于避免一闪而过；想完全匹配真实加载可设为 0）")]
    [SerializeField] private float minLoadingSeconds = 3f;
    [Tooltip("是否显示真实加载进度（不做平滑、不强制补齐到100%；资源已缓存时会非常快）")]
    [SerializeField] private bool useRealProgress = true;
    [Tooltip("进度条首次绘制为 0% 的最短时长，避免首帧直接跳到中间进度")]
    [SerializeField, Min(0f)] private float progressStartDelaySeconds = 0.2f;
    [Tooltip("进度条追赶真实进度的最大速度（每秒百分比）。不会超过真实进度")]
    [SerializeField, Min(1f)] private float progressRisePercentPerSecond = 60f;
    private float startTime = 0;
    private Transform loadingBox;
    // public LightGameRealName RealName => gameObject.GetComponent<LightGameRealName>();
    // public LightGameCore Core;
    // #if !LIGHTGAME_DEMO_ACCOUNT_DISABLE
    // public LightGameAccount Account => gameObject.GetComponent<LightGameAccount>();
    // #endif
    // public LightGameSDK.Push.LightGamePush Push => gameObject.GetComponent<LightGameSDK.Push.LightGamePush>();
    // public LightGameRealName RealName;
    // public LightGameDeviceInfo DeviceInfo;
    // public LightGameServiceBase ServiceBase;
    //
    // private GameObject LightGameSDK;
    private GameObject canvasUI;
    private bool isStart;
    private bool isSceneSwitching = false; // 标记场景是否正在切换

    [Header("Addressables CDN 预下载（不加载）")]
    [Tooltip("是否在 Loading 阶段全量预下载（仅 DownloadDependencies，不 LoadAsset）")]
    public bool enableCdnPreDownload = true;
    [Tooltip("是否改为后台静默下载：不阻塞进度条/切场；进入游戏后继续下载（建议 WebGL/小游戏开启）")]
    public bool cdnPreDownloadInBackground = true;

    [Tooltip("用于全量预下载的 Label（建议用 Editor 工具打的 cdn_all）")]
    public string cdnAllLabel = "cdn_all";

    [Tooltip("是否在下载前更新 Catalog（拿到最新 CDN 资源映射；失败会降级继续）")]
    public bool updateCatalogBeforeDownload = true;

    [Header("Resources 主界面预热（同步路径的卡顿前移）")]
    [Tooltip("是否在主 Loading 阶段预热主界面 Resources prefab（例如 Main/MainUI）")]
    public bool enableResourcesPrewarm = true;
    [Tooltip("需要预热的 Resources 路径列表（不含扩展名）。默认预热主界面 Main/MainUI")]
    public List<string> resourcesPrefabsToPrewarm = new List<string> { "Prefab/Main/MainUI" };
    [Tooltip("Resources 预热最多阻塞多久（秒）。到时间就会放行进入游戏，避免卡死。建议 0.5~2")]
    public float maxResourcesPrewarmBlockSeconds = 1.0f;

    [Header("主Loading：战斗基础单位预下载（蓝色方-默认解锁）")]
    [Tooltip("是否在主 Loading 阶段确保“蓝色方默认解锁单位”依赖已下载（带超时兜底，避免卡死）")]
    public bool enableBlueDefaultUnitsPredownloadInLoading = true;
    [Tooltip("蓝色方默认解锁单位的 Addressables Label（由拆包工具自动打到对应条目上）")]
    public string blueDefaultUnitsLabel = "fight_units_blue_default";
    [Tooltip("最多阻塞多久（秒）等待蓝色方默认解锁单位下载完成；超时则放行进入游戏并继续后台下载")]
    public float maxBlueDefaultUnitsBlockSeconds = 3.0f;

    /// <summary>
    /// Addressables 预下载阶段状态。
    /// 注意：C# 不允许在方法体内声明 enum/type，因此必须定义在类作用域。
    /// </summary>
    private enum PreDownloadStage
    {
        None,
        CheckCatalog,
        UpdateCatalog,
        GetSize,
        Download,
        Done,
        Skipped
    }
    void Awake()
    {
        UnityEngine.Analytics.Analytics.enabled = false;
        UnityEngine.Analytics.Analytics.deviceStatsEnabled = false;
        UnityEngine.Analytics.Analytics.initializeOnStartup = false;
        UnityEngine.Analytics.Analytics.limitUserTracking = false;
        UnityEngine.Analytics.PerformanceReporting.enabled = false;
    }
    private void Start()
    {

        this.canvasUI = GameObject.Find("Canvas");
        this.loadingBox = this.canvasUI.transform.Find("load/LoadingBox");
        // Transform panel = this.canvasUI.transform.Find("Panel");
        // Button ageBtn = panel.Find("ageBtn").GetComponent<Button>();
        ageBtn.onClick.AddListener(this.OnAge);

        // promptTxt = panel.Find("promptTxt").GetComponent<Text>();
        this.promptTxt.gameObject.SetActive(false);

        // 进度条取值约定：
        // - 本脚本内部使用 0~100 的“百分比”
        // - 但很多 Slider prefab 默认 maxValue=1（归一化），会导致看起来“只动一点点/很早就满了/然后直接进游戏”
        // 这里运行时做一次兜底，确保表现一致（也避免美术 prefab 配置不一致带来的平台差异）。
        if (m_pProgress != null)
        {
            if (m_pProgress.maxValue <= 1.01f)
            {
                m_pProgress.minValue = 0f;
                m_pProgress.maxValue = 100f;
                m_pProgress.wholeNumbers = true;
            }
            m_pProgress.value = 0f;
        }

        // InitConfig config = new InitConfig("440301","【您的App渠道号】");

#if UNITY_EDITOR//我是从Windows的电脑上运行的
        // this.CheckDeviceRealName();
        this.OnLoadScenes();
#else
        // this.CheckDeviceRealName();
        this.OnLoadScenes();
#endif


    }
    /// <summary>
    /// 
    /// </summary>
    private void CheckDeviceRealName()
    {
        // this.LightGameSDK = GameObject.Find("LightGameSDK");
        // Core = this.LightGameSDK.GetComponent<LightGameCore>();
        // RealName = this.LightGameSDK.GetComponent<LightGameRealName>();
        // DeviceInfo = this.LightGameSDK.GetComponent<LightGameDeviceInfo>();
        // ServiceBase = this.LightGameSDK.GetComponent<LightGameServiceBase>();




        // RealName.onRealNameSuccess.AddListener(OnRealNameSuccess);
        // RealName.onCheckDeviceRealNameSuccess.AddListener(OnCheckDeviceRealNameSuccess);
        // RealName.onCheckDeviceRealNameFail.AddListener(OnCheckDeviceRealNameFail);
        // Core.onInitFail.AddListener(this.OnCoreInitFail);
        // SDKMgr.Instance.OnRealNameSuccessHandler = this.OnLoadScenes;

        // LGSDKCore.Init(lgInitSuccessInfo =>
        // {
        //     Debug.Log("deviceID = " + lgInitSuccessInfo.DeviceID + "--installID =  " + lgInitSuccessInfo.InstallID +
        //           "--ssID = " + lgInitSuccessInfo.SsID + "--userUniqueID=" +
        //           lgInitSuccessInfo.UserUniqueID);
        // }, (errorCode, errorMessage) =>
        // {
        //     var toastMsg = $"Init Fail errCode = {errorCode}, errMessage = {errorMessage}";
        //     Debug.Log(toastMsg);
        // });
        // Core.onInitSuccess.AddListener(OnInitSuccess);

    }
    public void OnCoreInitFail(int errorCode, string errorMessage)
    {
        var toastMsg = $"Init Fail errCode = {errorCode}, errMessage = {errorMessage}";
        // Log.D(toastMsg);
        this.promptTxt.gameObject.SetActive(true);
        // ToastManager.Instance.ShowToast(toastMsg);
    }

    /// <summary>
    /// 
    /// </summary>
    // private void OnInitSuccess(InitSuccessArgs info)
    // {
    //     RealName.FetchDeviceRealName();

    //     string newwork = "";
    //     if (Application.internetReachability == NetworkReachability.NotReachable)
    //         newwork = "不可用";
    //     else if (Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork)
    //         newwork = "4G/5G";
    //     else if (Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork)
    //         newwork = "WIFI";

    //     this.OnEventAdButtonClick(info.InstallID, "loading", newwork);
    // }
    /// <summary>
    /// 认证成功 返回用户是否成年
    /// </summary>
    // private void OnRealNameSuccess(bool isAdult, LGRealNameRewardInfo rewardInfo)
    // {
    //     Debug.Log("认证成功 返回用户是否成年");
    //     this.OnLoadScenes();
    // }
    /// <summary>
    /// 设备实名信息查询
    /// </summary>
    private void OnCheckDeviceRealNameSuccess(bool isAdult, bool isAdult2)
    {
        Debug.Log(isAdult + "实名信息" + isAdult2);
        this.OnLoadScenes();
        //   ToastManager.Instance.ShowToast(msg);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCheckDeviceRealNameFail(int isAdult, string isAdult2)
    {
        Debug.Log(isAdult + "设备实名失败" + isAdult2);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnLoadScenes()
    {
        if (this.isStart)
        {
            return;
        }
        this.isStart = true;
        
        // 确保DataReportMgr已初始化（可能在MgrCenter.Init之前调用）
        if (DataReportMgr.Instance != null && !DataReportMgr.Instance.IsInitialized())
        {
            // 统一通过 EnsureInitialized，避免重复初始化 & 保证后续上报都发生在初始化之后
            DataReportMgr.Instance.EnsureInitialized(debug: true);
        }
        
        // 上报：全体加载开始
        if (DataReportMgr.Instance != null)
        {
            DataReportMgr.Instance.TrackEvent("all_xinjiazai1");
        }
        
        // 判断是否是新手（首次进入游戏）
        bool isNewbie = false;
        try
        {
            if (GameData.Instance != null && GameData.Instance.playerVO != null)
            {
                // 通过GuideId判断：如果GuideId是StartId或小于ID_20001，认为是新手
                int guideId = GameData.Instance.playerVO.GuideId;
                isNewbie = (guideId == 0 || guideId == (int)EGuideId.StartId || guideId < (int)EGuideId.ID_20001);
            }
        }
        catch { }
        
        // 上报：新手开始加载
        if (isNewbie && DataReportMgr.Instance != null)
        {
            DataReportMgr.Instance.TrackEvent("xs_xinjiazail");
        }
        
        StartCoroutine(LoadScenes());
        startTime = Time.time;
    }
    IEnumerator LoadScenes()
    {
        int displayProgress = 0;
        int lastTargetPercent = 0;
        float progressUiReadyAt = Time.realtimeSinceStartup + Mathf.Max(0f, progressStartDelaySeconds);

        // 1) 场景异步加载（真实进度：async.progress 0~0.9）
        async = SceneManager.LoadSceneAsync(1);
        async.allowSceneActivation = false;

        // 1.5) Resources 预热（主界面 prefab，避免进入主界面时同步 Resources.Load 卡顿）
        bool enableResWarm = enableResourcesPrewarm && resourcesPrefabsToPrewarm != null && resourcesPrefabsToPrewarm.Count > 0;
        int resWarmTotal = enableResWarm ? resourcesPrefabsToPrewarm.Count : 0;
        int resWarmDone = 0;
        ResourceRequest resReq = null;
        string resCurrentKey = null;
        float resWarmStartTs = Time.realtimeSinceStartup;

        // 2) Addressables：全量预下载（真实进度：Catalog/Size/Download 的 handle）
        //    - 前台模式：参与进度条 & 阻塞切场（保证进游戏前缓存就绪）
        //    - 后台模式：静默下载，不阻塞切场（避免 Loading 过长；后续预加载用 GetDownloadSizeAsync 命中缓存跳过下载）
        PreDownloadStage stage = PreDownloadStage.None;
        bool enablePreDownload = enableCdnPreDownload && !string.IsNullOrEmpty(cdnAllLabel);
        bool backgroundMode = enablePreDownload && cdnPreDownloadInBackground;

        // 2.0) 战斗基础单位（蓝色默认解锁）：后台启动下载，并在切场前“尽量等待一小段时间”
        bool enableBlueDefault = enableBlueDefaultUnitsPredownloadInLoading && !string.IsNullOrEmpty(blueDefaultUnitsLabel);
        float blueDefaultStartTs = Time.realtimeSinceStartup;
        if (enableBlueDefault)
        {
            // 静默下载：失败也会退避重试；这里只启动，不致命不弹窗
            StartCoroutine(ResMgr.Instance.StartCdnPredownloadLabelOnce(blueDefaultUnitsLabel, onProgress: null, fatalOnFailure: false, owner: this));
        }

        AsyncOperationHandle<List<string>> checkHandle = default;
        AsyncOperationHandle updateHandle = default;
        AsyncOperationHandle<long> sizeHandle = default;
        AsyncOperationHandle downloadHandle = default;

        List<string> catalogsToUpdate = null;
        long bytesToDownload = -1;
        bool downloadFailed = false;
        bool fatalRestartRequired = false;
        bool fatalPromptShown = false;
        int downloadInvalidHandleAttempts = 0;

        if (!enablePreDownload)
        {
            stage = PreDownloadStage.Skipped;
        }
        else if (backgroundMode)
        {
            // 后台静默下载：不参与 progress，不阻塞切场
            // 仍保持“Catalog 可能更新”的逻辑：在后台协程中做检查/更新，然后启动一次 DownloadDependencies(label)
            StartCoroutine(CdnPredownloadBackgroundFlow());
            stage = PreDownloadStage.Skipped;
        }
        else
        {
            stage = updateCatalogBeforeDownload ? PreDownloadStage.CheckCatalog : PreDownloadStage.GetSize;
        }

        // 合并进度：场景加载 + 资源预下载（两者都完成才允许切场）
        // 权重策略：
        // - 在不知道是否需要下载之前，预下载权重先给一个较小值，避免“算大小阶段”把进度条拉得过高
        // - 一旦确认 bytesToDownload > 0，则提升预下载权重，让进度更贴近实际等待来源（资源下载）
        while (true)
        {
            float sceneP = 0f;
            bool sceneReady = false;
            if (async != null)
            {
                // async.progress 最大到 0.9f，0.9f 表示场景已加载完成（等待 allowSceneActivation）
                // - 真实模式：保持 0~0.9 的真实进度，让进度条“每加载一部分就涨一部分”，最后在 ready 时跳到 100%
                // - 体验模式：归一化到 0~1，方便平滑/补齐
                // 兼容：部分平台/编辑器环境下 progress 可能长期停在 0.899999...，
                // 用一个小 epsilon 避免永远等不到 >=0.9f 导致 Loading 卡死。
                sceneReady = async.progress >= 0.899f;
                if (useRealProgress)
                    sceneP = Mathf.Clamp01(async.progress);          // 0~0.9
                else
                    sceneP = Mathf.Clamp01(async.progress / 0.9f);   // 0~1
            }

            // 2.1) 预下载状态机推进（每帧推进一点，不阻塞进度刷新）
            if (enablePreDownload && !backgroundMode && stage != PreDownloadStage.Done && stage != PreDownloadStage.Skipped)
            {
                switch (stage)
                {
                    case PreDownloadStage.CheckCatalog:
                    {
                        if (!checkHandle.IsValid())
                        {
                            try { checkHandle = Addressables.CheckForCatalogUpdates(false); }
                            catch { checkHandle = default; }
                            if (!checkHandle.IsValid())
                            {
                                // 获取句柄失败，直接降级跳过更新
                                stage = PreDownloadStage.GetSize;
                                break;
                            }
                        }

                        if (checkHandle.IsDone)
                        {
                            catalogsToUpdate = null;
                            if (checkHandle.Status == AsyncOperationStatus.Succeeded && checkHandle.Result != null && checkHandle.Result.Count > 0)
                            {
                                catalogsToUpdate = new List<string>(checkHandle.Result);
                            }
                            Addressables.Release(checkHandle);
                            checkHandle = default;
                            stage = (catalogsToUpdate != null && catalogsToUpdate.Count > 0) ? PreDownloadStage.UpdateCatalog : PreDownloadStage.GetSize;
                        }
                        break;
                    }
                    case PreDownloadStage.UpdateCatalog:
                    {
                        if (!updateHandle.IsValid())
                        {
                            try { updateHandle = Addressables.UpdateCatalogs(catalogsToUpdate, false); }
                            catch { updateHandle = default; }
                            if (!updateHandle.IsValid())
                            {
                                // 降级：更新失败不阻断
                                stage = PreDownloadStage.GetSize;
                                break;
                            }
                        }

                        if (updateHandle.IsDone)
                        {
                            // 更新失败也不阻断，只记录
                            if (updateHandle.Status != AsyncOperationStatus.Succeeded)
                            {
                                Debug.LogWarning($"[Loading] UpdateCatalogs 失败: status={updateHandle.Status}, err={updateHandle.OperationException}，将继续后续流程。");
                            }
                            Addressables.Release(updateHandle);
                            updateHandle = default;
                            stage = PreDownloadStage.GetSize;
                        }
                        break;
                    }
                    case PreDownloadStage.GetSize:
                    {
                        if (!sizeHandle.IsValid())
                        {
                            try { sizeHandle = Addressables.GetDownloadSizeAsync(cdnAllLabel); }
                            catch { sizeHandle = default; }
                            if (!sizeHandle.IsValid())
                            {
                                // 算大小失败：降级认为无需下载，避免卡死
                                bytesToDownload = 0;
                                stage = PreDownloadStage.Done;
                                break;
                            }
                        }

                        if (sizeHandle.IsDone)
                        {
                            bytesToDownload = -1;
                            if (sizeHandle.Status == AsyncOperationStatus.Succeeded)
                            {
                                bytesToDownload = sizeHandle.Result;
                            }
                            Addressables.Release(sizeHandle);
                            sizeHandle = default;

                            if (bytesToDownload <= 0)
                            {
                                stage = PreDownloadStage.Done;
                            }
                            else
                            {
                                stage = PreDownloadStage.Download;
                            }
                        }
                        break;
                    }
                    case PreDownloadStage.Download:
                    {
                        if (!downloadHandle.IsValid())
                        {
                            // 兜底：invalid handle 时等待一帧重试一次
                            if (downloadInvalidHandleAttempts >= 2)
                            {
                                Debug.LogError("[Loading] DownloadDependenciesAsync 返回无效 handle（invalid operation handle），已跳过预下载。");
                                downloadFailed = true;
                                // 如果明确需要下载（bytesToDownload>0），这里视为致命失败：必须重启
                                if (bytesToDownload > 0) fatalRestartRequired = true;
                                stage = PreDownloadStage.Done;
                                break;
                            }
                            downloadInvalidHandleAttempts++;

                            try { downloadHandle = Addressables.DownloadDependenciesAsync(cdnAllLabel, false); }
                            catch { downloadHandle = default; }
                            // 若这帧仍 invalid，下帧再尝试（不阻塞）
                            break;
                        }

                        if (downloadHandle.IsDone)
                        {
                            if (downloadHandle.Status != AsyncOperationStatus.Succeeded)
                            {
                                downloadFailed = true;
                                Debug.LogError($"[Loading] CDN 预下载失败: status={downloadHandle.Status}, err={downloadHandle.OperationException}。");
                                if (bytesToDownload > 0) fatalRestartRequired = true;
                            }
                            Addressables.Release(downloadHandle);
                            downloadHandle = default;
                            stage = PreDownloadStage.Done;
                        }
                        break;
                    }
                }
            }

            // 2.x) Resources 预热推进（每帧最多完成一个 key，不阻塞 UI）
            float resWarmP = 1f;
            if (enableResWarm && resWarmTotal > 0)
            {
                // 若当前没有在加载，启动下一个
                if (resReq == null && resWarmDone < resWarmTotal)
                {
                    resCurrentKey = resourcesPrefabsToPrewarm[resWarmDone];
                    if (string.IsNullOrEmpty(resCurrentKey) || ResMgr.Instance.HasAssetCache(resCurrentKey))
                    {
                        resWarmDone++;
                        resCurrentKey = null;
                    }
                    else
                    {
                        resReq = Resources.LoadAsync<GameObject>(resCurrentKey);
                    }
                }

                // 处理当前请求完成
                if (resReq != null && resReq.isDone)
                {
                    var obj = resReq.asset;
                    if (obj != null && !string.IsNullOrEmpty(resCurrentKey))
                    {
                        ResMgr.Instance.SetAssetCache(resCurrentKey, obj, ResMgr.ResAssetSource.Resources);
                    }
                    resReq = null;
                    resCurrentKey = null;
                    resWarmDone++;
                }

                float inflight = (resReq != null) ? Mathf.Clamp01(resReq.progress) : 0f;
                resWarmP = (resWarmTotal > 0) ? Mathf.Clamp01(((float)resWarmDone + inflight) / resWarmTotal) : 1f;
            }
            bool resWarmReady = true;
            if (enableResWarm && resWarmTotal > 0)
            {
                // 兜底：防止 Resources.LoadAsync 在极端情况下导致 Loading 永远等不到完成
                float elapsed = Time.realtimeSinceStartup - resWarmStartTs;
                bool timeout = elapsed >= Mathf.Max(0f, maxResourcesPrewarmBlockSeconds);
                resWarmReady = (resWarmDone >= resWarmTotal) || timeout;
            }

            // 2.y) 蓝色方默认解锁单位：下载就绪判定（带超时兜底）
            bool blueDefaultReady = true;
            float blueDefaultP = 1f;
            if (enableBlueDefault)
            {
                blueDefaultReady = ResMgr.Instance.IsCdnPredownloadSucceeded(blueDefaultUnitsLabel);
                if (!blueDefaultReady)
                {
                    float elapsed = Time.realtimeSinceStartup - blueDefaultStartTs;
                    if (elapsed >= Mathf.Max(0f, maxBlueDefaultUnitsBlockSeconds))
                    {
                        blueDefaultReady = true;
                    }
                }
                blueDefaultP = blueDefaultReady ? 1f : 0f;
            }

            // 2.2) 计算“预下载整体进度”（把 Catalog/Size/Download 映射到 0~1）
            float predownloadP = 1f;
            string stageText = "";
            if (!enablePreDownload || stage == PreDownloadStage.Skipped || backgroundMode)
            {
                predownloadP = 1f;
                stageText = (!blueDefaultReady && enableBlueDefault) ? "下载战斗基础资源..." : "加载场景...";
            }
            else
            {
                switch (stage)
                {
                    case PreDownloadStage.CheckCatalog:
                        stageText = "检查资源目录...";
                        predownloadP = 0.00f + 0.05f * (checkHandle.IsValid() ? Mathf.Clamp01(checkHandle.PercentComplete) : 0f);
                        break;
                    case PreDownloadStage.UpdateCatalog:
                        stageText = "更新资源目录...";
                        predownloadP = 0.05f + 0.05f * (updateHandle.IsValid() ? Mathf.Clamp01(updateHandle.PercentComplete) : 0f);
                        break;
                    case PreDownloadStage.GetSize:
                        stageText = "计算下载大小...";
                        predownloadP = 0.10f + 0.05f * (sizeHandle.IsValid() ? Mathf.Clamp01(sizeHandle.PercentComplete) : 0f);
                        break;
                    case PreDownloadStage.Download:
                    {
                        stageText = "下载资源...";
                        float d = 0f;
                        if (downloadHandle.IsValid())
                        {
                            // 优先按“真实字节”计算；若运行时不支持 GetDownloadStatus，则回退到 PercentComplete
                            try
                            {
                                var st = downloadHandle.GetDownloadStatus();
                                if (st.TotalBytes > 0)
                                {
                                    d = Mathf.Clamp01((float)st.DownloadedBytes / st.TotalBytes);
                                }
                                else
                                {
                                    d = Mathf.Clamp01(downloadHandle.PercentComplete);
                                }
                            }
                            catch
                            {
                                d = Mathf.Clamp01(downloadHandle.PercentComplete);
                            }
                        }
                        predownloadP = 0.15f + 0.85f * d;
                        break;
                    }
                    case PreDownloadStage.Done:
                        stageText = downloadFailed ? "下载失败（将继续进入游戏）..." : "预下载完成...";
                        predownloadP = 1f;
                        break;
                }
            }

            // 3) 合并进度（动态权重更贴近真实等待来源）
            float resourcesWeight = enableResWarm ? 0.08f : 0f; // 保守：占比小，避免把总进度过多“绑死”在 Resources 上
            float blueDefaultWeight = enableBlueDefault ? 0.10f : 0f; // 小权重：只体现“尽量等待”，避免 Loading 过长
            float downloadWeight = 0f;
            if (!enablePreDownload)
            {
                downloadWeight = 0f;
            }
            else
            {
                // 未知/无需下载：占比小；需要下载：占比大
                downloadWeight = (backgroundMode ? 0f : ((bytesToDownload > 0) ? 0.70f : 0.15f));
            }
            // scene + download 分配剩余权重
            float remainWeight = Mathf.Clamp01(1f - resourcesWeight - blueDefaultWeight);
            float sceneWeight = remainWeight - (downloadWeight * remainWeight);
            float dlWeight = downloadWeight * remainWeight;

            float total = Mathf.Clamp01(sceneP * sceneWeight + predownloadP * dlWeight + resWarmP * resourcesWeight + blueDefaultP * blueDefaultWeight);
            // 真实模式：当“场景已加载完成 + 预下载完成”时，才到 100%
            if (useRealProgress && sceneReady && predownloadP >= 1f && resWarmReady && blueDefaultReady)
            {
                total = 1f;
            }
            int targetPercent = Mathf.Clamp(Mathf.RoundToInt(total * 100f), 0, 100);
            // 防止阶段切换/权重变化导致目标进度回退
            if (targetPercent < lastTargetPercent) targetPercent = lastTargetPercent;
            lastTargetPercent = targetPercent;

            // 4) 显示进度：先保证首帧为 0%，之后平滑追赶真实进度且绝不超前。
            if (Time.realtimeSinceStartup < progressUiReadyAt)
            {
                displayProgress = 0;
            }
            else if (displayProgress < targetPercent)
            {
                int step = Mathf.Max(1, Mathf.RoundToInt(progressRisePercentPerSecond * Time.unscaledDeltaTime));
                displayProgress = Mathf.Min(targetPercent, displayProgress + step);
            }

            // 写入统一字段，供 UI/调试复用
            progress = displayProgress;

            if (m_pProgress != null) m_pProgress.value = progress;
            if (this.t_pProgress != null)
            {
                if (!string.IsNullOrEmpty(stageText))
                    this.t_pProgress.text = $"{stageText} {progress}%";
                else
                    this.t_pProgress.text = "Loading... " + progress + "%";
            }

            // 5) Addressables “必须下载但失败” → 原生弹窗要求重启（不依赖 Unity UI）
            if (!backgroundMode && fatalRestartRequired && !fatalPromptShown)
            {
                fatalPromptShown = true;
                PlatformMgr.Instance.RequireRestartForAddressablesFailure(
                    $"Loading 预下载失败 label={cdnAllLabel}, bytesToDownload={bytesToDownload}");
            }

            // 两个都完成才继续
            if ((useRealProgress ? sceneReady : (sceneP >= 1f)) && predownloadP >= 1f && resWarmReady && blueDefaultReady && displayProgress >= targetPercent)
            {
                break;
            }

            yield return null;
        }

        // 5) 最短展示时间：
        // - 真实模式：不做人为等待/补齐（否则就不“真实”了）
        // - 体验模式：允许等待到 minLoadingSeconds，并在等待期间把进度补齐到 100%
        float temp = Time.time - startTime;
        float remain = Mathf.Max(0f, minLoadingSeconds - temp);
        if (!useRealProgress && remain > 0.01f)
        {
            int startP = Mathf.Clamp(progress, 0, 100);
            float t0 = Time.time;
            while (Time.time - t0 < remain)
            {
                float u = Mathf.Clamp01((Time.time - t0) / remain);
                progress = Mathf.RoundToInt(Mathf.Lerp(startP, 100f, u));
                if (m_pProgress != null) m_pProgress.value = progress;
                if (t_pProgress != null) t_pProgress.text = $"加载完成... {progress}%";
                yield return null;
            }
            progress = 100;
            if (m_pProgress != null) m_pProgress.value = progress;
            if (t_pProgress != null) t_pProgress.text = $"加载完成... {progress}%";
            yield return null;
        }

        // 标记场景正在切换，停止FixedUpdate的执行
        isSceneSwitching = true;
        
        // 判断是否是新手（首次进入游戏）
        bool isNewbie = false;
        try
        {
            if (GameData.Instance != null && GameData.Instance.playerVO != null)
            {
                int guideId = GameData.Instance.playerVO.GuideId;
                isNewbie = (guideId == 0 || guideId == (int)EGuideId.StartId || guideId < (int)EGuideId.ID_20001);
            }
        }
        catch { }
        
        // 上报：新手加载完成
        if (isNewbie && DataReportMgr.Instance != null)
        {
            DataReportMgr.Instance.TrackEvent("xs_xinjiazai2");
        }
        
        // 上报：全体加载完成
        if (DataReportMgr.Instance != null)
        {
            DataReportMgr.Instance.TrackEvent("all_xinjiazai2");
        }
        
        async.allowSceneActivation = true;

        // SceneManager.UnloadSceneAsync("Loading");

    }

    private IEnumerator CdnPredownloadBackgroundFlow()
    {
        // 1) Catalog 检查/更新（失败不阻断）
        if (updateCatalogBeforeDownload)
        {
            AsyncOperationHandle<List<string>> check = default;
            try { check = Addressables.CheckForCatalogUpdates(false); } catch { check = default; }
            if (check.IsValid())
            {
                yield return check;
                List<string> toUpdate = null;
                if (check.Status == AsyncOperationStatus.Succeeded && check.Result != null && check.Result.Count > 0)
                    toUpdate = new List<string>(check.Result);
                Addressables.Release(check);

                if (toUpdate != null && toUpdate.Count > 0)
                {
                    AsyncOperationHandle upd = default;
                    try { upd = Addressables.UpdateCatalogs(toUpdate, false); } catch { upd = default; }
                    if (upd.IsValid())
                    {
                        yield return upd;
                        if (upd.Status != AsyncOperationStatus.Succeeded)
                            Debug.LogWarning($"[Loading] 后台 UpdateCatalogs 失败: status={upd.Status}, err={upd.OperationException}");
                        Addressables.Release(upd);
                    }
                }
            }
        }

        // 2) 启动一次 label 依赖预下载（静默，不致命）
        yield return ResMgr.Instance.StartCdnPredownloadLabelOnce(cdnAllLabel, onProgress: null, fatalOnFailure: false, owner: this);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ResMgr.Instance.CancelCdnPredownloads(this);
    }
    /// <summary>
    ///
    /// </summary>
    // private void Update()
    void FixedUpdate()
    {
        // 如果场景正在切换或loadingBox已被销毁，则不再执行旋转
        if (isSceneSwitching || this.loadingBox == null)
        {
            return;
        }
        this.loadingBox.Rotate(new Vector3(0, 0, 360 * Time.fixedDeltaTime), Space.World);
        // this.loadingBox.Rotate = new Vector3(0, 0, 360f * Time.fixedDeltaTime);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAge()
    {
        string url = "Loading/AgeTipsUI";
        GameObject obj = UIMgr.Instance.ShowItem(UIMgr.URL_UI + url, this.canvasUI);

        AgeTipsView view = obj.AddComponent<AgeTipsView>();
        view.Init();
        view.Show();
    }

    public void OnEventAdButtonClick(string initid, string initname, string network)
    {
        string jsonStr = "{" +
           "\"initid\":" + initid +
           "\",initname\":" + initname +
             ",\"network\":" + network +
             "}";
        this.OnEventV3("ohayoo_game_init", jsonStr);
    }
    //埋点上报
    private void OnEventV3(string label, string paramJson)
    {
        // SDK预置游戏埋点 进行任务
        // LGSDKCore.AppLogService.OnEventV3(label, paramJson);
    }
}
