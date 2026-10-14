using System;
using UnityEngine;

/// <summary>
/// PC平台广告Wrapper（广告模拟）
/// 长工
/// 2025-01-XX
/// </summary>
public class PCAdWrapper : IAdPlatformWrapperWithShown
{
    private PCAdSimulationView currentAdView;
    private readonly bool instantSuccess;

    /// <param name="instantSuccess">
    /// true：免广告直接成功（用于 WebGL 非容器环境等无法展示广告的场景）
    /// false：展示PC广告模拟UI（用于PC/Editor调试）
    /// </param>
    public PCAdWrapper(bool instantSuccess = false)
    {
        this.instantSuccess = instantSuccess;
    }

    public void Init()
    {
        Debug.Log("[PCAdWrapper] 初始化 - PC平台广告模拟模式");
    }

    public void ShowRewardedAd(string adSlot, int reportLevelNumber, Action onSuccess, Action<string> onFailed)
    {
        // 旧接口：无 onShown，转调扩展接口
        this.ShowRewardedAdWithShown(adSlot, reportLevelNumber, null, onSuccess, onFailed);
    }

    public void ShowRewardedAdWithShown(string adSlot, int reportLevelNumber, Action onShown, Action onSuccess, Action<string> onFailed)
    {
        if (instantSuccess)
        {
            Debug.Log("[PCAdWrapper] 激励视频广告 - 免广告直接成功");
            onShown?.Invoke();
            onSuccess?.Invoke();
            return;
        }

        Debug.Log("[PCAdWrapper] 显示激励视频广告 - 显示广告模拟");
        
        // 清理之前的广告视图
        if (currentAdView != null)
        {
            currentAdView.Dispose();
            currentAdView = null;
        }

        // 创建广告模拟UI
        CreateAdSimulationView(() =>
        {
            Debug.Log("[PCAdWrapper] 激励视频广告模拟完成");
            onSuccess?.Invoke();
        }, onShown);
    }

    public void ShowInterstitialAd(Action onClosed, Action<string> onFailed)
    {
        this.ShowInterstitialAdWithShown(null, onClosed, onFailed);
    }

    public void ShowInterstitialAdWithShown(Action onShown, Action onClosed, Action<string> onFailed)
    {
        if (instantSuccess)
        {
            Debug.Log("[PCAdWrapper] 插屏广告 - 免广告直接成功（直接关闭）");
            onShown?.Invoke();
            onClosed?.Invoke();
            return;
        }

        Debug.Log("[PCAdWrapper] 显示插屏广告 - 显示广告模拟");
        
        // 清理之前的广告视图
        if (currentAdView != null)
        {
            currentAdView.Dispose();
            currentAdView = null;
        }

        // 创建广告模拟UI
        CreateAdSimulationView(() =>
        {
            Debug.Log("[PCAdWrapper] 插屏广告模拟完成");
            onClosed?.Invoke();
        }, onShown);
    }

    /// <summary>
    /// 创建广告模拟视图
    /// </summary>
    private void CreateAdSimulationView(Action onSkip, Action onShown)
    {
        if (UIMgr.Instance == null || UIMgr.Instance.canvas == null)
        {
            Debug.LogError("[PCAdWrapper] UIMgr或Canvas未初始化，直接调用回调");
            onSkip?.Invoke();
            return;
        }

        // 创建广告模拟UI对象
        GameObject adViewObj = new GameObject("PCAdSimulationView");
        adViewObj.transform.SetParent(UIMgr.Instance.canvas.transform, false);
        
        // 设置RectTransform以填充整个Canvas
        RectTransform rectTransform = adViewObj.AddComponent<RectTransform>();
        rectTransform.localScale = Vector3.one;
        rectTransform.localPosition = Vector3.zero;
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        
        // 添加PCAdSimulationView组件
        currentAdView = adViewObj.AddComponent<PCAdSimulationView>();
        
        // 包装回调，确保在回调后清理引用
        Action wrappedCallback = () =>
        {
            currentAdView = null;
            onSkip?.Invoke();
        };
        
        currentAdView.Init(wrappedCallback);
        currentAdView.Show();
        onShown?.Invoke();
    }

    public void ShowBannerAd()
    {
        if (instantSuccess)
        {
            Debug.Log("[PCAdWrapper] Banner广告 - 免广告模式不显示");
            return;
        }
        Debug.Log("[PCAdWrapper] 显示Banner广告 - PC平台不显示");
    }

    public void HideBannerAd()
    {
        Debug.Log("[PCAdWrapper] 隐藏Banner广告");
    }

    public bool IsRewardedAdReady()
    {
        // PC平台始终返回可用
        return true;
    }

    public bool IsInterstitialAdReady()
    {
        // PC平台始终返回可用
        return true;
    }
}

