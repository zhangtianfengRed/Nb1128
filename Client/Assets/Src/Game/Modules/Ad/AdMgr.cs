using System;
using System.Collections.Generic;
using UnityEngine;

#if DOUYIN_MINIGAME
using TTSDK;
#endif

public class AdMgr : BaseMgr<AdMgr>, IMgr
{
#if UNITY_WEBGL && !UNITY_EDITOR
    internal TapTapAdWrapper TapTapBanner => platformWrapper as TapTapAdWrapper;
#endif
    private IAdPlatformWrapper platformWrapper;
    private const string PREF_KEY_REWARDED_ID_EDITOR = "douyin_ad_rewarded_id";
    private const string DEFAULT_REWARDED_ID_EDITOR = "2kdb5e0iljdepetmov";

    // 防重入（业务级）：遮罩不一定拦截点击（例如微信容器），因此这里必须额外锁定，避免用户连点触发多个广告流程。
    private bool rewardedInFlight = false;
    private bool interstitialInFlight = false;

    /// <summary>
    /// 广告拉起期间的全屏遮罩（阻挡操作）：
    /// - 在调用平台 Show/Load 的异步阶段展示 “加载广告中...”
    /// - 使用 token + 超时兜底，避免遮罩卡死/重复 Hide 破坏其他流程的 overlay 计数
    /// </summary>
    // 注意：这里的遮罩覆盖范围可能包含“广告播放中”（尤其是微信/抖音会直接盖住Unity画面）。
    // 激励视频通常 30s+，因此超时必须足够长；超时仅用于“关闭遮罩防卡死”，不能阻断最终发奖回调。
    private const float AD_LOADING_TIMEOUT_SECONDS = 180f;
    private int adLoadingTokenSeed = 0;
    private readonly System.Collections.Generic.Dictionary<int, TimeTaskDelegate> adLoadingTimeoutTaskByToken
        = new System.Collections.Generic.Dictionary<int, TimeTaskDelegate>();

    private void AbortAllPendingAdMasks(string reason)
    {
        if (adLoadingTimeoutTaskByToken.Count <= 0) return;

        // 清理所有 pending 的超时任务，避免晚到回调二次 Hide 影响 refCount。
        try
        {
            foreach (var kv in adLoadingTimeoutTaskByToken)
            {
                try { TimeManager.Instance?.RemoveLoop(kv.Value); } catch { }
            }
        }
        catch { }

        adLoadingTimeoutTaskByToken.Clear();

        // 兜底：若遮罩 refCount 已错乱（例如 SDK 回调丢失导致 Show/Hide 不对称），强制清零，避免“加载广告中...”永久残留
        FullScreenLoadingOverlay.ForceHideAll();
        Debug.LogWarning($"[AdMgr] 已强制清理所有广告遮罩/超时任务。reason={reason}");
    }

    private int BeginAdLoadingMask(string message, bool blockRaycasts, Action onTimeout = null)
    {
        // 防重入：若上一次广告流程异常（回调丢失/崩溃）导致仍有 pending token，先清理，避免 refCount 越积越大
        if (adLoadingTimeoutTaskByToken.Count > 0)
        {
            AbortAllPendingAdMasks("BeginAdLoadingMask while previous pending");
        }

        FullScreenLoadingOverlay.Show(string.IsNullOrEmpty(message) ? "加载广告中..." : message, blockRaycasts: blockRaycasts);

        int token = ++adLoadingTokenSeed;

        // TimeManager 可能在非常早期尚未初始化：没有超时兜底也不影响主流程
        if (TimeManager.Instance == null)
        {
            return token;
        }

        TimeTaskDelegate timeoutTask = null;
        timeoutTask = () =>
        {
            // 若已被正常结束（成功/失败），则忽略
            if (!adLoadingTimeoutTaskByToken.ContainsKey(token))
            {
                return;
            }

            adLoadingTimeoutTaskByToken.Remove(token);
            FullScreenLoadingOverlay.Hide();
            Debug.LogWarning($"[AdMgr] 广告拉起超时（>{AD_LOADING_TIMEOUT_SECONDS}s），已自动关闭遮罩 token={token}");
            onTimeout?.Invoke();
        };

        adLoadingTimeoutTaskByToken[token] = timeoutTask;
        TimeManager.Instance.OnceUnscaled(AD_LOADING_TIMEOUT_SECONDS, timeoutTask);
        return token;
    }

