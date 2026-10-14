using UnityEngine;

/// <summary>
/// 新手引导开发开关（仅 Editor / Development Build 生效）。
/// - 用于开发期快速开关引导系统，不影响线上包默认行为
/// - 菜单项在 Assets/Editor 下通过 UnityEditor 写入
/// </summary>
public static class GuideDevSettings
{
    // 说明：使用一个不易冲突的 key；仅在 Editor/Development Build 才会被读取
    public const string PlayerPrefsKey = "__DEV_GUIDE_ENABLED__";

    /// <summary>
    /// 引导系统是否启用。
    /// - 构建包默认开启；仅在 Editor/Development Build 允许通过 PlayerPrefs 临时关闭
    /// </summary>
    public static bool IsGuideEnabled()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return PlayerPrefs.GetInt(PlayerPrefsKey, 1) != 0;
#else
        return true;
#endif
    }

    /// <summary>
    /// 仅用于 Editor/Dev：写入开关到 PlayerPrefs（Play 模式立即生效）。
    /// </summary>
    public static void SetGuideEnabled(bool enabled)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        PlayerPrefs.SetInt(PlayerPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
#endif
    }
}

