using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class WeChatBubuVariantContractTests
{
    private sealed class CountingAnalytics : IDataReportSystem
    {
        public int InitCalls;
        public int EventCalls;
        public void Init(string appKey, bool debug = false) { InitCalls++; }
        public void TrackEvent(string eventName, string propsJson) { EventCalls++; }
    }

    [TestCase("wx1e40d5c4672b1012", false)]
    [TestCase("wxa0fa3d9adafd5eea", false)]
    [TestCase("wx875db20ecac366b9", false)]
    [TestCase("wx4acbd76678156d21", false)]
    [TestCase("wx4d6062397df765c0", true)]
    [TestCase("wx5cefe41aeab223dc", true)]
    public void AnalyticsInitializationAndEventsRespectProductOptOut(string appId, bool enabled)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var loaded = typeof(AdBuildRuntimeConfig).GetField("loaded", flags);
        var data = typeof(AdBuildRuntimeConfig).GetField("data", flags);
        object oldLoaded = loaded.GetValue(null);
        object oldData = data.GetValue(null);
        try
        {
            data.SetValue(null, JsonUtility.FromJson("{\"app_id\":\"" + appId +
                "\",\"wechat_app_id\":\"" + appId + "\"}", data.FieldType));
            loaded.SetValue(null, true);
            var mgr = new DataReportMgr();
            var fake = new CountingAnalytics();
            typeof(DataReportMgr).GetField("_dataReportSystem", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(mgr, fake);
            mgr.Init();
            mgr.InitUmeng(new UmengConfig { AppKey = "test-only", ChannelId = "test" });
            mgr.EnsureInitialized();
            if (!enabled) { mgr.InitData(); mgr.InitUmengWithDefault(); }
            mgr.TrackEvent("test", "{}");
            mgr.TrackEvent("test", "key", 1);
            mgr.SetCurrentPlayerId("test-player");
            Assert.That(fake.InitCalls, Is.EqualTo(enabled ? 1 : 0));
            Assert.That(fake.EventCalls, Is.EqualTo(enabled ? 3 : 0));
            Assert.That(mgr.IsInitialized(), Is.EqualTo(enabled));
            var pending = typeof(DataReportMgr).GetField("_pendingEvents", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(mgr);
            Assert.That((int)pending.GetType().GetProperty("Count").GetValue(pending), Is.Zero);
            if (appId == "wxa0fa3d9adafd5eea" || AdBuildRuntimeConfig.IsNewIndependentWeChatApp(appId))
            {
                bool dataNexusEventSeen = false;
                Application.LogCallback capture = (message, stack, type) =>
                {
                    if (message.StartsWith("[TencentAdsMock] AD_PLACEMENT_SHOW")) dataNexusEventSeen = true;
                };
                Application.logMessageReceived += capture;
                try { new TencentAdsMgr().TrackRewardedPlacementShown(AdMgr.AdBizSlot.MainGetGold); }
                finally { Application.logMessageReceived -= capture; }
                Assert.That(dataNexusEventSeen, Is.True, "Umeng opt-out must not disable authorized DataNexus events.");
            }
        }
        finally { data.SetValue(null, oldData); loaded.SetValue(null, oldLoaded); }
    }

    [Test]
    public void BubuConfig_HasOwnConfirmedCommercialIntegration()
    {
        string text = File.ReadAllText(Path.Combine(Application.dataPath,
            "Editor/BuildTool/Configs/BuildToolConfig_WX_Bubu.asset"));
        Assert.That(text, Does.Contain("appId: wx1e40d5c4672b1012")
            .And.Contain("wechatAppId: wx1e40d5c4672b1012")
            .And.Contain("cdnBaseUrl: https://static2.zcoregames.com/bubuguoxianguang2026")
            .And.Contain("cdnPrefixPattern: v{version}/{platform}_Bubu")
            .And.Contain("outputRoot: BuildOutputBubu")
            .And.Contain("addressablesBuildPath: BuildArtifactsBubu/ServerData")
            .And.Contain("wechatProjectOutputDir: WXProjBubu")
            .And.Contain("wechatMemorySizeMb: 496")
            .And.Contain("steps: Init,AddressablesBuild,PlayerBuild,PostProcess,TencentAdsInject")
            .And.Contain("tencentAdsUserActionSetId: 1224016094")
            .And.Contain("tencentAdsSecretEnvVarName: DATANEXUS_BUBU_SECRET_KEY")
            .And.Contain("tencentAdsAutoTrack: 1")
            .And.Contain("wechatRewardedAdId: adunit-6eae2590d43b0356")
            .And.Contain("wechatNativeAdId: adunit-cc0207dc2cdd7c17")
            .And.Not.Contain("UmengInject").And.Not.Contain("xiaobingclg2026")
            .And.Not.Contain("cuipigongjianzhan2026"));
        foreach (string field in new[] { "wechatPrivateKeyPath", "wechatBannerAdId", "wechatInterstitialAdId",
            "douyinRewardedAdId", "douyinInterstitialAdId", "douyinBannerAdId" })
            Assert.That(Regex.IsMatch(text, @"(?m)^  " + field + @":[ \t]*\r?$"), Is.True, field);
    }

    [TestCase("wx1e40d5c4672b1012", "BgIcon Bubu", "bbb015ca91524ff9aa6be88e61b4eb51")]
    [TestCase("wxa0fa3d9adafd5eea", "BgIcon Xbgj", "ccc015ca91524ff9aa6be88e61b4eb51")]
    [TestCase("wx4d6062397df765c0", "BgIcon Cuipi", "9c4bc9ca91524ff9aa6be88e61b4eb51")]
    [TestCase("wx5cefe41aeab223dc", "BgIcon My Little Legion", "649102852cac41b28c5f990a96efb647")]
    public void LoadingScene_OnlyShowsMatchingProductLogo(string appId, string name, string guid)
    {
        const string scenePath = "Assets/Scenes/Loading.unity";
        var previousActiveScene = SceneManager.GetActiveScene();
        var scene = SceneManager.GetSceneByPath(scenePath);
        bool openedByTest = !scene.IsValid() || !scene.isLoaded;
        if (openedByTest)
            scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        try
        {
            var entries = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlatformUINodeVisibility>(true))
                .SelectMany(component => component.Entries)
                .Where(entry => entry.node != null && new[] { "BgIcon (2)", "BgIcon Cuipi", "BgIcon Bubu", "BgIcon Xbgj", "BgIcon My Little Legion" }.Contains(entry.node.name))
                .ToArray();
            Assert.That(entries.Length, Is.EqualTo(5));
            foreach (var entry in entries)
                Assert.That(PlatformUINodeVisibility.IsActiveOnPlatform(entry,
                    PlatformUINodeVisibility.TargetPlatform.Wechat, appId),
                    Is.EqualTo(entry.node.name == name), entry.node.name);
            var image = entries.Single(entry => entry.node.name == name).node.GetComponent<Image>();
            Assert.That(image.sprite, Is.Not.Null);
            Assert.That(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(image.sprite)), Is.EqualTo(guid));
            if (name == "BgIcon Bubu" || name == "BgIcon Xbgj") Assert.That(image.preserveAspect, Is.True);
        }
        finally
        {
            if (previousActiveScene.IsValid() && previousActiveScene.isLoaded)
                SceneManager.SetActiveScene(previousActiveScene);
            if (openedByTest && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
