using System;
using UnityEngine;

// 注意：工程已集成 WX-WASM-SDK-V2（WeChatWASM）。
#if UNITY_WEBGL && WECHAT_MINIGAME
using WeChatWASM;
#endif

/// <summary>
/// 微信平台广告Wrapper
/// 长工
/// 2025-01-XX
/// </summary>
public class WXAdWrapper : IAdPlatformWrapperWithShown
{
    private bool isInitialized = false;
    private readonly WXRewardedLifetime rewardedLifetime;
    private readonly Func<string> injectedRewardedId;

    public WXAdWrapper()
    {
#if UNITY_WEBGL && WECHAT_MINIGAME
        rewardedLifetime = new WXRewardedLifetime(id => new NativeRewardedAd(id));
#endif
    }

    // The same production lifecycle can be exercised without calling native WX APIs.
    public WXAdWrapper(Func<string, IWXRewardedAd> factory, Func<string> resolveId)
    {
        rewardedLifetime = new WXRewardedLifetime(factory);
        injectedRewardedId = resolveId ?? throw new ArgumentNullException(nameof(resolveId));
    }

    private const string PREF_KEY_REWARDED_ID = "wechat_ad_rewarded_id";
    private const string PREF_KEY_INTERSTITIAL_ID = "wechat_ad_interstitial_id";
    private const string PREF_KEY_BANNER_ID = "wechat_ad_banner_id";

    // 如不走存档配置，也可以把默认值写死在这里（建议留空，避免误用测试/他人广告位）
    private const string DEFAULT_REWARDED_ID = "";
    private const string DEFAULT_INTERSTITIAL_ID = "";
    private const string DEFAULT_BANNER_ID = "";

    private static AdMgr.AdBizSlot ResolveTencentAdSlot(string adSlot)
    {
        if (AdMgr.TryParseAdBizSlot(adSlot, out var slot))
        {
            return slot;
        }

        return AdMgr.AdBizSlot.Unknown;
    }

#if UNITY_WEBGL && WECHAT_MINIGAME

    private WXInterstitialAd interstitialAd;
    private string interstitialAdId;
    private Action pendingInterstitialClosed;
    private Action<string> pendingInterstitialFailed;

    private WXBannerAd bannerAd;
    private string bannerAdId;
#endif

    public void Init()
    {
        Debug.Log("[WXAdWrapper] 初始化微信广告SDK");
        // WX-WASM-SDK-V2：SDK 初始化通常在转换后的小游戏启动流程中完成。
        // 这里不阻塞业务，按需创建/Load 广告即可。
        isInitialized = true;

    }

    public void ShowRewardedAd(string adSlot, int reportLevelNumber, Action onSuccess, Action<string> onFailed)
    {
        this.ShowRewardedAdWithShown(adSlot, reportLevelNumber, null, onSuccess, onFailed);
    }

    public void CancelPendingReward()
    {
        rewardedLifetime?.CancelPending();
    }

    public void ShowRewardedAdWithShown(string adSlot, int reportLevelNumber, Action onShown, Action onSuccess, Action<string> onFailed)
    {
        if (injectedRewardedId != null)
        {
            if (!isInitialized) { onFailed?.Invoke("广告未初始化"); return; }
            rewardedLifetime.Show(injectedRewardedId(), onShown, onSuccess, onFailed);
            return;
        }
        // Editor平台直接返回成功（参考ADServices.cs的实现）
        if (Application.platform == RuntimePlatform.WindowsEditor)
        {
            Debug.Log("[WXAdWrapper] Editor平台直接返回成功");
            onShown?.Invoke();
            onSuccess?.Invoke();
            return;
        }

        if (!isInitialized)
        {
            onFailed?.Invoke("广告未初始化");
            return;
        }

        Debug.Log("[WXAdWrapper] 显示激励视频广告");
#if UNITY_WEBGL && WECHAT_MINIGAME
        string rewardedAdId = ResolveAdId(PREF_KEY_REWARDED_ID, DEFAULT_REWARDED_ID);
        if (string.IsNullOrEmpty(rewardedAdId))
        {
            onFailed?.Invoke($"激励视频广告位ID未配置，请写入 {PREF_KEY_REWARDED_ID}");
            return;
        }

        rewardedLifetime.Show(rewardedAdId, onShown, onSuccess, onFailed);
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
        if (!isInitialized)
        {
            onFailed?.Invoke("广告未初始化");
            return;
        }

        Debug.Log("[WXAdWrapper] 显示插屏广告");
#if UNITY_WEBGL && WECHAT_MINIGAME
        interstitialAdId = ResolveAdId(PREF_KEY_INTERSTITIAL_ID, DEFAULT_INTERSTITIAL_ID);
        if (string.IsNullOrEmpty(interstitialAdId))
        {
            onFailed?.Invoke($"插屏广告位ID未配置，请写入 {PREF_KEY_INTERSTITIAL_ID}");
            return;
        }

        pendingInterstitialClosed = onClosed;
        pendingInterstitialFailed = onFailed;

        try
        {
            EnsureInterstitialCreated();
            if (interstitialAd == null)
            {
                onFailed?.Invoke("插屏广告创建失败（WXInterstitialAd=null）");
                return;
            }

            // 微信插屏一般需要先 load 再 show
            // 注意：WX-WASM-SDK-V2 的 Load 第二个参数命名可能不是 fail（不同版本差异），
            // 这里使用“位置参数”避免命名参数导致的编译错误（CS1739）。
            interstitialAd.Load(
                _ =>
                {
                    try
                    {
                        interstitialAd.Show(
                            success: __ => { try { onShown?.Invoke(); } catch { } },
                            failed: err => { OnInterstitialShowFailed(err); }
                        );
                    }
                    catch (Exception e)
                    {
                        var f = pendingInterstitialFailed;
                        ClearInterstitialPending();
                        f?.Invoke($"插屏 Show 异常: {e.Message}");
                    }
                },
                err =>
                {
                    var f = pendingInterstitialFailed;
                    ClearInterstitialPending();
                    f?.Invoke(ToAdError("插屏加载失败", err));
                }
            );
        }
        catch (Exception e)
        {
            var f = pendingInterstitialFailed;
            ClearInterstitialPending();
            f?.Invoke($"插屏 Create/Load 异常: {e.Message}");
        }
#else
        // 临时实现：模拟关闭
        onClosed?.Invoke();
#endif
    }

