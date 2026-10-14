using System;
using UnityEngine;

#if DOUYIN_MINIGAME
using TTSDK;
#endif

/// <summary>
/// 抖音平台广告Wrapper
/// 长工
/// 2025-01-XX
/// </summary>
public class DouyinAdWrapper : IAdPlatformWrapperWithShown
{
    private bool isInitialized = false;

    // 约定：广告位 ID 可通过存档配置（便于线上热更/GM）
    // - rewarded: 激励视频广告位 id（videoAdId / adUnitId）
    // - interstitial: 插屏广告位 id
    // - banner: banner 广告位 id
    private const string PREF_KEY_REWARDED_ID = "douyin_ad_rewarded_id";
    private const string PREF_KEY_INTERSTITIAL_ID = "douyin_ad_interstitial_id";
    private const string PREF_KEY_BANNER_ID = "douyin_ad_banner_id";

    // 如不走存档配置，也可以把默认值写死在这里（建议留空，避免误用测试/他人广告位）
    private const string DEFAULT_REWARDED_ID = "2kdb5e0iljdepetmov";
    private const string DEFAULT_INTERSTITIAL_ID = "";
    private const string DEFAULT_BANNER_ID = "";

#if DOUYIN_MINIGAME
    private TTRewardedVideoAd rewardedAd;
    private string rewardedAdId;
    private Action pendingRewardSuccess;
    private Action<string> pendingRewardFailed;
    private string pendingRewardAdSlot;
    private int pendingRewardReportLevelNumber;

    private string interstitialAdId;
    private Action pendingInterstitialClosed;
    private Action<string> pendingInterstitialFailed;

    private TTBannerAd bannerAd;
    private string bannerAdId;
#endif

    public void Init()
    {
        Debug.Log("[DouyinAdWrapper] 初始化抖音广告SDK");

        // TTSDK 广告模块不需要显式 Init；但需要确保在抖音容器环境下调用相关 API。
        isInitialized = true;

#if DOUYIN_MINIGAME
        // 预取配置，提前暴露“未配置广告位ID”等问题（不阻断游戏）
        rewardedAdId = ResolveAdId(PREF_KEY_REWARDED_ID, DEFAULT_REWARDED_ID);
        interstitialAdId = ResolveAdId(PREF_KEY_INTERSTITIAL_ID, DEFAULT_INTERSTITIAL_ID);
        bannerAdId = ResolveAdId(PREF_KEY_BANNER_ID, DEFAULT_BANNER_ID);

        // 注意：不要在 Init 阶段预创建/预加载激励视频。
        // TTSDK 需要先 TT.InitSDK 并在回调后才能安全使用广告 API；过早调用会触发 “SDK 未初始化” 报错。
        // 激励视频改为在真正 ShowRewardedAd 时按需创建/Load。
#endif
    }

    public void ShowRewardedAd(string adSlot, int reportLevelNumber, Action onSuccess, Action<string> onFailed)
    {
        this.ShowRewardedAdWithShown(adSlot, reportLevelNumber, null, onSuccess, onFailed);
    }

    public void ShowRewardedAdWithShown(string adSlot, int reportLevelNumber, Action onShown, Action onSuccess, Action<string> onFailed)
    {
        // Editor平台直接返回成功（参考ADServices.cs的实现）
        if (Application.platform == RuntimePlatform.WindowsEditor)
        {
            Debug.Log("[DouyinAdWrapper] Editor平台直接返回成功");
            onShown?.Invoke();
            onSuccess?.Invoke();
            return;
        }

        // PC Live Companion is an ad-free environment.  The official PC guide
        // specifies that ad-gated actions should complete and grant the reward.
        if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsPcLiveCompanion)
        {
            Debug.Log("[DouyinAdWrapper] PC直播伴侣无广模式，直接发放激励奖励");
            onShown?.Invoke();
            onSuccess?.Invoke();
            return;
        }

        if (!isInitialized)
        {
            onFailed?.Invoke("广告未初始化");
            return;
        }

