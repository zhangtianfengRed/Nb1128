using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class WeChatDingfengShilianVariantContractTests
{
    [TestCase("Dingfeng", "wx56ffd5735d49973a", "shuinengzhanshangdf09101200")]
    [TestCase("Shilian", "wx6fa25d2079a71097", "qiangzhedesl09101239")]
    public void Config_IndependentIdentity_NoBorrowedServices(string variant, string appId, string prefix)
    {
        var config = AssetDatabase.LoadAssetAtPath<BuildTool.Config.BuildToolConfig>(
            "Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_" + variant + ".asset");
        Assert.That(config, Is.Not.Null);
        Assert.That(config.appId, Is.EqualTo(appId));
        Assert.That(config.wechatAppId, Is.EqualTo(appId));
        Assert.That(config.targetPlatform, Is.EqualTo("WeChat"));
        Assert.That(config.outputRoot, Is.EqualTo("BuildOutput" + variant));
        Assert.That(config.wechatProjectOutputDir, Is.EqualTo("WXProj" + variant));
        Assert.That(config.addressablesBuildPath, Is.EqualTo("BuildArtifacts" + variant + "/ServerData"));
        Assert.That(config.cdnBaseUrl, Is.EqualTo("https://static2.zcoregames.com/" + prefix));
        Assert.That(config.cdnPrefixPattern, Is.EqualTo("v{version}/{platform}_" + variant));
        Assert.That(config.aliyunBucket, Is.EqualTo("oss-sz-open-static-5764f5a1abffe5c14064493e69db25aa"));
        Assert.That(config.aliyunEndpoint, Is.EqualTo("oss-cn-shenzhen.aliyuncs.com"));
        Assert.That(config.wechatMemorySizeMb, Is.EqualTo(496));
        Assert.That(config.wechatRewardedAdId, Is.EqualTo(variant == "Dingfeng" ? "adunit-2b906b0b1102de1d" : "adunit-96420369db3e6f1a"));
        Assert.That(config.wechatNativeAdId, Is.Null.Or.Empty);
        Assert.That(config.wechatInterstitialAdId, Is.Null.Or.Empty);
        Assert.That(config.wechatBannerAdId, Is.Null.Or.Empty);
        Assert.That(config.douyinRewardedAdId, Is.Null.Or.Empty);
        Assert.That(config.douyinInterstitialAdId, Is.Null.Or.Empty);
        Assert.That(config.douyinBannerAdId, Is.Null.Or.Empty);
        Assert.That(config.steps, Does.Not.Contain("P8SDKInject").And.Not.Contain("UmengInject")
            .And.Contain("TencentAdsInject").And.Not.Contain("CDNUpload").And.Not.Contain("Deploy"));
        Assert.That(config.tencentAdsUserActionSetId, Is.EqualTo(variant == "Dingfeng" ? "1224288538" : "1224309924"));
        // AutoBuildVersion advances the asset after the build context snapshots its version.
        // Exact release identity belongs to the generated manifest/CDN gate, not this mutable asset.
        Assert.That(config.buildVersion, Does.Match(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$"));
        Assert.That(config.uploadToPlatform, Is.False);
        Assert.That(config.tencentAdsSecretEnvVarName, Is.EqualTo("DATANEXUS_" + variant.ToUpperInvariant() + "_SECRET_KEY"));
        Assert.That(config.tencentAdsAutoTrack, Is.True);
        Assert.That(config.wechatPrivateKeyPath, Is.Null.Or.Empty);
    }

    [TestCase("Dingfeng", "wx56ffd5735d49973a", "谁能站上顶峰")]
    [TestCase("Shilian", "wx6fa25d2079a71097", "强者的试炼")]
    public void Runtime_DisablesBorrowedSdkAndRejectsCachedAdSlots(string variant, string appId, string name)
    {
        var config = AssetDatabase.LoadAssetAtPath<BuildTool.Config.BuildToolConfig>(
            "Assets/Editor/BuildTool/Configs/BuildToolConfig_WX_" + variant + ".asset");
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var loaded = typeof(AdBuildRuntimeConfig).GetField("loaded", flags);
        var data = typeof(AdBuildRuntimeConfig).GetField("data", flags);
        object oldLoaded = loaded.GetValue(null), oldData = data.GetValue(null);
        const string pref = "wechat_ad_rewarded_id";
        bool hadPref = PlayerPrefsUtils.HasKey(pref);
        string oldPref = PlayerPrefsUtils.GetString(pref, "");
        try
        {
            string json = "{\"app_id\":\"" + appId + "\",\"wechat_app_id\":\"" + appId +
                "\",\"wechat_rewarded_id\":\"" + config.wechatRewardedAdId + "\",\"wechat_native_id\":\"" + config.wechatNativeAdId + "\"}";
            data.SetValue(null, JsonUtility.FromJson(json, data.FieldType));
            loaded.SetValue(null, true);
            Assert.That(AdBuildRuntimeConfig.IsNewIndependentWeChatProduct, Is.True);
            Assert.That(Game.Com.Network.LoginService.IsSupportedIdentityApp(appId), Is.True, "Formal products need their own identity exchange");
            Assert.That(AdBuildRuntimeConfig.GetIndependentWeChatProductName(appId), Is.EqualTo(name));
            var builderType = typeof(BuildTool.Config.BuildToolConfig).Assembly.GetType("BuildTool.Adapters.WeChatPlatformBuilder", true);
            var productName = builderType.GetMethod("GetIndependentProductName", flags);
            Assert.That(productName.Invoke(null, new object[] { appId }), Is.EqualTo(name));
            Assert.That(typeof(DataReportMgr).GetProperty("AnalyticsDisabledForProduct", flags).GetValue(null), Is.EqualTo(true));
            PlayerPrefsUtils.SetString(pref, "foreign_cached_slot");
#if UNITY_WEBGL && WECHAT_MINIGAME
            var resolve = typeof(WXAdWrapper).GetMethod("ResolveAdId", flags);
            Assert.That(resolve.Invoke(null, new object[] { pref, "foreign_default" }), Is.EqualTo(config.wechatRewardedAdId));
            foreach (string other in new[] { "wechat_ad_banner_id", "wechat_ad_interstitial_id", "unknown_slot" })
                Assert.That(resolve.Invoke(null, new object[] { other, "foreign_default" }), Is.EqualTo(""));
#endif
#if WECHAT_MINIGAME
            var p8 = new P8PlatformsSDK();
            p8.Init((a, b) => { });
            Assert.That(typeof(P8PlatformsSDK).GetField("_enabled", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(p8), Is.EqualTo(false));
            Assert.That(DouyinSDKMgr.IsSidebarPlatformEnabled, Is.False);
#endif
        }
        finally
        {
            loaded.SetValue(null, oldLoaded);
            data.SetValue(null, oldData);
            if (hadPref) PlayerPrefsUtils.SetString(pref, oldPref); else PlayerPrefsUtils.DeleteKey(pref);
        }
    }

    [TestCase("wx56ffd5735d49973a", "Dingfeng")]
    [TestCase("wx6fa25d2079a71097", "Shilian")]
    public void LoadingScene_ShowsOnlyOwnLogo(string appId, string variant)
    {
        const string path = "Assets/Scenes/Loading.unity";
        var previous = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            var entries = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PlatformUINodeVisibility>(true))
                .SelectMany(component => component.Entries).Where(entry => entry.node != null && entry.node.name.StartsWith("BgIcon")).ToArray();
            foreach (string otherApp in new[] { "wx56ffd5735d49973a", "wx6fa25d2079a71097" }.Where(value => value != appId))
                Assert.That(entries.Where(entry => entry.node.name == "BgIcon " + variant).Any(entry => PlatformUINodeVisibility.IsActiveOnPlatform(entry, PlatformUINodeVisibility.TargetPlatform.Wechat, otherApp)), Is.False);
            var shown = entries.Where(entry => PlatformUINodeVisibility.IsActiveOnPlatform(entry,
                PlatformUINodeVisibility.TargetPlatform.Wechat, appId)).ToArray();
            Assert.That(shown.Length, Is.EqualTo(1));
            Assert.That(shown[0].node.name, Is.EqualTo("BgIcon " + variant));
            var image = shown[0].node.GetComponent<Image>();
            Assert.That(image.sprite, Is.Not.Null, "Root must supply the approved product PNG before build");
            Assert.That(AssetDatabase.GetAssetPath(image.sprite), Is.EqualTo("Assets/Resources1/GUI/Loading/Title " + variant + ".png"));
            Assert.That(image.preserveAspect, Is.True);
            foreach (var platform in new[] { PlatformUINodeVisibility.TargetPlatform.Douyin, PlatformUINodeVisibility.TargetPlatform.Other })
                Assert.That(PlatformUINodeVisibility.IsActiveOnPlatform(shown[0], platform, appId), Is.False);
            foreach (string oldApp in new[] { "wx4d6062397df765c0", "wx5cefe41aeab223dc", "wxa0fa3d9adafd5eea" })
                Assert.That(PlatformUINodeVisibility.IsActiveOnPlatform(shown[0], PlatformUINodeVisibility.TargetPlatform.Wechat, oldApp), Is.False);
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (opened && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