    public void ShowBannerAd()
    {
        if (!isInitialized)
        {
            Debug.LogWarning("[WXAdWrapper] 广告未初始化，无法显示Banner");
            return;
        }

        Debug.Log("[WXAdWrapper] 显示Banner广告");
#if UNITY_WEBGL && WECHAT_MINIGAME
        // 注意：bannerAdId 是字段，用局部变量避免“自比较/自赋值”导致永远不重建
        string newBannerAdId = ResolveAdId(PREF_KEY_BANNER_ID, DEFAULT_BANNER_ID);
        if (string.IsNullOrEmpty(newBannerAdId))
        {
            Debug.LogWarning($"[WXAdWrapper] Banner 广告位ID未配置，请写入 {PREF_KEY_BANNER_ID}");
            return;
        }

        try
        {
            // 复用旧实例；若广告位变更则重建
            if (bannerAd != null && this.bannerAdId != newBannerAdId)
            {
                try { bannerAd.Destroy(); } catch { }
                bannerAd = null;
            }

            if (bannerAd == null)
            {
                // 固定底部居中 banner（SDK 内部处理 resize）
                bannerAd = WX.CreateFixedBottomMiddleBannerAd(newBannerAdId, adIntervals: 30, height: 100);
                this.bannerAdId = newBannerAdId;
                bannerAd.OnError(err => { Debug.LogWarning("[WXAdWrapper] Banner 错误: " + ToAdError("", err)); });
                bannerAd.OnLoad(_ => { });
            }

            bannerAd.Show(success: _ => { }, failed: _ => { });
        }
        catch (Exception e)
        {
            Debug.LogError($"[WXAdWrapper] Banner Create/Show 异常: {e.Message}");
        }
#endif
    }

    public void HideBannerAd()
    {
        Debug.Log("[WXAdWrapper] 隐藏Banner广告");
#if UNITY_WEBGL && WECHAT_MINIGAME
        try { bannerAd?.Hide(); } catch { }
#endif
    }