    /// <summary>
    /// 结束遮罩（若已超时/已结束则忽略）。
    /// 注意：遮罩结束与“业务成功/失败回调”应解耦，不能因为遮罩 token 失效而阻断发奖。
    /// </summary>
    private void TryEndAdLoadingMask(int token)
    {
        TimeTaskDelegate task;
        if (!adLoadingTimeoutTaskByToken.TryGetValue(token, out task))
        {
            return;
        }

        adLoadingTimeoutTaskByToken.Remove(token);
        try { TimeManager.Instance?.RemoveLoop(task); } catch { }

        FullScreenLoadingOverlay.Hide();
    }

    /// <summary>
    /// 广告返回后音频兜底恢复：
    /// - 一些平台/SDK 会在展示广告时把 AudioListener.pause/volume 改掉，且不会触发 Unity 的 Focus/Pause 回调
    /// - PublicScript 有 5s 轮询自检，但这里在广告回调里立刻补一次，避免“看完广告回来短时间没声/一直没声”
    /// 注意：尊重玩家的“声音开关”（isSoundClose=true 时不强行恢复音量）。
    /// </summary>
    private static void RecoverAudioAfterAd()
    {
        try
        {
            bool isSoundClose = SetUpMgr.Instance != null && SetUpMgr.Instance.data != null && SetUpMgr.Instance.data.isSoundClose;

            if (AudioListener.pause)
            {
                AudioListener.pause = false;
            }

            // 声音关闭：保持静音；声音开启：恢复到 1（项目没有音量滑杆）
            if (isSoundClose)
            {
                AudioListener.volume = 0f;
            }
            else
            {
                // 某些SDK会把volume置为0；也可能置为极小值
                if (AudioListener.volume <= 0.0001f)
                {
                    AudioListener.volume = 1f;
                }
            }

            // 事件订阅/BGM/协程宿主兜底
            if (PublicScript.Instance != null && PublicScript.Instance.soundCenter != null)
            {
                PublicScript.Instance.soundCenter.EnsureAudioAlive();
            }
            else
            {
                SoundMgr.Instance?.EnsureAudioAlive();
            }
        }
        catch
        {
            // ignore
        }
    }

    /// <summary>
    /// 业务语义的 ad_slot（用于 P8SDK.RewardedAdLog 上报）
    /// A 主界面领取金币
    /// B 广告领取每日奖励
    /// C 观看广告购买道具
    /// D 战斗内广告加速
    /// E 战斗内广告增益
    /// </summary>
    public enum AdBizSlot
    {
        Unknown = 0,
        MainGetGold = 1,      // A
        DailyReward = 2,      // B
        BuyItem = 3,          // C
        FightSpeedUp = 4,     // D
        FightBuff = 5,        // E
        FightRecruitRefresh = 8,
        FightSettlementDoubleReward = 6,
        FightSettlementWaiveFailScore = 7,
    }

    public static string ToAdSlotString(AdBizSlot slot)
    {
        switch (slot)
        {
            case AdBizSlot.MainGetGold: return "主界面领取金币";
            case AdBizSlot.DailyReward: return "广告领取每日奖励";
            case AdBizSlot.BuyItem: return "观看广告购买道具";
            case AdBizSlot.FightSpeedUp: return "战斗内广告加速";
            case AdBizSlot.FightBuff: return "战斗内广告增益";
            case AdBizSlot.FightRecruitRefresh: return "战斗招募广告刷新";
            case AdBizSlot.FightSettlementDoubleReward: return "战斗结算双倍获取";
            case AdBizSlot.FightSettlementWaiveFailScore: return "战斗结算免扣分";
            default: return "unknown";
        }
    }

    public static bool TryParseAdBizSlot(string adSlot, out AdBizSlot slot)
    {
        foreach (AdBizSlot value in Enum.GetValues(typeof(AdBizSlot)))
        {
            if (string.Equals(ToAdSlotString(value), adSlot, StringComparison.Ordinal))
            {
                slot = value;
                return true;
            }
        }

        slot = AdBizSlot.Unknown;
        return false;
    }

    public override void Init()
    {
        base.Init();
        
        // 根据平台创建对应的Wrapper
        CreatePlatformWrapper();
        
        // 初始化平台广告
        if (platformWrapper != null)
        {
            platformWrapper.Init();
        }
    }

    public override void InitData()
    {
        base.InitData();
    }