        Debug.Log("[DouyinAdWrapper] 显示激励视频广告");
#if DOUYIN_MINIGAME
        if (!IsInDouyinContainer())
        {
            // WebGL但非抖音容器环境：按“PC免广告”逻辑直接成功（避免业务被 onFailed 卡住）
            Debug.LogWarning("[DouyinAdWrapper] 非抖音容器环境，按PC免广告逻辑直接成功");
            onShown?.Invoke();
            onSuccess?.Invoke();
            return;
        }

        // 每次展示前刷新一次配置（允许运行时通过存档写入）
        rewardedAdId = ResolveAdId(PREF_KEY_REWARDED_ID, DEFAULT_REWARDED_ID);
        if (string.IsNullOrEmpty(rewardedAdId))
        {
            onFailed?.Invoke($"激励视频广告位ID未配置，请在 PlayerPrefs/TTStorage 写入 {PREF_KEY_REWARDED_ID}");
            return;
        }

        EnsureRewardedCreatedAndLoad();
        if (rewardedAd == null)
        {
            onFailed?.Invoke("激励视频广告创建失败（TTRewardedVideoAd=null）");
            return;
        }

        // 记录本次 show 的回调，由 OnClose/OnError 统一触发
        pendingRewardSuccess = onSuccess;
        pendingRewardFailed = onFailed;
        pendingRewardAdSlot = string.IsNullOrEmpty(adSlot) ? "unknown" : adSlot;
        pendingRewardReportLevelNumber = reportLevelNumber;

        try
        {
            rewardedAd.Show();
            // TT 激励视频无显式 show success 回调：这里按“Show() 成功调用”视为已拉起，用于关闭加载遮罩。
            // 若后续被平台拒绝/失败，应走 OnError 并触发 pendingRewardFailed（业务仍能兜底）。
            onShown?.Invoke();
            // 点击/开始播放上报（status=0）
            this.ReportP8Ad(type: "RewardedVideoAd", status: "0", adUnitId: rewardedAdId, adSlot: pendingRewardAdSlot, reportLevelNumber: pendingRewardReportLevelNumber);
        }
        catch (Exception e)
        {
            pendingRewardSuccess = null;
            pendingRewardFailed = null;
            pendingRewardAdSlot = null;
            pendingRewardReportLevelNumber = 0;
            onFailed?.Invoke($"激励视频 Show 异常: {e.Message}");
        }
#else
        // 临时实现：模拟成功
        onSuccess?.Invoke();
#endif
    }

    public void ShowInterstitialAd(Action onClosed, Action<string> onFailed)
    {
        this.ShowInterstitialAdWithShown(null, onClosed, onFailed);
    }

    public void ShowInterstitialAdWithShown(Action onShown, Action onClosed, Action<string> onFailed)
    {
        if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsPcLiveCompanion)
        {
            Debug.Log("[DouyinAdWrapper] PC直播伴侣无广模式，直接关闭插屏");
            onShown?.Invoke();
            onClosed?.Invoke();
            return;
        }

        if (!isInitialized)
        {
            onFailed?.Invoke("广告未初始化");
            return;
        }

        Debug.Log("[DouyinAdWrapper] 显示插屏广告");
#if DOUYIN_MINIGAME
        if (!IsInDouyinContainer())
        {
            Debug.LogWarning("[DouyinAdWrapper] 非抖音容器环境，按PC免广告逻辑直接关闭");
            onShown?.Invoke();
            onClosed?.Invoke();
            return;
        }

        interstitialAdId = ResolveAdId(PREF_KEY_INTERSTITIAL_ID, DEFAULT_INTERSTITIAL_ID);
        if (string.IsNullOrEmpty(interstitialAdId))
        {
            onFailed?.Invoke($"插屏广告位ID未配置，请在 PlayerPrefs/TTStorage 写入 {PREF_KEY_INTERSTITIAL_ID}");
            return;
        }

        pendingInterstitialClosed = onClosed;
        pendingInterstitialFailed = onFailed;

        try
        {
            // 注意：TTSDK 文档说明：广告模块启动 15s 内不允许展示插屏；两次插屏间隔 >= 30s
            TT.CreateInterstitialAd(
                interstitialAdId,
                (code, msg) =>
                {
                    var fail = pendingInterstitialFailed;
                    pendingInterstitialClosed = null;
                    pendingInterstitialFailed = null;
                    fail?.Invoke($"插屏广告错误 {code}: {msg}");
                },
                () =>
                {
                    var closed = pendingInterstitialClosed;
                    pendingInterstitialClosed = null;
                    pendingInterstitialFailed = null;
                    closed?.Invoke();
                },
                () =>
                {
                    // loaded callback：这里不额外处理
                    try { onShown?.Invoke(); } catch { }
                }
            );
        }
        catch (Exception e)
        {
            pendingInterstitialClosed = null;
            pendingInterstitialFailed = null;
            onFailed?.Invoke($"插屏广告 Create/Show 异常: {e.Message}");
        }