    public bool IsRewardedAdReady()
    {
        if (!isInitialized)
        {
            return false;
        }

        // 不做“是否已加载”的硬判断：交由 Show/Load 的回调给出具体错误信息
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

#if UNITY_WEBGL && WECHAT_MINIGAME
    private static string ResolveAdId(string prefKey, string defaultValue)
    {
        // Independently enrolled products must never inherit old cache/default ad slots.
        if (AdBuildRuntimeConfig.IsNewIndependentWeChatProduct)
            return GetBuildConfiguredAdId(prefKey);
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
            return AdBuildRuntimeConfig.GetWeChatRewardedId();
        if (prefKey == PREF_KEY_INTERSTITIAL_ID)
            return AdBuildRuntimeConfig.GetWeChatInterstitialId();
        if (prefKey == PREF_KEY_BANNER_ID)
            return AdBuildRuntimeConfig.GetWeChatBannerId();
        return string.Empty;
    }

    private void ReportP8Ad(string type, string status, string adUnitId, string adSlot, int reportLevelNumber = 0)
    {
        // 微信平台：暂时不上报 P8（需求：微信暂时不上报P8）
        // 如后续要开启，上报策略建议与抖音保持一致（status=0/1，level=当前关卡/通关关卡）。
    }

    private sealed class NativeRewardedAd : IWXRewardedAd
    {
        private readonly WXRewardedVideoAd ad;
        private Action<WXRewardedVideoAdOnCloseResponse> closed;
        private Action<WXADErrorResponse> error;
        public NativeRewardedAd(string id)
        {
            ad = WX.CreateRewardedVideoAd(new WXCreateRewardedVideoAdParam { adUnitId = id });
            if (ad == null) throw new InvalidOperationException("WXRewardedVideoAd=null");
        }
        public void Subscribe(Action<bool?> onClose, Action<string> onError)
        {
            closed = res => onClose(res == null ? (bool?)null : res.isEnded);
            error = res => onError(ToAdError("激励视频错误", res));
            ad.OnClose(closed);
            ad.OnError(error);
        }
        public void Unsubscribe()
        {
            if (closed != null) ad.OffClose(closed);
            if (error != null) ad.OffError(error);
            closed = null;
            error = null;
        }
        public void Show(Action ok, Action<string> fail) => ad.Show(_ => ok(), err => fail(ToAdError("激励视频展示失败", err)));
        public void Load(Action ok, Action<string> fail) => ad.Load(_ => ok(), err => fail(ToAdError("激励视频加载失败", err)));
        public void Destroy() => ad.Destroy();
    }

    private void EnsureInterstitialCreated()
    {
        if (interstitialAd != null) return;
        if (string.IsNullOrEmpty(interstitialAdId)) return;

        interstitialAd = WX.CreateInterstitialAd(new WXCreateInterstitialAdParam()
        {
            adUnitId = interstitialAdId,
        });
        interstitialAd.OnClose(OnInterstitialClosed);
        interstitialAd.OnError(OnInterstitialError);
    }

    private void OnInterstitialClosed()
    {
        var closed = pendingInterstitialClosed;
        ClearInterstitialPending();
        closed?.Invoke();
    }

    private void OnInterstitialError(WXADErrorResponse err)
    {
        var f = pendingInterstitialFailed;
        ClearInterstitialPending();
        f?.Invoke(ToAdError("插屏错误", err));
    }

    private void OnInterstitialShowFailed(WXTextResponse err)
    {
        var f = pendingInterstitialFailed;
        ClearInterstitialPending();
        f?.Invoke(ToAdError("插屏展示失败", err));
    }

    private void ClearInterstitialPending()
    {
        pendingInterstitialClosed = null;
        pendingInterstitialFailed = null;
    }

    private static string ToAdError(string prefix, WXADErrorResponse err)
    {
        try
        {
            if (err == null) return string.IsNullOrEmpty(prefix) ? "unknown" : prefix;
            string code = err.errCode.ToString();
            string msg = err.errMsg ?? "";
            if (string.IsNullOrEmpty(prefix)) return $"code={code} msg={msg}";
            return $"{prefix} code={code} msg={msg}";
        }
        catch
        {
            return string.IsNullOrEmpty(prefix) ? "unknown" : prefix;
        }
    }

    private static string ToAdError(string prefix, WXTextResponse err)
    {
        try
        {
            string msg = err != null ? (err.errMsg ?? "") : "";
            if (string.IsNullOrEmpty(prefix)) return msg;
            return string.IsNullOrEmpty(msg) ? prefix : $"{prefix}: {msg}";
        }
        catch
        {
            return string.IsNullOrEmpty(prefix) ? "unknown" : prefix;
        }
    }
#endif
}

/// <summary>
/// Request-local Show -> Load -> Show fallback. Global SDK error events must not
/// steal the corresponding API failure callback while an ad is being prepared.
/// Kept platform-independent so the exact callback order can be regression tested.
/// </summary>
public interface IWXRewardedAd
{
    void Subscribe(Action<bool?> onClose, Action<string> onError);
    void Unsubscribe();
    void Show(Action ok, Action<string> fail);
    void Load(Action ok, Action<string> fail);
    void Destroy();
}

/// <summary>
/// Owns the SDK object across requests. Keep a normally closed object (and its
/// native cache); discard uncertain/failed objects so late native events are isolated.
/// Only WXRewardedRequest's Show failure fallback may explicitly call Load.
/// </summary>
public sealed class WXRewardedLifetime
{
    private readonly Func<string, IWXRewardedAd> factory;
    private readonly WXRewardedRequest request = new WXRewardedRequest();
    private IWXRewardedAd ad;
    private string adId;
    private int generation;
    public WXRewardedLifetime(Func<string, IWXRewardedAd> factory)
    {
        this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }
    public void CancelPending()
    {
        // AdMgr calls this for its watchdog as well as normal failure callbacks.
        // Normal terminal callbacks have already cleaned up; do not destroy a
        // successfully completed cached object from an unrelated cleanup call.
        if (request.Pending) Finish(false);
    }
    private void Finish(bool keep)
    {
        generation++;
        request.Cancel();
        var old = ad;
        if (!keep) { ad = null; adId = null; }
        try { old?.Unsubscribe(); } catch { }
        if (!keep) { try { old?.Destroy(); } catch { } }
    }
    public void Show(string id, Action shown, Action success, Action<string> failed)
    {
        if (request.Pending) { failed?.Invoke("激励视频正在加载或播放中"); return; }
        if (string.IsNullOrEmpty(id)) { failed?.Invoke("激励视频广告位ID未配置"); return; }
        if (ad != null && adId != id) Finish(false);
        int token = ++generation;
        try
        {
            if (ad == null) { ad = factory(id); adId = id; }
            if (ad == null) throw new InvalidOperationException("WXRewardedVideoAd=null");
            var owner = ad;
            owner.Subscribe(
                ended => { if (token == generation && ad == owner) request.Close(ended); },
                error => { if (token == generation && ad == owner) request.Error(error); });
            request.Begin(owner.Show, owner.Load, shown,
                () => { Finish(true); success?.Invoke(); },
                error => { Finish(false); failed?.Invoke(error); },
                () => { Finish(true); failed?.Invoke(WXRewardedRequest.IncompleteCloseMessage); });
        }
        catch (Exception e)
        {
            // Do not reinterpret an exception thrown by a completed business callback.
            if (token != generation) throw;
            Finish(false);
            failed?.Invoke("激励视频创建异常: " + e.Message);
        }
    }
}

public sealed class WXRewardedRequest
{
    // Compatibility message for the existing business Action<string> callbacks.
    // Object lifetime is selected by the explicit close callback, never by text.
    public const string IncompleteCloseMessage = "广告未完整观看";
    private enum Phase { Idle, FirstShow, Loading, RetryShow, Showing }
    private Phase phase;
    private int generation;
    private Action success;
    private Action<string> failure;
    private Action incompleteClose;
    private string lastSdkError;
    public bool Pending => phase != Phase.Idle;

