using System.Collections;
using Game.Com.Network;
using UnityEngine;

public class Main : MonoBehaviour
{
    public bool gameDebug = true;
    public bool game1080;
    public string version = "24082101";
    // public bool isErase;

    [Header("后台预热（UI：先下载依赖，再延迟加载到缓存）")]
    [Tooltip("是否在进入主界面后立即下载商店/士兵/宝石 UI 依赖。小游戏默认关闭，避免冷启并发下载与解压的内存峰值。")]
    public bool enableUiDependencyPrewarmInBackground = false;

    [Tooltip("是否在进入主界面后，后台对商店/士兵 UI 进行 Load 预热（LoadAssetAsync，不实例化）。")]
    public bool enableUiLoadPrewarmInBackground = false;

    [Tooltip("后台 Load 预热延迟秒数（建议 0.5~3，避免抢主界面首帧）。")]
    public float uiLoadPrewarmDelaySeconds = 1.0f;

    public void Awake()
    {
        // Screen.SetResolution(1080, 1920, false);
        Debug.Log("Main");
        // Inspector switch remains available in Editor/Development builds, while release players never enable
        // LoggerManager's per-log stack processing and synchronous file writes.
        GameConfig.gameDebug = this.gameDebug && Debug.isDebugBuild;
        GameConfig.game1080 = this.game1080;
        // if (this.game1080)
        {
            this.ScreeneResolution();
        }
        //demo就是发布时填写的文件名
        // UIPackage.AddPackage("demo");
        //如果在子目录下
        // UIPackage.AddPackage("路径/demo");
        //如果不放到Resources或者其子目录下，可以传入全路径，但这种方法只能在Editor里使用
        // UIPackage.AddPackage("Assets/SomePath/Package1");

        // end
        // 初始化游戏逻辑
        // this.gameObject.AddComponent<GameApp>().Init();
        // Debug.Log(Mathf.Pow(1.04f, 0));
        // int[] a = new int[3] { 2, 4, 1 };
        // int[] b = new int[3] { 3, 7, 6 };
        // List<int> c = new List<int>();
        // c.AddRange(a);
        // c.AddRange(b);
        // c.RemoveAt(0);
        // for (int i = 0; i < c.Count; i++)
        // {
        //     Debug.Log(c[i]);
        // }

    }

    void Start()
    {
        // 延迟初始化，避免在场景切换的同一帧执行耗时操作导致Unity卡死
        StartCoroutine(InitGame());
    }
    
    IEnumerator InitGame()
    {
        // 等待足够时间，确保场景切换和UnloadUnusedAssets完成
        // 这是为了避免Addressables WaitForCompletion死锁问题
        // 场景切换后，SceneManager需要时间完成UnloadUnusedAssets
        // 如果此时调用WaitForCompletion会阻塞主线程，导致死锁
        // 等待0.1秒确保SceneManager完成场景卸载和资源清理
        yield return new WaitForSecondsRealtime(0.1f);
        
        //  检车资源更新与热更
        //   end
        GameApp.Instance.Init();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log("[Startup] GameApp initialization complete.");
#endif
        // end

        // WebSocket 连接 + 平台登录（失败仅打日志，不阻塞后续进主界面）
        yield return LoginService.Instance.LoginCoroutine();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log("[Startup] Login coroutine complete; scheduling Main entry.");
#endif

        // 先进入游戏（尽快显示主界面），避免“商城预热/下载”阻塞 MainUI 展示
        StartCoroutine(EnterGame());

        if (LoginService.SkipNetworkLogin)
        {
            StartCoroutine(LoginService.Instance.FetchWeChatOpenIdForTencentAdsCoroutine());
        }

        if (enableUiDependencyPrewarmInBackground)
        {
            // Opt-in only: dependency downloads/decompression can overlap the mini-game cold-start peak.
            StartCoroutine(ResMgr.Instance.PrewarmAddressables(
                new[] { "Prefab/Main/MainShopUI" },
                onProgress: null,
                downloadDependencies: true,
                loadAssets: false,
                fatalOnFailure: false));

            StartCoroutine(ResMgr.Instance.PrewarmAddressables(
                new[]
                {
                    "Prefab/Main/Unit/MainSoliderUI",
                    "Prefab/Main/Unit/MainSoliderItemUI",
                    "Prefab/Main/Unit/MainUnlockSoliderUI",
                    "Prefab/Main/Unit/MainSoliderInfoUI",
                    "Prefab/Main/Unit/changeSoliderUI",
                },
                onProgress: null,
                downloadDependencies: true,
                loadAssets: false,
                fatalOnFailure: false));

            StartCoroutine(ResMgr.Instance.PrewarmAddressables(
                GemAddressables.AllKeys,
                onProgress: null,
                downloadDependencies: true,
                loadAssets: false,
                fatalOnFailure: false));
        }

        // （可选）后台 Load 预热：把 prefab Load 到内存并写入 ResMgr 缓存，避免首次打开页面时卡顿。
        if (enableUiLoadPrewarmInBackground)
        {
            StartCoroutine(LoadPrewarmUiAfterDelay());
        }

        // if (this.gameDebug)
        {
            // GameConfig.Instance.InitFps(this.gameObject.GetComponent<FPS>(), true);
            GameConfig.Instance.config.version = this.version;
            GameConfig.Instance.config.isDebug = GameConfig.gameDebug;
        }

        // 再等待一帧，让初始化完成
        yield return null;

        // 这里不再等待/重复进入游戏（已在上面 StartCoroutine(EnterGame) 提前触发）
    }
    /// <summary>
    /// 
    /// </summary>
    IEnumerator EnterGame()
    {
        // Startup must advance even when the Editor is showing the Scene tab.
        // WaitForEndOfFrame depends on Game-view rendering in the Editor.
        yield return null;

        // Loading -> Main 过渡兜底：
        // 如果主界面还未创建/显示，先显示全屏加载覆盖，避免出现“黑一下/空一下”的感觉。
        // 注意：这里在调用 EnterGame 前先 Show，并 yield 一帧让 Overlay 先渲染出来，
        // 这样即使 EnterGame 内部有较重的同步初始化/实例化，也不会让玩家看到空白。
        bool shown = false;
        try
        {
            bool mainShown = false;
            try { mainShown = PanelMgr.Instance != null && PanelMgr.Instance.HasPanel(PanelId.Main); } catch { mainShown = false; }
            if (!mainShown)
            {
                shown = true;
                FullScreenLoadingOverlay.Show("进入主界面...", blockRaycasts: false);
                yield return null; // 先渲染一帧 Overlay
            }

        GameApp.Instance.EnterGame();

            // 关键：不要立刻 Hide。等待主界面真正显示出来（或超时），避免“看起来没显示”的体感。
            if (shown)
            {
                const float TIMEOUT = 8f;
                float t0 = Time.realtimeSinceStartup;
                bool mainReady = false;
                while (Time.realtimeSinceStartup - t0 < TIMEOUT)
                {
                    try { mainReady = PanelMgr.Instance != null && PanelMgr.Instance.HasPanel(PanelId.Main); } catch { mainReady = false; }
                    if (mainReady) break;
                    yield return null;
                }
                if (!mainReady)
                {
                    Debug.LogWarning($"[Startup] Main panel has not opened after {TIMEOUT}s; " +
                        $"sdkLaunchOptionsReady={DouyinSDKMgr.Instance.IsFeedLaunchOptionsReady}, " +
                        $"feedLaunch={DouyinSDKMgr.Instance.IsFeedDirectPlayLaunch}. " +
                        "Startup is still pending; inspect the preceding [Startup] stage logs.");
                }
            }
        }
        finally
        {
            if (shown)
            {
                FullScreenLoadingOverlay.Hide();
            }
        }

        float analyticsDeadline = Time.realtimeSinceStartup + 30f;
        while (PanelMgr.Instance == null || !PanelMgr.Instance.HasPanel(PanelId.Main))
        {
            if (Time.realtimeSinceStartup >= analyticsDeadline) yield break;
            yield return null;
        }
        yield return new WaitForEndOfFrame();
        TencentAdsMgr.Instance.TrackLoadFinish();

    }