#else
        // 临时实现：模拟关闭
        onClosed?.Invoke();
#endif
    }

    public void ShowBannerAd()
    {
        if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsPcLiveCompanion)
        {
            Debug.Log("[DouyinAdWrapper] PC直播伴侣无广模式，跳过 Banner 展示");
            return;
        }

        if (!isInitialized)
        {
            Debug.LogWarning("[DouyinAdWrapper] 广告未初始化，无法显示Banner");
            return;
        }

        Debug.Log("[DouyinAdWrapper] 显示Banner广告");
#if DOUYIN_MINIGAME
        if (!IsInDouyinContainer())
        {
            Debug.LogWarning("[DouyinAdWrapper] 非抖音容器环境，跳过 Banner 展示");
            return;
        }

        bannerAdId = ResolveAdId(PREF_KEY_BANNER_ID, DEFAULT_BANNER_ID);
        if (string.IsNullOrEmpty(bannerAdId))
        {
            Debug.LogWarning($"[DouyinAdWrapper] Banner 广告位ID未配置，请在 PlayerPrefs/TTStorage 写入 {PREF_KEY_BANNER_ID}");
            return;
        }

        try
        {
            // 复用旧实例（若已失效则重建）
            if (bannerAd != null && bannerAd.IsInvalid())
            {
                bannerAd.Destroy();
                bannerAd = null;
            }

            if (bannerAd == null)
            {
                var style = new TTBannerStyle
                {
                    left = 0,
                    // 默认贴底：top = 屏高 - 1（由 SDK 计算真实高度）
                    top = Mathf.Max(0, Screen.height - 1),
                    width = Mathf.RoundToInt(Screen.width * 0.9f),
                };

                bannerAd = TT.CreateBannerAd(
                    bannerAdId,
                    style,
                    0,
                    (code, msg) => { Debug.LogWarning($"[DouyinAdWrapper] Banner 错误 {code}: {msg}"); },
                    () => { },
                    (w, h) => { },
                    () =>
                    {
                        // Banner 点击：按文档 banner 点击就算成功（status=1）
                        this.ReportP8Ad(type: "BannerAd", status: "1", adUnitId: bannerAdId, adSlot: "Banner");
                    }
                );
            }

            bannerAd.Show();
        }
        catch (Exception e)
        {
            Debug.LogError($"[DouyinAdWrapper] Banner Create/Show 异常: {e.Message}");
        }
#endif
    }

    public void HideBannerAd()
    {
        Debug.Log("[DouyinAdWrapper] 隐藏Banner广告");
#if DOUYIN_MINIGAME
        try
        {
            bannerAd?.Hide();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[DouyinAdWrapper] Banner Hide 异常: {e.Message}");
        }
#endif
    }

    public bool IsRewardedAdReady()
    {
        if (!isInitialized)
        {
            return false;
        }

        // 这里不做“是否已加载”的硬判断：TTSDK 在未加载时会异步请求并重试；
        // 交由 Show 时回调具体错误码/信息，避免业务层被“未准备好”拦住且拿不到原因。
        return true;
    }

    public bool IsInterstitialAdReady()
    {
        if (!isInitialized)
        {
            return false;
        }

        return true;
    }