    public void Cancel()
    {
        generation++;
        phase = Phase.Idle;
        success = null;
        failure = null;
        incompleteClose = null;
        lastSdkError = null;
    }

    public void Begin(Action<Action, Action<string>> show, Action<Action, Action<string>> load,
        Action onShown, Action onSuccess, Action<string> onFailed, Action onIncompleteClose = null)
    {
        Cancel();
        int token = generation;
        success = onSuccess;
        failure = onFailed;
        incompleteClose = onIncompleteClose;
        phase = Phase.FirstShow;
        Func<Phase, Action> shownFor = expectedPhase => () =>
        {
            if (token != generation || phase != expectedPhase) return;
            phase = Phase.Showing;
            try { onShown?.Invoke(); } catch { }
        };
        Action<string> failed = message => { if (token == generation && Pending) Fail(message); };
        try
        {
            show(shownFor(Phase.FirstShow), firstError =>
            {
                if (token != generation || phase != Phase.FirstShow) return;
                phase = Phase.Loading;
                try
                {
                    load(() =>
                    {
                        if (token != generation || phase != Phase.Loading) return;
                        phase = Phase.RetryShow;
                        try
                        {
                            show(shownFor(Phase.RetryShow), error =>
                            {
                                if (token == generation && phase == Phase.RetryShow) failed(error);
                            });
                        }
                        catch (Exception e) { failed("激励视频 Show 异常: " + e.Message); }
                    }, error =>
                    {
                        if (token == generation && phase == Phase.Loading)
                            failed(firstError + "; " + error);
                    });
                }
                catch (Exception e) { failed("激励视频 Load 异常: " + e.Message); }
            });
        }
        catch (Exception e) { failed("激励视频 Show 异常: " + e.Message); }
    }

    public void Error(string message)
    {
        if (Pending) lastSdkError = message;
        if (phase == Phase.Showing) Fail(message);
    }

    public void Close(bool? isEnded)
    {
        // A close without a preceding successful Show must never grant a reward.
        // Retain the old SDK null-result compatibility only after actual display.
        if (phase != Phase.Showing) return;
        if (isEnded == false)
        {
            var cancelled = incompleteClose;
            var failed = failure;
            Cancel();
            if (cancelled != null) cancelled();
            else failed?.Invoke(IncompleteCloseMessage);
            return;
        }
        var callback = success;
        Cancel();
        callback?.Invoke();
    }

    private void Fail(string message)
    {
        var callback = failure;
        if (!string.IsNullOrEmpty(lastSdkError) && lastSdkError != message)
            message += "; " + lastSdkError;
        Cancel();
        callback?.Invoke(message);
    }
}
