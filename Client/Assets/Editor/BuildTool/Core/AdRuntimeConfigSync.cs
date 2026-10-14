using System;
using System.IO;
using BuildTool.Config;
using UnityEditor;
using UnityEngine;

namespace BuildTool.Core
{
    internal static class AdRuntimeConfigSync
    {
        private const string AssetPath = "Assets/Resources/Build/ad_runtime_config.json";

        [Serializable]
        private sealed class AdRuntimeConfigData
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

        internal static void Prepare(BuildContext context)
        {
            if (context == null || context.Config == null) return;

            var cfg = context.Config;
            var payload = new AdRuntimeConfigData
            {
                app_id = TrimOrEmpty(GetConfigString(cfg, "appId")),
                wechat_app_id = TrimOrEmpty(GetConfigString(cfg, "wechatAppId")),
                douyin_rewarded_id = TrimOrEmpty(GetConfigString(cfg, "douyinRewardedAdId")),
                douyin_interstitial_id = TrimOrEmpty(GetConfigString(cfg, "douyinInterstitialAdId")),
                douyin_banner_id = TrimOrEmpty(GetConfigString(cfg, "douyinBannerAdId")),
                wechat_rewarded_id = TrimOrEmpty(GetConfigString(cfg, "wechatRewardedAdId")),
                wechat_interstitial_id = TrimOrEmpty(GetConfigString(cfg, "wechatInterstitialAdId")),
                wechat_banner_id = TrimOrEmpty(GetConfigString(cfg, "wechatBannerAdId")),
                wechat_native_id = TrimOrEmpty(GetConfigString(cfg, "wechatNativeAdId")),
            };

            var absPath = ToAbsolutePath(AssetPath);
            var absDir = Path.GetDirectoryName(absPath);
            if (string.IsNullOrEmpty(absDir)) return;

            var existedBefore = File.Exists(absPath);
            var beforeContent = existedBefore ? File.ReadAllText(absPath) : string.Empty;

            Directory.CreateDirectory(absDir);
            var json = JsonUtility.ToJson(payload, true);
            File.WriteAllText(absPath, json);
            AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);

            context.Meta["ad.runtimeConfig.path"] = AssetPath;
            context.Meta["ad.runtimeConfig.generated"] = "true";
            context.Meta["ad.runtimeConfig.appId"] = payload.app_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.wechatAppId"] = payload.wechat_app_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.douyin.rewarded"] = payload.douyin_rewarded_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.douyin.interstitial"] = payload.douyin_interstitial_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.douyin.banner"] = payload.douyin_banner_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.wechat.rewarded"] = payload.wechat_rewarded_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.wechat.interstitial"] = payload.wechat_interstitial_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.wechat.banner"] = payload.wechat_banner_id ?? string.Empty;
            context.Meta["ad.runtimeConfig.wechat.native"] = payload.wechat_native_id ?? string.Empty;

            context.Finalizers.Add(_ =>
            {
                try
                {
                    if (existedBefore)
                    {
                        File.WriteAllText(absPath, beforeContent ?? string.Empty);
                        AssetDatabase.ImportAsset(AssetPath, ImportAssetOptions.ForceUpdate);
                    }
                    else
                    {
                        if (!AssetDatabase.DeleteAsset(AssetPath))
                        {
                            if (File.Exists(absPath))
                                File.Delete(absPath);
                            var meta = absPath + ".meta";
                            if (File.Exists(meta))
                                File.Delete(meta);
                            AssetDatabase.Refresh();
                        }
                    }
                }
                catch
                {
                    // ignore
                }
            });
        }

        private static string TrimOrEmpty(string v) => string.IsNullOrWhiteSpace(v) ? string.Empty : v.Trim();

        private static string GetConfigString(BuildToolConfig cfg, string fieldName)
        {
            try
            {
                if (cfg == null || string.IsNullOrEmpty(fieldName))
                    return string.Empty;

                var t = cfg.GetType();
                var f = t.GetField(fieldName);
                if (f != null && f.FieldType == typeof(string))
                {
                    return (f.GetValue(cfg) as string) ?? string.Empty;
                }
            }
            catch
            {
                // ignore
            }

            return string.Empty;
        }

        private static string ToAbsolutePath(string assetPath)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? string.Empty;
            return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
        }
    }
}