#if DOUYIN_MINIGAME
    private static bool IsInDouyinContainer()
    {
        try
        {
            return TT.InContainerEnv;
        }
        catch
        {
            return false;
        }
    }

    private static string ResolveAdId(string prefKey, string defaultValue)
    {
        // Independent Nao builds must never inherit another product's saved/default slot.
        if (AdBuildRuntimeConfig.IsNaoProduct) return GetBuildConfiguredAdId(prefKey);
        // 优先：存档动态配置（便于线上热更/GM）
        string fromStorage = (PlayerPrefsUtils.GetString(prefKey, "") ?? "").Trim();
        if (!string.IsNullOrEmpty(fromStorage))
            return fromStorage;

        // 次优先：BuildTool 构建注入配置
        string fromBuild = GetBuildConfiguredAdId(prefKey);
        if (!string.IsNullOrEmpty(fromBuild))
            return fromBuild;

        // 兜底：代码默认值
        return (defaultValue ?? "").Trim();
    }

    private static string GetBuildConfiguredAdId(string prefKey)
    {
        if (prefKey == PREF_KEY_REWARDED_ID)
            return AdBuildRuntimeConfig.GetDouyinRewardedId();
        if (prefKey == PREF_KEY_INTERSTITIAL_ID)
            return AdBuildRuntimeConfig.GetDouyinInterstitialId();
        if (prefKey == PREF_KEY_BANNER_ID)
            return AdBuildRuntimeConfig.GetDouyinBannerId();
        return string.Empty;
    }

    private void ReportP8Ad(string type, string status, string adUnitId, string adSlot, int reportLevelNumber = 0)
    {
        // 统一交给 SDKMgr 管理的平台 SDK 上报（P8PlatformsSDK 会在对应宏下实现；其他平台为空实现）
        if (SDKMgr.Instance != null && SDKMgr.Instance.sdk != null)
        {
            SDKMgr.Instance.sdk.ReportAdWithLevel(adSlot, adUnitId, type, status, reportLevelNumber);
        }
    }

    private void EnsureRewardedCreatedAndLoad()
    {
        if (rewardedAd != null) return;
        if (string.IsNullOrEmpty(rewardedAdId)) return;

        try
        {
            rewardedAd = TT.CreateRewardedVideoAd(
                rewardedAdId,
                OnRewardedClosed,
                OnRewardedError,
                false,
                null,
                0,
                false
            );

            // 预加载一次，后续每次 close/error 再 load
            rewardedAd.Load();
        }
        catch (Exception e)
        {
            rewardedAd = null;
            Debug.LogError($"[DouyinAdWrapper] 创建激励视频广告失败: {e.Message}");
        }
    }

    private void OnRewardedClosed(bool isComplete, int closeCode)
    {
        var ok = pendingRewardSuccess;
        var fail = pendingRewardFailed;
        var slot = pendingRewardAdSlot;
        int lvl = pendingRewardReportLevelNumber;
        pendingRewardSuccess = null;
        pendingRewardFailed = null;
        pendingRewardAdSlot = null;
        pendingRewardReportLevelNumber = 0;

        if (isComplete)
        {
            // 观看成功上报（status=1）
            this.ReportP8Ad(type: "RewardedVideoAd", status: "1", adUnitId: rewardedAdId, adSlot: slot, reportLevelNumber: lvl);
            ok?.Invoke();
        }
        else
        {
            // 用户侧提示统一为“广告观看失败”，具体 closeCode 仅用于日志排查
            Debug.LogWarning($"[DouyinAdWrapper] 激励视频未完整观看（closeCode={closeCode}）");
            fail?.Invoke("广告观看失败");
        }

        // 预加载下一次
        try { rewardedAd?.Load(); } catch { }
    }

    private void OnRewardedError(int code, string msg)
    {
        var fail = pendingRewardFailed;
        pendingRewardSuccess = null;
        pendingRewardFailed = null;
        pendingRewardAdSlot = null;
        pendingRewardReportLevelNumber = 0;

        fail?.Invoke($"激励视频错误 {code}: {msg}");

        // 失败后尝试重新加载
        try { rewardedAd?.Load(); } catch { }
    }
#endif
}
