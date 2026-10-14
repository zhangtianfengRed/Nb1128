using System;

/// <summary>
/// 平台广告Wrapper接口
/// 长工
/// 2025-01-XX
/// </summary>
public interface IAdPlatformWrapper
{
    /// <summary>
    /// 初始化广告
    /// </summary>
    void Init();

    /// <summary>
    /// 显示激励视频广告
    /// </summary>
    /// <param name="adSlot">业务语义广告位名称（用于P8SDK上报），如“主界面领取金币/战斗内广告加速”等</param>
    /// <param name="reportLevelNumber">用于上报的关卡号；战斗内广告传“当前关卡号”，非战斗传 0</param>
    /// <param name="onSuccess">成功回调（发奖）</param>
    /// <param name="onFailed">失败回调</param>
    void ShowRewardedAd(string adSlot, int reportLevelNumber, Action onSuccess, Action<string> onFailed);

    /// <summary>
    /// 显示插屏广告
    /// </summary>
    /// <param name="onClosed">关闭回调</param>
    /// <param name="onFailed">失败回调</param>
    void ShowInterstitialAd(Action onClosed, Action<string> onFailed);

    /// <summary>
    /// 显示Banner广告
    /// </summary>
    void ShowBannerAd();

    /// <summary>
    /// 隐藏Banner广告
    /// </summary>
    void HideBannerAd();

    /// <summary>
    /// 检查激励视频广告是否可用
    /// </summary>
    /// <returns>是否可用</returns>
    bool IsRewardedAdReady();

    /// <summary>
    /// 检查插屏广告是否可用
    /// </summary>
    /// <returns>是否可用</returns>
    bool IsInterstitialAdReady();
}

/// <summary>
/// 广告 Wrapper 扩展接口：提供 onShown 回调（用于在“广告真正展示/拉起成功”时关闭 loading 遮罩）。
/// 说明：不改动旧接口签名，避免历史调用点/编辑器 LSP 缓存导致的签名不一致问题。
/// </summary>
public interface IAdPlatformWrapperWithShown : IAdPlatformWrapper
{
    /// <param name="onShown">广告已成功拉起/展示（用于关闭“加载广告中...”遮罩）。注意：这不是发奖回调。</param>
    void ShowRewardedAdWithShown(string adSlot, int reportLevelNumber, Action onShown, Action onSuccess, Action<string> onFailed);

    /// <param name="onShown">广告已成功拉起/展示（用于关闭“加载广告中...”遮罩）。</param>
    void ShowInterstitialAdWithShown(Action onShown, Action onClosed, Action<string> onFailed);
}

