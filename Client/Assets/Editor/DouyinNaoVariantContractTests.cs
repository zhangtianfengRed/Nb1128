using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DouyinNaoVariantContractTests
{
    [Test]
    public void Config_IsIndependentAndHasNoUnenrolledSdkSteps()
    {
        var c = AssetDatabase.LoadAssetAtPath<BuildTool.Config.BuildToolConfig>(
            "Assets/Editor/BuildTool/Configs/BuildToolConfig_Douyin_Nao.asset");
        Assert.That(c, Is.Not.Null);
        Assert.That(c.appId, Is.EqualTo(AdBuildRuntimeConfig.NaoAppId));
        Assert.That(c.appId, Is.EqualTo("ttd651a0ec4837399007"));
        Assert.That(c.targetPlatform, Is.EqualTo("Douyin"));
        Assert.That(c.douyinRewardedAdId, Is.EqualTo("23gkg8gnki3n4bxtok"));
        Assert.That(c.douyinInterstitialAdId, Is.Null.Or.Empty);
        Assert.That(c.douyinBannerAdId, Is.Null.Or.Empty);
        Assert.That(c.cdnBaseUrl, Is.EqualTo("https://numberbattle.redtianfeng.xyz/naozigenbushang2026"));
        Assert.That(c.cdnPrefixPattern, Is.EqualTo("v{version}/{platform}_Nao"));
        Assert.That(c.aliyunBucket, Is.EqualTo("numberbattle"));
        Assert.That(c.aliyunEndpoint, Is.EqualTo("oss-cn-beijing.aliyuncs.com"));
        Assert.That(c.outputRoot, Is.EqualTo("BuildOutputNao"));
        Assert.That(c.addressablesBuildPath, Is.EqualTo("BuildArtifactsNao/ServerData"));
        Assert.That(c.douyinProjectOutputDir, Is.EqualTo("DouyinProjNao"));
        Assert.That(c.uploadToPlatform, Is.False, "CDN and publication are explicitly deferred.");
        Assert.That(c.buildDesc, Does.Contain("脑子跟不上"));
        Assert.That(NaoSidebarBranding.GameName, Is.EqualTo("脑子跟不上"));
        Assert.That(c.steps, Does.Not.Contain("P8SDKInject").And.Not.Contain("UmengInject")
            .And.Not.Contain("TencentAdsInject").And.Not.Contain("Deploy").And.Not.Contain("CDNUpload"));
        Assert.That(c.tencentAdsUserActionSetId, Is.Null.Or.Empty);
        Assert.That(c.wechatAppId, Is.Null.Or.Empty);
        Assert.That(c.steps.Split(','), Does.Contain("PerfPreprocess"),
            "Nao must strip foreign platform/product UI references before packaging.");
        Assert.That(c.stripPlatformUiNodes, Is.True);
    }

    [Test]
    public void LoadingScene_OnlyNaoLogoForNaoApp()
    {
        const string scenePath = "Assets/Scenes/Loading.unity";
        var previousActiveScene = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(scenePath);
        bool openedByTest = !scene.IsValid() || !scene.isLoaded;
        if (openedByTest)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var icons = scene.GetRootGameObjects().SelectMany(x =>
                x.GetComponentsInChildren<PlatformUINodeVisibility>(true))
                .SelectMany(x => x.Entries)
                .Where(e => e.node != null && e.node.name.StartsWith("BgIcon")).ToArray();
            var active = icons.Where(e => PlatformUINodeVisibility.IsActiveOnPlatform(e,
                PlatformUINodeVisibility.TargetPlatform.Douyin, AdBuildRuntimeConfig.NaoAppId)).ToArray();
            Assert.That(active.Length, Is.EqualTo(1));
            Assert.That(active[0].node.name, Is.EqualTo("BgIcon Nao"));
            var sprite = active[0].node.GetComponent<UnityEngine.UI.Image>().sprite;
            Assert.That(sprite, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo("Assets/Resources1/GUI/Loading/Title Nao.png"));
            foreach (string oldApp in new[] { "ttfb158da8640f364b07", "tt490a3fb7d76c738407" })
            {
                Assert.That(icons.Count(e => PlatformUINodeVisibility.IsActiveOnPlatform(e,
                    PlatformUINodeVisibility.TargetPlatform.Douyin, oldApp)), Is.EqualTo(1));
                Assert.That(PlatformUINodeVisibility.IsActiveOnPlatform(active[0],
                    PlatformUINodeVisibility.TargetPlatform.Douyin, oldApp), Is.False);
            }
        }
        finally
        {
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                SceneManager.SetActiveScene(previousActiveScene);
            if (openedByTest && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void NaoRuntime_RejectsForeignAdOverridesAndAnalytics()
    {
        Type type = typeof(AdBuildRuntimeConfig);
        var loaded = type.GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic);
        var data = type.GetField("data", BindingFlags.Static | BindingFlags.NonPublic);
        object oldLoaded = loaded.GetValue(null), oldData = data.GetValue(null);
        const string pref = "douyin_ad_rewarded_id";
        bool hadPref = PlayerPrefsUtils.HasKey(pref);
        string oldPref = PlayerPrefsUtils.GetString(pref, "");
        try
        {
            var json = "{\"app_id\":\"" + AdBuildRuntimeConfig.NaoAppId + "\",\"douyin_rewarded_id\":\"23gkg8gnki3n4bxtok\"}";
            data.SetValue(null, JsonUtility.FromJson(json, data.FieldType));
            loaded.SetValue(null, true);
            PlayerPrefsUtils.SetString(pref, "foreign_slot");
#if DOUYIN_MINIGAME
            var resolve = typeof(DouyinAdWrapper).GetMethod("ResolveAdId", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(resolve, Is.Not.Null);
            Assert.That(resolve.Invoke(null, new object[] { pref, "foreign_default" }), Is.EqualTo("23gkg8gnki3n4bxtok"));
            Assert.That(resolve.Invoke(null, new object[] { "douyin_ad_banner_id", "foreign_default" }), Is.EqualTo(""));
#endif
            var disabled = typeof(DataReportMgr).GetProperty("AnalyticsDisabledForProduct", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(disabled.GetValue(null), Is.EqualTo(true));
#if DOUYIN_MINIGAME || WECHAT_MINIGAME
            var sdk = new P8PlatformsSDK();
            bool continued = false;
            sdk.Init((a, b) => continued = true);
            Assert.That(continued, Is.True);
            Assert.That(typeof(P8PlatformsSDK).GetField("_enabled", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sdk), Is.EqualTo(false));
#endif
        }
        finally
        {
            loaded.SetValue(null, oldLoaded);
            data.SetValue(null, oldData);
            if (hadPref) PlayerPrefsUtils.SetString(pref, oldPref); else PlayerPrefsUtils.DeleteKey(pref);
        }
    }
}