    private IEnumerator LoadPrewarmUiAfterDelay()
    {
        // 让主界面先出来，再慢慢预热（避免抢首帧）
        float delay = Mathf.Max(0f, uiLoadPrewarmDelaySeconds);
        if (delay > 0.001f)
            yield return new WaitForSecondsRealtime(delay);
        else
            yield return null;

        // 这里用 GetOrLoadAddressableAsync：会把加载结果写入 ResMgr 缓存（后续 UIMgr.ShowItem 同步命中）
        // 注意：若你尚未把士兵/商店迁到 Addressables，这里在 Editor 可能会命中 Resources.Load（开发期正常）。
        yield return StartCoroutine(LoadPrewarmOne("Prefab/Main/MainShopUI"));

        yield return StartCoroutine(LoadPrewarmOne("Prefab/Main/Unit/MainSoliderUI"));
        yield return StartCoroutine(LoadPrewarmOne("Prefab/Main/Unit/MainSoliderItemUI"));
        yield return StartCoroutine(LoadPrewarmOne("Prefab/Main/Unit/MainUnlockSoliderUI"));
        yield return StartCoroutine(LoadPrewarmOne("Prefab/Main/Unit/MainSoliderInfoUI"));

        for (int i = 0; i < GemAddressables.AllKeys.Length; i++)
            yield return StartCoroutine(LoadPrewarmOne(GemAddressables.AllKeys[i]));
    }

    private IEnumerator LoadPrewarmOne(string key)
    {
        var t = ResMgr.Instance.GetOrLoadAddressableAsync<GameObject>(key);
        while (t != null && !t.IsCompleted)
            yield return null;
        // 给主线程一点喘息空间：避免连续多个 prefab 同帧完成导致尖刺
        yield return null;
    }


    private void ScreeneResolution()
    {
        //想要的 宽比
        float ScaleWithWidth = 4f;
        //想要的 高比
        float ScaleWithHight = 5f;

        Camera MAIN_CAMERA = GetComponent<Camera>();

        float screenWidth = Screen.width;
        float screenheight = Screen.height;

        float widthShoudSize = screenheight / ScaleWithHight * ScaleWithWidth;
        float heightShoudSize = screenWidth / ScaleWithWidth * ScaleWithHight;

        float rectwidth = widthShoudSize / screenWidth;
        float rectHight = heightShoudSize / screenheight;

        // if (Screen.width <= Screen.height)
        //     MAIN_CAMERA.rect = new Rect(0, (1f - rectHight) / 2f, 1, rectHight);
        // else
        //     MAIN_CAMERA.rect = new Rect((1f - rectwidth) / 2f, 0, rectwidth, 1);
    }
}