    /// <summary>
    /// 根据平台创建对应的广告Wrapper
    /// 通过编译时宏判断平台
    /// </summary>
    private void CreatePlatformWrapper()
    {
#if UNITY_EDITOR
        // Editor平台
#if USE_PC_AD_IN_EDITOR
        // 如果启用了USE_PC_AD_IN_EDITOR宏，使用PC平台
        platformWrapper = new PCAdWrapper();
        Debug.Log("[AdMgr] 使用PC平台广告Wrapper（Editor模式 - USE_PC_AD_IN_EDITOR）");
#elif DOUYIN_MINIGAME
        // 如果没有启用USE_PC_AD_IN_EDITOR，检查平台宏 - 抖音平台
        platformWrapper = new DouyinAdWrapper();
        Debug.Log("[AdMgr] 使用抖音平台广告Wrapper");
#elif WECHAT_MINIGAME
        // 如果没有启用USE_PC_AD_IN_EDITOR，检查平台宏 - 微信平台
        platformWrapper = new WXAdWrapper();
        Debug.Log("[AdMgr] 使用微信平台广告Wrapper");
#else
        // 如果没有启用USE_PC_AD_IN_EDITOR且没有设置平台宏，默认使用PC平台
        platformWrapper = new PCAdWrapper();
        Debug.Log("[AdMgr] 使用PC平台广告Wrapper");
#endif
#elif DOUYIN_MINIGAME
        // 抖音平台（非Editor）
        // WebGL但非容器环境：按PC免广告逻辑处理，避免 TT.InContainerEnv=false 导致业务失败
#if UNITY_WEBGL
        bool inDouyinContainer = false;
        try { inDouyinContainer = TT.InContainerEnv; } catch { inDouyinContainer = false; }
        if (!inDouyinContainer)
        {
            platformWrapper = new PCAdWrapper(instantSuccess: true);
            Debug.Log("[AdMgr] 抖音宏(WebGL)但非抖音容器环境：使用PC免广告Wrapper");
        }
        else
        {
            platformWrapper = new DouyinAdWrapper();
            Debug.Log("[AdMgr] 使用抖音平台广告Wrapper（容器环境）");
        }
#else
        platformWrapper = new DouyinAdWrapper();
        Debug.Log("[AdMgr] 使用抖音平台广告Wrapper");
#endif
#elif WECHAT_MINIGAME
        // 微信平台（非Editor）
        platformWrapper = new WXAdWrapper();
        Debug.Log("[AdMgr] 使用微信平台广告Wrapper");
#elif UNITY_WEBGL
        var tapTapAdConfig = Resources.Load<TextAsset>(TapTapAdWrapper.BuildConfigResource);
        if (tapTapAdConfig != null || TapTapAdWrapper.IsTapTapHost())
        {
            platformWrapper = new TapTapAdWrapper(tapTapAdConfig);
            return;
        }
        // WebGL 非容器环境：免广告直接成功（避免PC广告模拟UI在WebGL环境下干扰/阻塞）
        platformWrapper = new PCAdWrapper(instantSuccess: true);
        Debug.Log("[AdMgr] 使用PC免广告Wrapper（WebGL非容器环境）");
#elif UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX
        // Standalone平台（PC）
        platformWrapper = new PCAdWrapper();
        Debug.Log("[AdMgr] 使用PC平台广告Wrapper");
#else
        // 其他平台默认使用PC模式（用于测试）
        platformWrapper = new PCAdWrapper();
        Debug.Log("[AdMgr] 使用PC平台广告Wrapper（默认模式）");
#endif
    }

    /// <summary>
    /// 显示激励视频广告
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFailed">失败回调</param>
    public void ShowRewardedAd(Action onSuccess, Action<string> onFailed = null)
    {
        // 兼容旧调用点：未指定业务语义 ad_slot 时，使用 unknown
        this.ShowRewardedAd(AdBizSlot.Unknown, onSuccess, onFailed);
    }

    /// <summary>
    /// 显示激励视频广告（带业务语义 ad_slot，用于 P8SDK 上报）
    /// </summary>
    public void ShowRewardedAd(AdBizSlot slot, Action onSuccess, Action<string> onFailed = null, Func<bool> rewardWasApplied = null)
    {
        TencentAdsMgr.Instance.TrackRewardedAdClick(slot);
        int analyticsBattleToken = TencentAdsMgr.Instance.CurrentBattleToken;
        if (platformWrapper == null)
        {
            Debug.LogError("[AdMgr] 平台广告Wrapper未初始化");
            TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, "not_initialized");
            onFailed?.Invoke("广告未初始化");
            return;
        }

