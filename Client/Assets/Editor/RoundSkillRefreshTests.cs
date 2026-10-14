using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class RoundSkillRefreshTests
{
    private sealed class FakeRewardedSdk : IWXRewardedAd
    {
        public Action<bool?> close;
        public Action<string> error;
        public int destroyed;
        public void Subscribe(Action<bool?> onClose, Action<string> onError) { close = onClose; error = onError; }
        public void Unsubscribe() { close = null; error = null; }
        public void Destroy() { destroyed++; }
        public readonly List<Action> shown = new List<Action>();
        public readonly List<Action<string>> showFailed = new List<Action<string>>();
        public readonly List<Action> loaded = new List<Action>();
        public readonly List<Action<string>> loadFailed = new List<Action<string>>();
        public void Show(Action ok, Action<string> fail) { shown.Add(ok); showFailed.Add(fail); }
        public void Load(Action ok, Action<string> fail) { loaded.Add(ok); loadFailed.Add(fail); }
    }
    private Dictionary<string, object> refs;
    private object savedSkills;
    private bool hadSkills;
    private RoundSkillContext previousContext;
    private static void Set(object target, string name, object value)
    {
        target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(target, value);
    }
    [SetUp] public void SetUp()
    {
        previousContext = RoundSkillContext.Current;
        refs = (Dictionary<string, object>)typeof(RefMgr).GetField("refDics", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(RefMgr.Instance);
        hadSkills = refs.TryGetValue("tb_skill_ref", out savedSkills);
        refs["tb_skill_ref"] = new Dictionary<int, SkillRef>
        {
            {1, new SkillRef { id = 1, teamId = 42, type = 0 }},
            {2, new SkillRef { id = 2, teamId = 42, type = 0 }},
            {3, new SkillRef { id = 3, teamId = 42, type = 0 }}
        };
    }
    [TearDown] public void TearDown()
    {
        if (hadSkills) refs["tb_skill_ref"] = savedSkills; else refs.Remove("tb_skill_ref");
        RoundSkillContext.Current = previousContext;
    }
    private RoundSkillMgr CreateManager(out RoundSkillContext owner)
    {
        owner = new RoundSkillContext { options = new List<RoundSkillOption> { new RoundSkillOption() }, pickNum = 1 };
        RoundSkillContext.Current = owner;
        var mgr = new RoundSkillMgr();
        object session = Activator.CreateInstance(typeof(RoundSkillMgr).Assembly.GetType("RoundSkillSession"), true);
        Set(session, "context", owner);
        // These data constructors initialize unrelated save/prop systems; this fixture only needs enemyData.
        var map = (MapData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(MapData));
        map.enemyData = (EnemyData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(EnemyData));
        Set(session, "mapData", map);
        Set(session, "roundSkillRef", new RoundSkillRef { maxNum = 3, chooseNum = 1, teamId1 = 42, teamW1 = 1 });
        Set(session, "playerUnitOptions", owner.options);
        Set(session, "playerUnitOptionNum", 3);
        Set(session, "playerUnitPickNum", 1);
        Set(session, "currentPlayerStage", Enum.ToObject(typeof(RoundSkillMgr).Assembly.GetType("ERoundChoicePanelStage"), 1));
        Set(mgr, "session", session); Set(mgr, "refreshRemain", 3);
        return mgr;
    }
    [Test] public void ThreeSuccessfulRefreshesKeepChoicesAndFourthDoesNotConsume()
    {
        var mgr = CreateManager(out var owner);
        for (int i = 0; i < 3; i++)
        {
            Assert.IsTrue(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out var options, out _));
            Assert.That(options.Count, Is.EqualTo(3));
            Assert.AreSame(options, owner.options);
            Assert.That(owner.pickNum, Is.EqualTo(1));
            Assert.That(mgr.RefreshRemain, Is.EqualTo(2 - i));
        }
        var last = owner.options;
        Assert.IsFalse(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _));
        Assert.AreSame(last, owner.options); Assert.That(mgr.RefreshRemain, Is.Zero);
    }
    [Test] public void CancelledVideosKeepActualChoicesAndCountThenCompletedRetryConsumesExactlyOnce()
    {
        var mgr = CreateManager(out var owner); var before = owner.options;
        var sdk = new FakeRewardedSdk(); int creates = 0; int failures = 0; int rewards = 0;
        var wrapper = new WXAdWrapper(_ => { creates++; return sdk; }, () => "test-slot");
        wrapper.Init();
        Action begin = () => wrapper.ShowRewardedAd("FightRecruitRefresh", 1, () =>
        {
            Assert.IsTrue(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _)); rewards++;
        }, e => { Assert.That(e, Is.EqualTo(WXRewardedRequest.IncompleteCloseMessage)); failures++; });
        var oldCloses = new List<Action<bool?>>();
        for (int i = 0; i < 3; i++)
        {
            begin(); oldCloses.Add(sdk.close); sdk.shown[i](); sdk.close(false);
            Assert.AreSame(before, owner.options); Assert.That(mgr.RefreshRemain, Is.EqualTo(3));
            Assert.That(owner.pickNum, Is.EqualTo(1)); Assert.That(rewards, Is.Zero);
        }
        begin(); sdk.shown[3]();
        foreach (var staleClose in oldCloses) staleClose(true);
        Assert.AreSame(before, owner.options); Assert.That(mgr.RefreshRemain, Is.EqualTo(3));
        var finalClose = sdk.close; finalClose(true); finalClose(true);
        Assert.That(mgr.RefreshRemain, Is.EqualTo(2)); Assert.That(rewards, Is.EqualTo(1));
        Assert.That(owner.options.Count, Is.EqualTo(3)); Assert.That(owner.pickNum, Is.EqualTo(1));
        Assert.That(failures, Is.EqualTo(3)); Assert.That(creates, Is.EqualTo(1)); Assert.That(sdk.destroyed, Is.Zero);
    }

    [Test] public void CancelledAndUnavailableAdsHaveDistinctRetryPrompts()
    {
        Assert.That(RoundSkillView.GetRefreshAdFailurePrompt(WXRewardedRequest.IncompleteCloseMessage), Is.EqualTo("未完整观看，未刷新"));
        Assert.That(RoundSkillView.GetRefreshAdFailurePrompt("code=1000 广告加载失败"), Is.EqualTo("广告暂时加载失败，请重试"));
    }
    [Test] public void ThreeVideoRequestsEachShowAndOnlyCompletedCloseRefreshesChoices()
    {
        var mgr = CreateManager(out var owner);
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int rewards = 0; int shown = 0; int failures = 0;
        for (int i = 0; i < 3; i++)
        {
            var before = owner.options;
            request.Begin(sdk.Show, sdk.Load, () => shown++, () =>
            {
                Assert.IsTrue(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _));
                rewards++;
            }, _ => failures++);
            Assert.That(sdk.shown.Count, Is.EqualTo(i + 1));
            request.Close(null); request.Close(true); // no actual Show yet
            Assert.AreSame(before, owner.options);
            Assert.That(mgr.RefreshRemain, Is.EqualTo(3 - i));
            sdk.shown[i](); request.Close(true); request.Close(true);
            Assert.That(rewards, Is.EqualTo(i + 1));
            Assert.That(mgr.RefreshRemain, Is.EqualTo(2 - i));
            Assert.That(owner.options.Count, Is.EqualTo(3));
            Assert.That(owner.pickNum, Is.EqualTo(1));
            Assert.IsFalse(request.Pending);
        }
        Assert.That(shown, Is.EqualTo(3)); Assert.That(failures, Is.Zero);
    }
    [Test] public void GlobalErrorBeforeShowFailureDoesNotCancelFallbackOrRecursivelyLoad()
    {
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int rewards = 0; int failures = 0;
        request.Begin(sdk.Show, sdk.Load, null, () => rewards++, _ => failures++);
        request.Error("1002 no fill"); request.Error("prefetch error");
        Assert.That(sdk.loaded.Count, Is.Zero); Assert.That(failures, Is.Zero);
        sdk.showFailed[0]("not ready");
        Assert.That(sdk.loaded.Count, Is.EqualTo(1));
        request.Error("late prefetch error"); sdk.loaded[0](); sdk.loaded[0]();
        Assert.That(sdk.shown.Count, Is.EqualTo(2));
        sdk.shown[0](); request.Close(true); Assert.That(rewards, Is.Zero);
        sdk.shown[1](); request.Close(true);
        Assert.That(rewards, Is.EqualTo(1)); Assert.That(failures, Is.Zero);
    }
    [Test] public void ThirdFailedVideoKeepsChoicesAndCountThenRetrySucceeds()
    {
        var mgr = CreateManager(out var owner);
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int failures = 0;
        Action begin = () => request.Begin(sdk.Show, sdk.Load, null,
            () => Assert.IsTrue(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _)), _ => failures++);
        begin(); sdk.shown[0](); request.Close(true);
        begin(); sdk.shown[1](); request.Close(true);
        var before = owner.options;
        begin(); request.Error("1002"); sdk.showFailed[2]("not ready");
        request.Error("1002"); sdk.loadFailed[0]("no fill");
        Assert.That(failures, Is.EqualTo(1)); Assert.IsFalse(request.Pending);
        Assert.AreSame(before, owner.options); Assert.That(mgr.RefreshRemain, Is.EqualTo(1));
        begin(); sdk.loaded[0](); sdk.shown[2]();
        Assert.That(sdk.shown.Count, Is.EqualTo(4)); Assert.AreSame(before, owner.options);
        sdk.shown[3](); request.Close(true);
        Assert.That(mgr.RefreshRemain, Is.Zero); Assert.That(owner.options.Count, Is.EqualTo(3));
        Assert.That(owner.pickNum, Is.EqualTo(1));
    }
    [Test] public void EarlyCloseAndCancelledCallbacksNeverRefresh()
    {
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int rewards = 0; int failures = 0;
        request.Begin(sdk.Show, sdk.Load, null, () => rewards++, _ => failures++);
        sdk.shown[0](); request.Close(false); request.Close(true);
        Assert.That(failures, Is.EqualTo(1)); Assert.That(rewards, Is.Zero);
        request.Begin(sdk.Show, sdk.Load, null, () => rewards++, _ => failures++);
        request.Cancel(); sdk.showFailed[1]("late"); sdk.shown[1](); request.Close(null);
        Assert.That(sdk.loaded.Count, Is.Zero); Assert.That(rewards, Is.Zero);
        Assert.That(failures, Is.EqualTo(1));
    }
    [TestCase(false)]
    [TestCase(true)]
    public void RetryShowFailureOrPlaybackErrorFinishesExactlyOnce(bool playbackError)
    {
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int rewards = 0; int failures = 0;
        request.Begin(sdk.Show, sdk.Load, null, () => rewards++, _ => failures++);
        sdk.showFailed[0]("not ready"); sdk.loaded[0]();
        if (playbackError)
        {
            sdk.shown[1](); request.Error("playback network failure");
        }
        else sdk.showFailed[1]("retry show failure");
        request.Error("duplicate error"); request.Close(true); sdk.shown[1](); sdk.loadFailed[0]("late");
        Assert.That(failures, Is.EqualTo(1)); Assert.That(rewards, Is.Zero);
        Assert.IsFalse(request.Pending); Assert.That(sdk.loaded.Count, Is.EqualTo(1));
    }
    [Test] public void CancellingFallbackInvalidatesLoadWithoutShowingOrRewarding()
    {
        var sdk = new FakeRewardedSdk(); var request = new WXRewardedRequest();
        int rewards = 0; int failures = 0;
        request.Begin(sdk.Show, sdk.Load, null, () => rewards++, _ => failures++);
        sdk.showFailed[0]("not ready"); request.Cancel();
        sdk.loaded[0](); sdk.loadFailed[0]("late error"); request.Close(true);
        Assert.That(sdk.shown.Count, Is.EqualTo(1)); Assert.That(rewards, Is.Zero);
        Assert.That(failures, Is.Zero); Assert.IsFalse(request.Pending);
    }
    [Test] public void TicketRoutingAndProductionSdkBindingSourceContract()
    {
        // Static wiring guard only: actual PropMgr inventory/UI/JS SDK needs device validation.
        string root = UnityEngine.Application.dataPath;
        string helper = System.IO.File.ReadAllText(root + "/Src/Game/Modules/Fight/FightAdHelper.cs");
        string view = System.IO.File.ReadAllText(root + "/Src/Game/Modules/Fight/RoundRecruit/UI/RoundSkillView.cs");
        string wrapper = System.IO.File.ReadAllText(root + "/Src/Game/Modules/Ad/Platform/WXAdWrapper.cs");
        StringAssert.Contains("if (hasTicket)", helper);
        StringAssert.Contains("UseAdFreeTicket();", helper);
        StringAssert.Contains("AdMgr.Instance.ShowRewardedAd(slot, onSuccess, onFailed, rewardWasApplied)", helper);
        StringAssert.Contains("优先使用免广告券", view);
        StringAssert.Contains("已使用免广告券，刷新成功", view);
        StringAssert.Contains("rewardedLifetime.Show(rewardedAdId", wrapper);
        StringAssert.Contains("request.Begin(owner.Show, owner.Load", wrapper);
        StringAssert.Contains("ad.Show(_ => ok()", wrapper);
        StringAssert.Contains("ad.Load(_ => ok()", wrapper);
        StringAssert.Contains("onClose(res == null ? (bool?)null : res.isEnded)", wrapper);
        StringAssert.Contains("request.Error(error)", wrapper);
        StringAssert.Contains("rewardedLifetime?.CancelPending()", wrapper);
    }
    [Test] public void EmptyGenerationKeepsOriginalOptionsAndAllowance()
    {
        var mgr = CreateManager(out var owner); var before = owner.options;
        refs["tb_skill_ref"] = new Dictionary<int, SkillRef>();
        Assert.IsFalse(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _));
        Assert.AreSame(before, owner.options); Assert.That(mgr.RefreshRemain, Is.EqualTo(3));
    }
    [Test] public void OldContextCannotMutateNewSession()
    {
        var mgr = CreateManager(out var owner); var before = owner.options;
        Assert.IsFalse(mgr.TryConsumeRefreshAndRebuildPlayerOptions(new RoundSkillContext(), out _, out _));
        Assert.AreSame(before, owner.options); Assert.That(mgr.RefreshRemain, Is.EqualTo(3));
        RoundSkillContext.Current = new RoundSkillContext();
        Assert.IsFalse(mgr.TryConsumeRefreshAndRebuildPlayerOptions(owner, out _, out _));
    }
    [Test] public void ThreeThirtySecondAdsDoNotConsumeChoiceTime()
    {
        var clock = new RoundSkillSelectionClock(); clock.Reset(57, 0);
        float now = 0;
        for (int i = 0; i < 3; i++)
        {
            now += 2; Assert.IsFalse(clock.Tick(now, false));
            now += 30; Assert.IsFalse(clock.Tick(now, true));
            clock.Resume(now); Assert.IsFalse(clock.Tick(now + 0.01f, false));
            now += 0.01f;
        }
        Assert.That(clock.Remaining, Is.EqualTo(51).Within(0.01f));
    }
    [Test] public void ResumeWithoutBackgroundFramesStillExcludesWholeAd()
    {
        var clock = new RoundSkillSelectionClock(); clock.Reset(57, 0);
        clock.Tick(5, false); clock.Resume(65);
        Assert.IsFalse(clock.Tick(65.1f, false));
        Assert.That(clock.Remaining, Is.EqualTo(52));
        Assert.IsTrue(clock.Tick(118, false));
    }
    [Test] public void DuplicateAndLateCallbacksCannotCompleteAnotherRefresh()
    {
        var state = new RoundSkillRefreshOperation(); int first = state.Begin();
        Assert.IsTrue(state.TryComplete(first)); Assert.IsFalse(state.TryComplete(first));
        int second = state.Begin(); Assert.IsFalse(state.TryComplete(first)); Assert.IsTrue(state.Pending);
        state.Cancel(); int third = state.Begin(); Assert.IsFalse(state.TryComplete(second));
        Assert.IsTrue(state.TryComplete(third)); Assert.IsFalse(state.Pending);
    }
    [Test] public void ViewCannotAutoConfirmOrSelectDuringAdOrAfterContextReplacement()
    {
        var go = new UnityEngine.GameObject("recruit-test");
        try
        {
            var view = go.AddComponent<RoundSkillView>();
            int confirmed = 0;
            var owner = new RoundSkillContext { options = new List<RoundSkillOption> { new RoundSkillOption() }, onConfirm = _ => confirmed++ };
            RoundSkillContext.Current = owner;
            Set(view, "shownContext", owner); Set(view, "options", owner.options); Set(view, "pickNum", 1);
            var state = (RoundSkillRefreshOperation)typeof(RoundSkillView).GetField("refreshOperation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
            state.Begin();
            foreach (var method in new[] { "AutoPickAndConfirm", "OnStartAttackAutoPick", "ConfirmPickedNoPrompt" })
                typeof(RoundSkillView).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            Assert.That(confirmed, Is.Zero);
            state.Cancel(); RoundSkillContext.Current = new RoundSkillContext();
            typeof(RoundSkillView).GetMethod("AutoPickAndConfirm", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            Assert.That(confirmed, Is.Zero);
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    [Test] public void FailedViewRequestFinishesOnceKeepsChoicesAndCancelInvalidatesLateCallback()
    {
        var go = new UnityEngine.GameObject("recruit-failure-test");
        try
        {
            var view = go.AddComponent<RoundSkillView>();
            var owner = new RoundSkillContext { options = new List<RoundSkillOption> { new RoundSkillOption() } };
            RoundSkillContext.Current = owner;
            Set(view, "shownContext", owner); Set(view, "options", owner.options);
            var state = (RoundSkillRefreshOperation)typeof(RoundSkillView).GetField("refreshOperation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
            var finish = typeof(RoundSkillView).GetMethod("FinishRefreshOperation", BindingFlags.Instance | BindingFlags.NonPublic);
            int token = state.Begin();
            Assert.IsTrue((bool)finish.Invoke(view, new object[] { owner, token }));
            Assert.IsFalse(state.Pending); Assert.AreSame(owner, RoundSkillContext.Current);
            Assert.AreSame(owner.options, typeof(RoundSkillView).GetField("options", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view));
            Assert.IsFalse((bool)finish.Invoke(view, new object[] { owner, token }));
            token = state.Begin();
            typeof(RoundSkillView).GetMethod("CancelRefreshOperation", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(view, null);
            Assert.IsFalse(state.Pending);
            Assert.IsFalse((bool)finish.Invoke(view, new object[] { owner, token }));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
}
