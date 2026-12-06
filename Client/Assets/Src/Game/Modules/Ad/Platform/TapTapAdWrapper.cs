using System;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using TapTapMiniGame;
#endif
using UnityEngine;

public sealed class TapTapAdWrapper
#if UNITY_WEBGL && !UNITY_EDITOR
    : IAdPlatformWrapperWithShown
#endif
{
    public const string BuildConfigResource = "TapTapMiniGameAdBuildConfig";

    [Serializable]
    public sealed class BuildConfig
    {
        public string rewardedAdUnitId;
        public string interstitialAdUnitId;
        public string bannerAdUnitId;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern int NumberBattleIsTapTapMiniGame();

    public static bool IsTapTapHost() => NumberBattleIsTapTapMiniGame() != 0;

    private readonly BuildConfig config;
    private TapBaseAd fullScreenAd;
    private TapBannerAd bannerAd;
    private bool bannerShown;
    private bool bannerSized;
    private bool bannerReported;

    public bool CanShowTopBanner => !string.IsNullOrWhiteSpace(config.bannerAdUnitId);
    public bool HasFullScreenAd => fullScreenAd != null;

    public readonly struct TopBannerLayout
    {
        public readonly int Top, Left, Width, MaxHeight;
        public readonly float WindowWidth, WindowHeight;

        public TopBannerLayout(int top, int left, int width, int maxHeight, float windowWidth, float windowHeight)
        {
            Top = top;
            Left = left;
            Width = width;
            MaxHeight = maxHeight;
            WindowWidth = windowWidth;
            WindowHeight = windowHeight;
        }
    }

    public TapTapAdWrapper(TextAsset buildConfig)
    {
        try
        {
            config = buildConfig == null
                ? new BuildConfig()
                : JsonUtility.FromJson<BuildConfig>(buildConfig.text) ?? new BuildConfig();
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"[TapTapAd] 无法读取广告配置：{exception.Message}");
            config = new BuildConfig();
        }
    }

    public void Init() { }

    // Availability here means the placement can be requested. Loading starts on demand.
    public bool IsRewardedAdReady() => fullScreenAd == null && !string.IsNullOrWhiteSpace(config.rewardedAdUnitId);
    public bool IsInterstitialAdReady() => fullScreenAd == null && !string.IsNullOrWhiteSpace(config.interstitialAdUnitId);

    public void ShowRewardedAd(string adSlot, int reportLevelNumber, Action onSuccess, Action<string> onFailed)
        => ShowRewardedAdWithShown(adSlot, reportLevelNumber, null, onSuccess, onFailed);

    public void ShowRewardedAdWithShown(string adSlot, int reportLevelNumber, Action onShown, Action onSuccess, Action<string> onFailed)
    {
        if (!IsRewardedAdReady())
        {
            onFailed?.Invoke("TapTap 激励视频广告位未配置");
            return;
        }

        ShowFullScreenAd(
            () => Tap.CreateRewardedVideoAd(new TapCreateRewardedVideoAdParam
            {
                adUnitId = config.rewardedAdUnitId,
                multiton = true
            }),
            (ad, closed) => ad.OnClose(result => closed(result?.isEnded == true)),
            (ad, success, failure) => ad.Load(success, failure),
            onShown, onSuccess, onFailed);
    }

    public void ShowInterstitialAd(Action onClosed, Action<string> onFailed)
        => ShowInterstitialAdWithShown(null, onClosed, onFailed);

    public void ShowInterstitialAdWithShown(Action onShown, Action onClosed, Action<string> onFailed)
    {
        if (!IsInterstitialAdReady())
        {
            onFailed?.Invoke("TapTap 插屏广告位未配置");
            return;
        }

        ShowFullScreenAd(
            () => Tap.CreateInterstitialAd(new TapCreateInterstitialAdParam { adUnitId = config.interstitialAdUnitId }),
            (ad, closed) => ad.OnClose(() => closed(true)),
            (ad, success, failure) => ad.Load(success, failure),
            onShown, onClosed, onFailed);
    }

    private void ShowFullScreenAd<T>(Func<T> create, Action<T, Action<bool>> listenForClose,
        Action<T, Action<TapTextResponse>, Action<TapADErrorResponse>> load,
        Action onShown, Action onSuccess, Action<string> onFailed) where T : TapBaseAd
    {
        T request = null;
        var showRequested = false;

        void Fail(string error)
        {
            if (fullScreenAd != request) return;
            CancelPendingAd();
            onFailed?.Invoke(error);
        }

        try
        {
            request = create();
            if (request == null)
            {
                Fail("TapTap 广告创建失败");
                return;
            }

            fullScreenAd = request;
            void ShowLoadedAd(TapTextResponse response)
            {
                if (fullScreenAd != request || showRequested) return;
                showRequested = true;
                try
                {
                    request.Show(
                        _ => { if (fullScreenAd == request) onShown?.Invoke(); },
                        error => Fail($"TapTap 广告展示失败：{error?.errMsg}"));
                }
                catch (Exception error)
                {
                    if (fullScreenAd == request) Fail($"TapTap 广告展示失败：{error.Message}");
                    else throw;
                }
            }
            request.OnError(error => Fail($"TapTap 广告失败：{error?.errCode} {error?.errMsg}"));
            listenForClose(request, completed =>
            {
                if (fullScreenAd != request || !showRequested) return;
                if (completed)
                {
                    CancelPendingAd();
                    onSuccess?.Invoke();
                }
                else
                {
                    Fail("未完整观看激励视频");
                }
            });
            load(request, ShowLoadedAd, error => Fail($"TapTap 广告加载失败：{error?.errCode} {error?.errMsg}"));
        }
        catch (Exception error)
        {
            if (fullScreenAd == request) Fail($"TapTap 广告加载失败：{error.Message}");
            else throw;
        }
    }

    public void CancelPendingAd()
    {
        var request = fullScreenAd;
        fullScreenAd = null;
        DestroyAd(request);
    }

    public bool TryGetTopBannerLayout(out TopBannerLayout layout)
    {
        layout = default;
        if (!CanShowTopBanner) return false;
        var info = Tap.GetSystemInfoSync();
        if (info == null || info.windowWidth <= 0 || info.windowHeight <= 0) return false;

        // Native Banner coordinates are in SDK window units, not Unity physical pixels.
        const int width = 300;
        const int gap = 8;
        var menu = Tap.GetMenuButtonBoundingClientRect();
        float windowWidth = (float)info.windowWidth;
        float windowHeight = (float)info.windowHeight;
        int top = Mathf.CeilToInt(Mathf.Max((float)info.statusBarHeight, (float)(info.safeArea?.top ?? 0),
            (float)(menu?.bottom ?? 0))) + gap;
        int safeLeft = Mathf.CeilToInt((float)(info.safeArea?.left ?? 0)) + gap;
        float safeRight = (float)(info.safeArea?.right ?? windowWidth);
        if (safeRight <= 0) safeRight = windowWidth;
        safeRight = Mathf.Min(windowWidth, safeRight) - gap;
        int maxHeight = Mathf.FloorToInt(Mathf.Min(windowHeight, info.screenHeight > 0
            ? (float)info.screenHeight : windowHeight) * 0.1f);
        if (safeRight - safeLeft < width || maxHeight < 50 || top + maxHeight + 40 >= windowHeight)
            return false;

        int left = Mathf.Clamp(Mathf.RoundToInt((windowWidth - width) * 0.5f), safeLeft, Mathf.FloorToInt(safeRight) - width);
        layout = new TopBannerLayout(top, left, width, maxHeight, windowWidth, windowHeight);
        return true;
    }

    // The presentation reserves the native region before making a request.
    void IAdPlatformWrapper.ShowBannerAd() { }

    public void ShowTopBanner(PanelId screenId, TopBannerLayout layout, Action onShown, Action onVisible, Action<string> onFailed)
    {
        if (bannerAd != null) return;
        TrackTopBanner(screenId, "trigger");
        try
        {
            bannerAd = Tap.CreateBannerAd(new TapCreateBannerAdParam
            {
                adUnitId = config.bannerAdUnitId,
                adIntervals = 30,
                style = new TapTapMiniGame.Style { left = layout.Left, top = layout.Top, width = layout.Width, height = 50 }
            });
            var request = bannerAd;
            if (request == null)
            {
                ReportTopBannerFailure(screenId, "create_failed", onFailed);
                return;
            }

            void Fail(string error)
            {
                if (bannerAd != request) return;
                ReportTopBannerFailure(screenId, error, onFailed);
            }

            void ConfirmVisible()
            {
                if (bannerAd != request || !bannerShown || !bannerSized || bannerReported) return;
                bannerReported = true;
                onVisible?.Invoke();
                if (bannerAd != request) return;
                TrackTopBanner(screenId, "show");
                TrackTopBanner(screenId, "success");
            }

            request.OnError(error => Fail(error?.errMsg));
            request.OnResize(size =>
            {
                if (bannerAd != request || size == null || size.height <= 0 || size.width <= 0) return;
                if (size.height > layout.MaxHeight || size.width > layout.Width)
                {
                    Fail("invalid_banner_size");
                    return;
                }
                bannerSized = true;
                ConfirmVisible();
            });
            request.Show(_ =>
            {
                if (bannerAd != request) return;
                bannerShown = true;
                onShown?.Invoke();
                if (bannerAd != request) return;
                int height = request.style?.realHeight ?? 0;
                int width = request.style?.realWidth ?? 0;
                if (height > layout.MaxHeight || width > layout.Width)
                {
                    Fail("invalid_banner_size");
                    return;
                }
                bannerSized |= height > 0 && width > 0;
                ConfirmVisible();
            }, error => Fail(error?.errMsg));
        }
        catch (Exception error)
        {
            ReportTopBannerFailure(screenId, error.Message, onFailed);
        }
    }

    private void ReportTopBannerFailure(PanelId screenId, string error, Action<string> onFailed)
    {
        HideBannerAd();
        TrackTopBanner(screenId, "failure", error);
        Debug.LogWarning($"[TapTapAd] 横幅广告失败：{error}");
        onFailed?.Invoke(error);
    }

    public static void TrackTopBanner(PanelId screenId, string outcome, string error = null)
    {
        try
        {
            bool isBattle = screenId == PanelId.Fight;
            string entryType = isBattle ? "battle_top_banner" : "main_top_banner";
            Tap.ReportEvent(entryType + "_" + outcome, new System.Collections.Generic.Dictionary<string, string>
            {
                { "entry_type", entryType },
                { "page", isBattle ? "battle" : "main_fight" },
                { "error", error ?? string.Empty }
            });
        }
        catch (Exception e) { Debug.LogWarning($"[TapTapAd] 横幅广告事件上报失败：{e.Message}"); }
    }

    public void HideBannerAd()
    {
        var request = bannerAd;
        bannerAd = null;
        bannerShown = bannerSized = bannerReported = false;
        DestroyAd(request);
    }

    private static void DestroyAd(TapBaseAd request)
    {
        if (request == null) return;
        try { request.Destroy(); }
        catch (Exception error) { Debug.LogWarning($"[TapTapAd] 释放广告失败：{error.Message}"); }
    }
#endif
}