        if (rewardedInFlight)
        {
            Debug.LogWarning("[AdMgr] RewardedAd already in flight, ignore duplicated request.");
            TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, "in_flight");
            onFailed?.Invoke("广告加载中，请稍后");
            return;
        }
        rewardedInFlight = true;

        if (!platformWrapper.IsRewardedAdReady())
        {
            Debug.LogWarning("[AdMgr] 激励视频广告未准备好");
            TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, "not_ready");
            rewardedInFlight = false;
            onFailed?.Invoke("广告未准备好");
            return;
        }

        string adSlot = ToAdSlotString(slot);
        int reportLevelNumber = 0;
        // 战斗内广告：上报当前关卡号（P8 要求 level=当前关卡）
        if (slot == AdBizSlot.FightSpeedUp ||
            slot == AdBizSlot.FightBuff ||
            slot == AdBizSlot.FightSettlementDoubleReward ||
            slot == AdBizSlot.FightSettlementWaiveFailScore)
        {
            try
            {
                if (FightMgr.Instance != null &&
                    FightMgr.Instance.data != null &&
                    FightMgr.Instance.data.enemyData != null &&
                    FightMgr.Instance.data.enemyData.levelRef != null)
                {
                    reportLevelNumber = FightMgr.Instance.data.enemyData.levelRef.level;
                }
            }
            catch { }
        }
        else
        {
            // 主界面等“非战斗”广告：按“通过关卡数/已通关关卡号”上报。
            // 特殊处理：如果通过关卡数为 0（新号/未通关），也要按 level=1 上报。
            try
            {
                if (LevelMgr.Instance != null)
                {
                    int passLv = LevelMgr.Instance.GetPassLevelLv(); // 未通关时为 0
                    reportLevelNumber = passLv <= 0 ? 1 : passLv;
                }
                else
                {
                    reportLevelNumber = 1;
                }
            }
            catch
            {
                reportLevelNumber = 1;
            }
        }

#if UNITY_EDITOR
        // Editor 下：无论用哪种 Wrapper（PC模拟/抖音Wrapper的Editor直成功），都写一份“模拟上报记录”
        // 这里不真实调用 P8SDK，只依赖 BasePlatformsSDK 的 Mock 记录逻辑。
        string adUnitIdForEditor = (PlayerPrefsUtils.GetString(PREF_KEY_REWARDED_ID_EDITOR, DEFAULT_REWARDED_ID_EDITOR) ?? "").Trim();
        if (string.IsNullOrEmpty(adUnitIdForEditor)) adUnitIdForEditor = DEFAULT_REWARDED_ID_EDITOR;
        if (SDKMgr.Instance != null && SDKMgr.Instance.sdk != null)
        {
            // 点击/开始播放（status=0）
            SDKMgr.Instance.sdk.ReportAdWithLevel(adSlot, adUnitIdForEditor, "RewardedVideoAd", "0", reportLevelNumber);
        }
