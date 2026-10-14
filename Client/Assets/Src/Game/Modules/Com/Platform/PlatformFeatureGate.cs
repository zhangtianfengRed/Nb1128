using UnityEngine;

/// <summary>
/// 平台功能开闸（统一入口）：
/// - GM：仅 Editor 或“纯 WebGL”允许；抖音/微信容器环境（小游戏）禁止。
/// - FPS：仅 Editor 允许。
/// </summary>
public static class PlatformFeatureGate
{
    /// <summary>
    /// GM 功能是否允许打开（含所有入口/面板）。
    /// </summary>
    public static bool IsGMEnabled()
    {
#if UNITY_EDITOR
        return true;
#elif UNITY_WEBGL && !UNITY_EDITOR
        // 小游戏平台（容器环境）强制禁用 GM
#if DOUYIN_MINIGAME || WECHAT_MINIGAME
        return false;
#else
        // 运行在抖音容器（即使是 WebGL）也要禁用
        try
        {
            if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsInContainerEnv())
                return false;
        }
        catch { }
        return true;
#endif
#else
        return false;
#endif
    }

    /// <summary>
    /// FPS 显示是否允许开启：仅 Editor 生效。
    /// </summary>
    public static bool IsFPSEnabled()
    {
#if UNITY_EDITOR
        return true;
#else
        return false;
#endif
    }
}

