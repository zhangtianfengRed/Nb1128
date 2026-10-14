using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class WXRewardedLifetimeTests
{
    private sealed class FakeAd : IWXRewardedAd
    {
        public Action<bool?> close;
        public Action<string> error;
        public readonly List<Action> shows = new List<Action>();
        public readonly List<Action<string>> showErrors = new List<Action<string>>();
        public readonly List<Action> loads = new List<Action>();
        public readonly List<Action<string>> loadErrors = new List<Action<string>>();
        public int destroyed;
        private bool loading;
        public void Subscribe(Action<bool?> c, Action<string> e) { close = c; error = e; }
        public void Unsubscribe() { close = null; error = null; }
        public void Show(Action ok, Action<string> fail)
        {
            Assert.IsFalse(loading, "Show must not race an outstanding explicit Load");
            shows.Add(ok); showErrors.Add(fail);
        }
        public void Load(Action ok, Action<string> fail)
        {
            Assert.IsFalse(loading, "Only one explicit Load may run");
            loading = true;
            loads.Add(() => { loading = false; ok(); });
            loadErrors.Add(e => { loading = false; fail(e); });
        }
        public void Destroy() { destroyed++; }
    }
    private readonly List<FakeAd> ads = new List<FakeAd>();
    private WXAdWrapper wrapper;
    private string id;
    private HashSet<int> existingObjects;
    private float audioVolume;
    private bool audioPause;
    [SetUp] public void SetUp()
    {
        ads.Clear(); id = "test-slot";
        existingObjects = new HashSet<int>(Resources.FindObjectsOfTypeAll<GameObject>().Select(o => o.GetInstanceID()));
        audioVolume = AudioListener.volume; audioPause = AudioListener.pause;
        wrapper = new WXAdWrapper(_ => { var ad = new FakeAd(); ads.Add(ad); return ad; }, () => id);
        wrapper.Init();
    }
    [TearDown] public void TearDown()
    {
        wrapper.CancelPendingReward();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && !existingObjects.Contains(go.GetInstanceID()) && go.scene.IsValid())
                UnityEngine.Object.DestroyImmediate(go);
        AudioListener.volume = audioVolume; AudioListener.pause = audioPause;
    }
    private void Show(Action success, Action<string> fail = null)
        => wrapper.ShowRewardedAdWithShown("FightRecruitRefresh", 1, null, success, fail);
    private AdMgr Manager()
    {
        var mgr = new AdMgr();
        typeof(AdMgr).GetField("platformWrapper", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mgr, wrapper);
        return mgr;
    }
    [Test] public void AdMgrThreeCompletedVideosReuseOneObjectWithoutExplicitPreload()
    {
        var mgr = Manager(); int rewards = 0;
        for (int i = 0; i < 3; i++)
        {
            mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, e => Assert.Fail(e));
            Assert.That(ads.Count, Is.EqualTo(1));
            ads[0].shows[i](); ads[0].close(true);
            Assert.That(rewards, Is.EqualTo(i + 1));
            Assert.That(ads[0].destroyed, Is.Zero, "AdMgr success must not destroy the cached WX object");
            Assert.IsNull(ads[0].close);
        }
        Assert.That(ads[0].loads.Count, Is.Zero);
    }
    [Test] public void FallbackLoadsOnlyOnceAndLateOldDelegatesCannotFinishNextRequest()
    {
        int rewards = 0;
        Show(() => rewards++, e => Assert.Fail(e));
        var ad = ads[0]; var oldClose = ad.close; var oldError = ad.error;
        ad.error("1000"); ad.showErrors[0]("not ready");
        ad.showErrors[0]("duplicate failure"); ad.error("prefetch timeout");
        Assert.That(ad.loads.Count, Is.EqualTo(1));
        ad.loads[0](); ad.shows[1](); ad.close(true);
        Show(() => rewards++, e => Assert.Fail(e)); ad.shows[2]();
        oldClose(true); oldError("late"); ad.showErrors[0]("late");
        Assert.That(rewards, Is.EqualTo(1));
        ad.close(true); Assert.That(rewards, Is.EqualTo(2));
        Assert.That(ads.Count, Is.EqualTo(1)); Assert.That(ad.destroyed, Is.Zero);
    }
    [TestCase(false)] [TestCase(true)]
    public void FailureOrCancellationReplacesObjectAndIgnoresOldEvents(bool cancel)
    {
        int rewards = 0; int failures = 0;
        Show(() => rewards++, _ => failures++);
        var old = ads[0]; var close = old.close; var error = old.error;
        old.showErrors[0]("not ready");
        if (cancel) wrapper.CancelPendingReward(); else old.loadErrors[0]("1000");
        Assert.That(old.destroyed, Is.EqualTo(1));
        Show(() => rewards++, _ => failures++);
        old.loads[0](); old.shows[0](); close(true); error("late");
        Assert.That(rewards, Is.Zero); Assert.That(old.shows.Count, Is.EqualTo(1));
        ads[1].shows[0](); ads[1].close(true);
        Assert.That(rewards, Is.EqualTo(1)); Assert.That(failures, Is.EqualTo(cancel ? 0 : 1));
    }
    [Test] public void AdMgrWatchdogDestroysPendingObjectAndLateCallbacksCannotReward()
    {
        var mgr = Manager(); int rewards = 0; int failures = 0;
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, _ => failures++);
        var old = ads[0]; var close = old.close;
        var pending = (Dictionary<int, TimeTaskDelegate>)typeof(AdMgr)
            .GetField("adLoadingTimeoutTaskByToken", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mgr);
        var timeout = pending.Values.Single();
        LogAssert.Expect(LogType.Error, new Regex("\\[AdMgr\\].*广告服务超时"));
        timeout();
        Assert.That(failures, Is.EqualTo(1)); Assert.That(old.destroyed, Is.EqualTo(1));
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, _ => failures++);
        old.shows[0](); close(true); old.showErrors[0]("late");
        Assert.That(rewards, Is.Zero);
        ads[1].shows[0](); ads[1].close(true);
        Assert.That(rewards, Is.EqualTo(1));
    }
    [Test] public void IncompleteCloseDoesNotRewardAndChangedSlotDestroysCachedObject()
    {
        int rewards = 0; int failures = 0;
        Show(() => rewards++, _ => failures++); ads[0].shows[0](); ads[0].close(false);
        Assert.That(rewards, Is.Zero); Assert.That(failures, Is.EqualTo(1));
        Assert.That(ads[0].destroyed, Is.Zero);
        Show(() => rewards++, e => Assert.Fail(e)); ads[0].shows[1](); ads[0].close(true);
        id = "changed-slot"; Show(() => rewards++, e => Assert.Fail(e));
        Assert.That(ads[0].destroyed, Is.EqualTo(1)); Assert.That(ads.Count, Is.EqualTo(2));
        ads[1].shows[0](); ads[1].close(true); Assert.That(rewards, Is.EqualTo(2));
    }

    [Test] public void AdMgrRepeatedIncompleteClosesReleaseBusyReuseCacheAndRejectLateCallbacks()
    {
        var mgr = Manager(); int rewards = 0; int failures = 0;
        var oldCloses = new List<Action<bool?>>(); var oldErrors = new List<Action<string>>();
        for (int i = 0; i < 3; i++)
        {
            mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, e =>
            { Assert.That(e, Is.EqualTo(WXRewardedRequest.IncompleteCloseMessage)); failures++; });
            Assert.That(ads.Count, Is.EqualTo(1));
            var ad = ads[0]; oldCloses.Add(ad.close); oldErrors.Add(ad.error);
            ad.shows[i](); ad.close(false); oldCloses[i](false); oldCloses[i](true);
            Assert.That(failures, Is.EqualTo(i + 1)); Assert.That(rewards, Is.Zero);
            Assert.That(ad.destroyed, Is.Zero); Assert.IsNull(ad.close);
            Assert.IsFalse((bool)typeof(AdMgr).GetField("rewardedInFlight", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mgr));
        }
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, e => Assert.Fail(e));
        ads[0].shows[3]();
        for (int i = 0; i < 3; i++)
        { oldCloses[i](true); oldErrors[i]("late"); ads[0].showErrors[i]("late"); ads[0].shows[i](); }
        Assert.That(rewards, Is.Zero);
        var finalClose = ads[0].close; finalClose(true); finalClose(true);
        Assert.That(rewards, Is.EqualTo(1)); Assert.That(failures, Is.EqualTo(3));
        Assert.That(ads.Count, Is.EqualTo(1)); Assert.That(ads[0].loads.Count, Is.Zero);
    }

    [Test] public void CancelledObjectSupportsOneFallbackAndFailedFallbackRecreatesOnlyNextRequest()
    {
        int rewards = 0; int failures = 0;
        Show(() => rewards++, _ => failures++); var ad = ads[0];
        ad.shows[0](); ad.close(false);
        Show(() => rewards++, _ => failures++);
        ad.showErrors[1]("not ready"); ad.showErrors[1]("duplicate");
        Assert.That(ad.loads.Count, Is.EqualTo(1));
        ad.loads[0](); ad.shows[2](); ad.close(false);
        Assert.That(failures, Is.EqualTo(2)); Assert.That(ad.destroyed, Is.Zero);
        Show(() => rewards++, _ => failures++);
        ad.showErrors[3]("not ready"); ad.loadErrors[1]("1000");
        Assert.That(failures, Is.EqualTo(3)); Assert.That(ad.destroyed, Is.EqualTo(1));
        Show(() => rewards++, _ => failures++);
        ads[1].shows[0](); ads[1].close(true);
        Assert.That(rewards, Is.EqualTo(1)); Assert.That(ads.Count, Is.EqualTo(2));
    }

    [Test] public void ErrorMessageMatchingCancellationStillDestroysFaultedObject()
    {
        int failures = 0;
        Show(() => Assert.Fail("No reward"), _ => failures++);
        ads[0].shows[0](); ads[0].error(WXRewardedRequest.IncompleteCloseMessage);
        Assert.That(failures, Is.EqualTo(1)); Assert.That(ads[0].destroyed, Is.EqualTo(1));
    }

    [Test] public void AdMgrRapidDuplicateClickDoesNotCancelFirstRequestAndRetryAfterCancelCompletes()
    {
        var mgr = Manager(); int rewards = 0; int cancelled = 0; int busyFailures = 0;
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, e =>
        { Assert.That(e, Is.EqualTo(WXRewardedRequest.IncompleteCloseMessage)); cancelled++; });
        var ad = ads[0]; var firstClose = ad.close;
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => Assert.Fail("Duplicate request rewarded"), e =>
        { Assert.That(e, Is.EqualTo("广告加载中，请稍后")); busyFailures++; });
        Assert.That(busyFailures, Is.EqualTo(1)); Assert.That(cancelled, Is.Zero);
        Assert.That(ads.Count, Is.EqualTo(1)); Assert.That(ad.shows.Count, Is.EqualTo(1));
        Assert.That(ad.destroyed, Is.Zero); Assert.AreSame(firstClose, ad.close);
        Assert.IsTrue((bool)typeof(AdMgr).GetField("rewardedInFlight", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mgr));
        ad.shows[0](); ad.close(false);
        Assert.That(cancelled, Is.EqualTo(1)); Assert.That(rewards, Is.Zero);
        mgr.ShowRewardedAd(AdMgr.AdBizSlot.FightRecruitRefresh, () => rewards++, e => Assert.Fail(e));
        Assert.That(ads.Count, Is.EqualTo(1)); Assert.That(ad.shows.Count, Is.EqualTo(2));
        ad.shows[1](); firstClose(true); Assert.That(rewards, Is.Zero);
        ad.close(true); Assert.That(rewards, Is.EqualTo(1)); Assert.That(ad.destroyed, Is.Zero);
    }
}
