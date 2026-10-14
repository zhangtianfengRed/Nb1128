using System;
using UnityEngine;

/// <summary>
/// BuildTool 在构建阶段注入的广告位与 AppId 配置（Resources/Build/ad_runtime_config.json）。
/// 优先级由调用方决定，建议：存档覆盖 > 构建注入 > 代码默认值。
/// </summary>
public static class AdBuildRuntimeConfig
{
    public const string NaoAppId = "ttd651a0ec4837399007";
    public const string TianqiongAppId = "wx875db20ecac366b9";
    public const string GongchengAppId = "wx4acbd76678156d21";
    public const string DingfengAppId = "wx56ffd5735d49973a";
    public const string ShilianAppId = "wx6fa25d2079a71097";
    public const string BubuAppId = "wx1e40d5c4672b1012";
    public const string YiqichongAppId = "wx2ae6ef6b52a007d8";
    public const string ZhenqianAppId = "wx879a5d90c8a4c94b";
    public const string ShouxinAppId = "wx7386ffedabfcb4d0";
    public static string GetIndependentWeChatProductName(string appId)
    {
        if (string.Equals(appId, TianqiongAppId, StringComparison.OrdinalIgnoreCase)) return "天穹防线";
        if (string.Equals(appId, GongchengAppId, StringComparison.OrdinalIgnoreCase)) return "攻城小分队";
        if (string.Equals(appId, DingfengAppId, StringComparison.OrdinalIgnoreCase)) return "谁能站上顶峰";
        if (string.Equals(appId, ShilianAppId, StringComparison.OrdinalIgnoreCase)) return "强者的试炼";
        if (string.Equals(appId, BubuAppId, StringComparison.OrdinalIgnoreCase)) return "步步过险关";
        if (string.Equals(appId, YiqichongAppId, StringComparison.OrdinalIgnoreCase)) return "一齐冲";
        if (string.Equals(appId, ZhenqianAppId, StringComparison.OrdinalIgnoreCase)) return "阵前对决";
        if (string.Equals(appId, ShouxinAppId, StringComparison.OrdinalIgnoreCase)) return "向着最强出发";
        return string.Empty;
    }
    public static bool IsNewIndependentWeChatApp(string appId) => !string.IsNullOrEmpty(GetIndependentWeChatProductName(appId));
    public static bool IsNewIndependentWeChatProduct => IsNewIndependentWeChatApp(GetAppId()) || IsNewIndependentWeChatApp(GetWeChatAppId());
    // This independent product has no third-party publisher/analytics enrollment.
    public static bool IsNaoProduct => IsNaoApp(GetAppId());
    public static bool IsNaoApp(string appId) =>
        string.Equals(appId, NaoAppId, StringComparison.OrdinalIgnoreCase);
    private const string ResourcePath = "Build/ad_runtime_config";
    private static bool loaded;
    private static Data data;

    [Serializable]
    private sealed class Data
    {
        public string app_id;
        public string wechat_app_id;
        public string douyin_rewarded_id;
        public string douyin_interstitial_id;
        public string douyin_banner_id;
        public string wechat_rewarded_id;
        public string wechat_interstitial_id;
        public string wechat_banner_id;
        public string wechat_native_id;
    }

    public static string GetAppId() => TrimOrEmpty(EnsureData()?.app_id);
    public static string GetWeChatAppId() => TrimOrEmpty(EnsureData()?.wechat_app_id);

    public static string GetDouyinRewardedId() => TrimOrEmpty(EnsureData()?.douyin_rewarded_id);
    public static string GetDouyinInterstitialId() => TrimOrEmpty(EnsureData()?.douyin_interstitial_id);
    public static string GetDouyinBannerId() => TrimOrEmpty(EnsureData()?.douyin_banner_id);

    public static string GetWeChatRewardedId() => TrimOrEmpty(EnsureData()?.wechat_rewarded_id);
    public static string GetWeChatInterstitialId() => TrimOrEmpty(EnsureData()?.wechat_interstitial_id);
    public static string GetWeChatBannerId() => TrimOrEmpty(EnsureData()?.wechat_banner_id);
    public static string GetWeChatNativeId() => TrimOrEmpty(EnsureData()?.wechat_native_id);

    private static Data EnsureData()
    {
        if (loaded) return data;
        loaded = true;

        try
        {
            TextAsset ta = Resources.Load<TextAsset>(ResourcePath);
            if (ta == null || string.IsNullOrWhiteSpace(ta.text))
            {
                data = null;
                return data;
            }

            data = JsonUtility.FromJson<Data>(ta.text);
        }
        catch
        {
            data = null;
        }

        return data;
    }

    private static string TrimOrEmpty(string v) => string.IsNullOrWhiteSpace(v) ? string.Empty : v.Trim();
}