#endif

        // 广告拉起遮罩：避免玩家在 show/load 的异步过程中继续操作触发二次逻辑
        // 超时仅关闭遮罩，避免卡死；不在此处触发业务失败（否则可能出现"已观看完成但先被判超时"的体验问题）。
        bool finished = false;
        int loadingToken = 0;
        // 保存广告类型，用于上报
        string adTypeForReport = adSlot;
        Action safeSuccess = () =>
        {
            if (finished) return;
            finished = true;
            rewardedInFlight = false;
            TryEndAdLoadingMask(loadingToken);
            Debug.Log("[AdMgr] 激励视频广告播放成功");
            RecoverAudioAfterAd();
            
            // 上报：成功观看视频获得奖励（添加广告类型参数）
            if (DataReportMgr.Instance != null)
            {
                var adProps = new Dictionary<string, object>
                {
                    { "adType", adTypeForReport }
                };
                DataReportMgr.Instance.TrackEvent("free_gzsuccess", adProps);
            }
            
#if UNITY_EDITOR
            // 成功播放（status=1）
            if (SDKMgr.Instance != null && SDKMgr.Instance.sdk != null)
            {
                string adUnitIdForEditor = (PlayerPrefsUtils.GetString(PREF_KEY_REWARDED_ID_EDITOR, DEFAULT_REWARDED_ID_EDITOR) ?? "").Trim();
                if (string.IsNullOrEmpty(adUnitIdForEditor)) adUnitIdForEditor = DEFAULT_REWARDED_ID_EDITOR;
                SDKMgr.Instance.sdk.ReportAdWithLevel(adSlot, adUnitIdForEditor, "RewardedVideoAd", "1", reportLevelNumber);
            }
#endif
            try { onSuccess?.Invoke(); }
            catch (Exception)
            {
                TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, "reward_callback_exception");
                throw;
            }
            if (rewardWasApplied == null || rewardWasApplied())
                TencentAdsMgr.Instance.TrackRewardedVideoFinished(slot, analyticsBattleToken);
            else TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, "reward_not_applied");
        };
        Action<string> safeFailed = (err) =>
        {
            if (finished) return;
            finished = true;
            if (platformWrapper is WXAdWrapper wxWrapper) wxWrapper.CancelPendingReward();
            TencentAdsMgr.Instance.TrackRewardedBusiness("failure", slot, err);
            rewardedInFlight = false;
            TryEndAdLoadingMask(loadingToken);
            RecoverAudioAfterAd();
            // WebGL 非容器环境兜底：即便平台/宏误配导致返回“非容器”错误，也按免广告成功处理
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!(platformWrapper is TapTapAdWrapper) && Application.platform == RuntimePlatform.WebGLPlayer &&
#else
            if (Application.platform == RuntimePlatform.WebGLPlayer &&
#endif
                !string.IsNullOrEmpty(err) &&
                (err.Contains("InContainerEnv=false") || err.Contains("非抖音容器环境") || err.Contains("容器环境")))
            {
                Debug.LogWarning($"[AdMgr] WebGL非容器环境广告降级为免广告成功: {err}");
                onSuccess?.Invoke();
                return;
            }
            if (err == WXRewardedRequest.IncompleteCloseMessage)
                Debug.Log("[AdMgr] 用户未完整观看激励视频，未发放奖励");
            else
                Debug.LogError($"[AdMgr] 激励视频广告播放失败: {err}");
            onFailed?.Invoke(err);
        };

        // 遮罩仅用于“拉起阶段”，并且在广告真正展示时立即隐藏；因此可以保持 blockRaycasts=true 防止拉起期间连点。
        bool useLoadingMask = !(platformWrapper is PCAdWrapper);
        if (useLoadingMask)
        {
            loadingToken = BeginAdLoadingMask(
                message: "加载广告中...",
                blockRaycasts: true,
                onTimeout: () =>
                {
                    // 重要：拉起超时除了关遮罩，还必须走失败回调，避免战斗暂停/弹窗/流程卡死。
                    // 这里用 safeFailed 做一次性保护，避免后续晚到回调重复结算。
#if UNITY_WEBGL && !UNITY_EDITOR
                    if (platformWrapper is TapTapAdWrapper tapTapWrapper) tapTapWrapper.CancelPendingAd();
#endif
                    safeFailed?.Invoke("广告服务超时（未收到回调）");
                }
            );
        }

        // 优先使用“带 onShown”的扩展接口：广告真正拉起后立即隐藏遮罩，避免遮罩挡住广告交互
        if (platformWrapper is IAdPlatformWrapperWithShown pw)
        {
            pw.ShowRewardedAdWithShown(
                adSlot,
                reportLevelNumber,
                () =>
                {
                    // 广告已拉起：隐藏“加载广告中...”遮罩（遮罩仅覆盖拉起阶段，不覆盖播放阶段）
                    TryEndAdLoadingMask(loadingToken);
                },
                () =>
                {
                    safeSuccess?.Invoke();
                },
                (error) =>
                {
                    safeFailed?.Invoke(error);
                }
            );
        }
        else
        {
            // 旧接口：无法得知“何时已拉起”，遮罩将持续到 success/failed 或超时
            platformWrapper.ShowRewardedAd(
                adSlot,
                reportLevelNumber,
                () =>
                {
                    safeSuccess?.Invoke();
                },
                (error) =>
                {
                    safeFailed?.Invoke(error);
                }
            );
        }
    }

    /// <summary>
    /// 显示插屏广告
    /// </summary>
    /// <param name="onClosed">关闭回调</param>
    /// <param name="onFailed">失败回调</param>
    public void ShowInterstitialAd(Action onClosed = null, Action<string> onFailed = null)
    {
        if (platformWrapper == null)
        {
            Debug.LogError("[AdMgr] 平台广告Wrapper未初始化");
            onFailed?.Invoke("广告未初始化");
            return;
        }

        if (interstitialInFlight)
        {
            Debug.LogWarning("[AdMgr] InterstitialAd already in flight, ignore duplicated request.");
            onFailed?.Invoke("广告加载中，请稍后");
            return;
        }
        interstitialInFlight = true;

        if (!platformWrapper.IsInterstitialAdReady())
        {
            Debug.LogWarning("[AdMgr] 插屏广告未准备好");
            interstitialInFlight = false;
            onFailed?.Invoke("广告未准备好");
            return;
        }

        bool finished = false;
        int loadingToken = 0;
        Action safeClosed = () =>
        {
            if (finished) return;
            finished = true;
            interstitialInFlight = false;
            TryEndAdLoadingMask(loadingToken);
            Debug.Log("[AdMgr] 插屏广告已关闭");
            RecoverAudioAfterAd();
            onClosed?.Invoke();
        };
        Action<string> safeFailed = (err) =>
        {
            if (finished) return;
            finished = true;
            interstitialInFlight = false;
            TryEndAdLoadingMask(loadingToken);
            RecoverAudioAfterAd();
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!(platformWrapper is TapTapAdWrapper) && Application.platform == RuntimePlatform.WebGLPlayer &&
#else
            if (Application.platform == RuntimePlatform.WebGLPlayer &&
#endif
                !string.IsNullOrEmpty(err) &&
                (err.Contains("InContainerEnv=false") || err.Contains("非抖音容器环境") || err.Contains("容器环境")))
            {
                Debug.LogWarning($"[AdMgr] WebGL非容器环境插屏广告降级为直接关闭: {err}");
                onClosed?.Invoke();
                return;
            }
            Debug.LogError($"[AdMgr] 插屏广告显示失败: {err}");
            onFailed?.Invoke(err);
        };

        // 遮罩仅用于“拉起阶段”，并且在广告真正展示时立即隐藏
        bool useLoadingMask = !(platformWrapper is PCAdWrapper);
        if (useLoadingMask)
        {
            loadingToken = BeginAdLoadingMask(
                message: "加载广告中...",
                blockRaycasts: true,
                onTimeout: () =>
                {
#if UNITY_WEBGL && !UNITY_EDITOR
                    if (platformWrapper is TapTapAdWrapper tapTapWrapper) tapTapWrapper.CancelPendingAd();
#endif
                    safeFailed?.Invoke("广告服务超时（未收到回调）");
                }
            );
        }

        // 优先使用“带 onShown”的扩展接口：广告真正拉起后立即隐藏遮罩
        if (platformWrapper is IAdPlatformWrapperWithShown pw2)
        {
            pw2.ShowInterstitialAdWithShown(
                () =>
                {
                    // 广告已拉起：隐藏“加载广告中...”遮罩
                    TryEndAdLoadingMask(loadingToken);
                },
                () =>
                {
                    safeClosed?.Invoke();
                },
                (error) =>
                {
                    safeFailed?.Invoke(error);
                }
            );
        }
        else
        {
            // 旧接口：无法得知“何时已拉起”，遮罩将持续到 closed/failed 或超时
            platformWrapper.ShowInterstitialAd(
                () =>
                {
                    safeClosed?.Invoke();
                },
                (error) =>
                {
                    safeFailed?.Invoke(error);
                }
            );
        }
    }

    /// <summary>
    /// 显示Banner广告
    /// </summary>
    public void ShowBannerAd()
    {
        if (platformWrapper == null)
        {
            Debug.LogError("[AdMgr] 平台广告Wrapper未初始化");
            return;
        }

        platformWrapper.ShowBannerAd();
    }

    /// <summary>
    /// 隐藏Banner广告
    /// </summary>
    public void HideBannerAd()
    {
        if (platformWrapper == null)
        {
            Debug.LogError("[AdMgr] 平台广告Wrapper未初始化");
            return;
        }

        platformWrapper.HideBannerAd();
    }

    /// <summary>
    /// 检查激励视频广告是否可用
    /// </summary>
    /// <returns>是否可用</returns>
    public bool IsRewardedAdReady()
    {
        if (platformWrapper == null)
        {
            return false;
        }

        return platformWrapper.IsRewardedAdReady();
    }

    /// <summary>
    /// 检查插屏广告是否可用
    /// </summary>
    /// <returns>是否可用</returns>
    public bool IsInterstitialAdReady()
    {
        if (platformWrapper == null)
        {
            return false;
        }

        return platformWrapper.IsInterstitialAdReady();
    }
}
