using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class DataNexusIaaRuntimeTests
{
    private TencentAdsMgr mgr;
    private readonly List<string> events = new List<string>();
    [SetUp] public void SetUp() { mgr = new TencentAdsMgr(); events.Clear(); Application.logMessageReceived += Capture; }
    [TearDown] public void TearDown() { Application.logMessageReceived -= Capture; }
    private void Capture(string text, string stack, LogType type) { if (text.StartsWith("[TencentAdsMock]")) events.Add(text); }
    private void Set(string field, object value) { typeof(TencentAdsMgr).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mgr, value); }
    private void EnterSnapshot()
    {
        Set("levelEntered", true);
        Set("resultReported", false);
        Set("enteredLevelProps", new Dictionary<string, object> { { "level_id", 73 } });
    }
    [Test] public void PlacementIsNotNonRewardedImpression()
    {
        mgr.TrackRewardedPlacementShown(AdMgr.AdBizSlot.MainGetGold);
        Assert.That(events.Count, Is.EqualTo(1));
        Assert.That(events[0], Does.Contain("AD_PLACEMENT_SHOW"));
    }
    [Test] public void LoadAndTutorialAreIdempotentAndFinishNeedsStart()
    {
        mgr.TrackLoadFinish(); mgr.TrackLoadFinish(); mgr.TrackTutorialFinish();
        mgr.TrackTutorialStart(); mgr.TrackTutorialStart(); mgr.TrackTutorialFinish(); mgr.TrackTutorialFinish();
        Assert.That(events.Count, Is.EqualTo(3));
    }
    [Test] public void LocalLaunchNeverInventsRegistration()
    {
        mgr.PrepareLaunchLifecycle(); mgr.OnOpenIdReady("test-only-id");
        Assert.That(events.Exists(x => x.Contains("REGISTER") || x.Contains("RE_ACTIVE")), Is.False);
        Assert.That(events.Exists(x => x.Contains("test-only-id")), Is.False);
    }
    [Test] public void ServerLifecycleWaitsForIdentityAndIsOnceOnly()
    {
        mgr.OnServerUserLifecycle(false, 14);
        Assert.That(events, Is.Empty);
        mgr.OnOpenIdReady("test-only-id"); mgr.OnOpenIdReady("test-only-id");
        mgr.OnServerUserLifecycle(false, 14);
        Assert.That(events.FindAll(x => x.Contains("RE_ACTIVE")).Count, Is.EqualTo(1));
        Assert.That(events.Find(x => x.Contains("RE_ACTIVE")), Does.Contain("14"));
    }
    [Test] public void ResultUsesEnterSnapshotAndClosesExactlyOnce()
    {
        EnterSnapshot(); mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightBuff, mgr.CurrentBattleToken);
        mgr.TrackLevelResult(EFightBalanceType.Win); mgr.TrackLevelResult(EFightBalanceType.Out);
        Assert.That(events.FindAll(x => x.Contains("LEVEL_")).Count, Is.EqualTo(1));
        Assert.That(events.Find(x => x.Contains("LEVEL_PASS")), Does.Contain("\"level_id\":73").And.Contain("\"ad_cnt\":1"));
    }
    [Test] public void OldBattleOrLobbyRewardDoesNotPolluteCurrentLoop()
    {
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.MainGetGold, mgr.CurrentBattleToken);
        EnterSnapshot(); mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightBuff, mgr.CurrentBattleToken - 1);
        mgr.TrackLevelResult(EFightBalanceType.Out);
        Assert.That(events.Find(x => x.Contains("LEVEL_EXIT")), Does.Contain("\"ad_cnt\":0"));
    }
    [Test] public void VisibilityBindingKeepsSameContextAndResetsForNewPopup()
    {
        var obj = new GameObject("placement", typeof(RectTransform), typeof(UnityEngine.UI.Button));
        try
        {
            var button = obj.GetComponent<UnityEngine.UI.Button>();
            TencentAdPlacementVisibility.Bind(button, AdMgr.AdBizSlot.BuyItem);
            var tracker = obj.GetComponent<TencentAdPlacementVisibility>();
            var reported = typeof(TencentAdPlacementVisibility).GetField("reported", BindingFlags.Instance | BindingFlags.NonPublic);
            reported.SetValue(tracker, true);
            TencentAdPlacementVisibility.Bind(button, AdMgr.AdBizSlot.BuyItem);
            Assert.That(reported.GetValue(tracker), Is.True);
            TencentAdPlacementVisibility.Bind(button, AdMgr.AdBizSlot.BuyItem, newContext: true);
            Assert.That(reported.GetValue(tracker), Is.False);
            reported.SetValue(tracker, true);
            obj.SetActive(false);
            // This is an EditMode fixture: ordinary MonoBehaviours do not
            // receive PlayMode lifecycle messages. Exercise the actual handler.
            typeof(TencentAdPlacementVisibility).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tracker, null);
            Assert.That(reported.GetValue(tracker), Is.False);
        }
        finally { Object.DestroyImmediate(obj); }
    }
    [TestCase(0f, 1f)]
    [TestCase(1f, 0f)]
    [TestCase(0.0001f, 1f)]
    public void VisibilityZeroScaleResetsExposureWithoutReporting(float x, float y)
    {
        var obj = new GameObject("zero-scale-placement", typeof(RectTransform), typeof(UnityEngine.UI.Button));
        try
        {
            TencentAdPlacementVisibility.Bind(obj.GetComponent<UnityEngine.UI.Button>(), AdMgr.AdBizSlot.BuyItem);
            var tracker = obj.GetComponent<TencentAdPlacementVisibility>();
            var reported = typeof(TencentAdPlacementVisibility).GetField("reported", BindingFlags.Instance | BindingFlags.NonPublic);
            var frame = typeof(TencentAdPlacementVisibility).GetField("visibleFrame", BindingFlags.Instance | BindingFlags.NonPublic);
            reported.SetValue(tracker, true);
            frame.SetValue(tracker, 0);
            obj.transform.localScale = new Vector3(x, y, 1f);
            typeof(TencentAdPlacementVisibility).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tracker, null);
            Assert.That(reported.GetValue(tracker), Is.False);
            Assert.That(frame.GetValue(tracker), Is.EqualTo(-1));
            Assert.That(events, Is.Empty);
        }
        finally { Object.DestroyImmediate(obj); }
    }
}
