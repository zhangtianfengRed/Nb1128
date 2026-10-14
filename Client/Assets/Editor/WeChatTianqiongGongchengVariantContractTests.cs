using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class WeChatTianqiongGongchengVariantContractTests
{
    [TestCase("Tianqiong", "wx875db20ecac366b9", "tianqiongfangxian2026", "adunit-5830fe6a30207eb3", "", "1223781287")]
    [TestCase("Gongcheng", "wx4acbd76678156d21", "gongchengxiaofendui2026", "adunit-0d00d33c696c3fb1", "adunit-113b0ce92551cb3a", "1223792925")]
    [TestCase("Bubu", "wx1e40d5c4672b1012", "bubuguoxianguang2026", "adunit-6eae2590d43b0356", "adunit-cc0207dc2cdd7c17", "1224016094")]
    [TestCase("Yiqichong", "wx2ae6ef6b52a007d8", "yiqichong09150955", "adunit-10cf73cb1d48c5fb", "adunit-120ec77a50a29935", "1224021982")]
    [TestCase("Zhenqian", "wx879a5d90c8a4c94b", "zhenqianduijue09181118", "adunit-9387258f2c4e56d4", "adunit-339b5520a889ea3f", "1224272874")]
    public void Config_IndependentIdentity_OwnConfirmedAnalytics(string variant, string appId, string prefix, string rewarded, string native, string source)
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
        Assert.That(config.wechatRewardedAdId, Is.EqualTo(rewarded));
        Assert.That(config.wechatNativeAdId ?? "", Is.EqualTo(native));
        Assert.That(config.wechatInterstitialAdId, Is.Null.Or.Empty);
        Assert.That(config.wechatBannerAdId, Is.Null.Or.Empty);
        Assert.That(config.douyinRewardedAdId, Is.Null.Or.Empty);
        Assert.That(config.steps, Does.Not.Contain("P8SDKInject").And.Not.Contain("UmengInject")
            .And.Contain("TencentAdsInject").And.Not.Contain("CDNUpload").And.Not.Contain("Deploy"));
        Assert.That(config.tencentAdsUserActionSetId, Is.EqualTo(source));
        Assert.That(config.tencentAdsSecretEnvVarName, Is.EqualTo("DATANEXUS_" + variant.ToUpperInvariant() + "_SECRET_KEY"));
        Assert.That(config.tencentAdsAutoTrack, Is.True);
        Assert.That(config.wechatPrivateKeyPath, Is.Null.Or.Empty);
    }

    [TestCase("Tianqiong", "wx875db20ecac366b9", "天穹防线")]
    [TestCase("Gongcheng", "wx4acbd76678156d21", "攻城小分队")]
    [TestCase("Bubu", "wx1e40d5c4672b1012", "步步过险关")]
    [TestCase("Yiqichong", "wx2ae6ef6b52a007d8", "一齐冲")]
    [TestCase("Zhenqian", "wx879a5d90c8a4c94b", "阵前对决")]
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
            Assert.That(AdBuildRuntimeConfig.GetIndependentWeChatProductName(appId), Is.EqualTo(name));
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

    [TestCase("wx875db20ecac366b9", "Tianqiong")]
    [TestCase("wx4acbd76678156d21", "Gongcheng")]
    [TestCase("wx1e40d5c4672b1012", "Bubu")]
    [TestCase("wx2ae6ef6b52a007d8", "Yiqichong")]
    [TestCase("wx879a5d90c8a4c94b", "Zhenqian")]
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
