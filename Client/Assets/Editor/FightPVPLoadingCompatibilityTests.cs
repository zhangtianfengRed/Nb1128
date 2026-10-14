using System.IO;
using NUnit.Framework;
using UnityEngine;

public sealed class FightPVPLoadingCompatibilityTests
{
    [Test]
    public void MatchEntry_HasRealtimeWatchdogAndIdempotentTransition()
    {
        string sourcePath = Path.Combine(
            Application.dataPath,
            "Src",
            "Game",
            "Modules",
            "Fight",
            "PVP",
            "FightPVPLoadingView.cs");
        string source = File.ReadAllText(sourcePath).Replace("\r\n", "\n");

        Assert.That(source, Does.Contain(
            "this.matchWatchdogDeadlineRealtime = Time.realtimeSinceStartup\n"
            + "            + MATCH_DURATION_SECONDS\n"
            + "            + MATCH_WATCHDOG_GRACE_SECONDS;"));
        Assert.That(source, Does.Contain(
            "Time.realtimeSinceStartup >= this.matchWatchdogDeadlineRealtime"));
        Assert.That(source, Does.Contain("this.matchTimerCallback = () => this.TryCompleteMatch(token);"));
        Assert.That(source, Does.Contain("if (!this.IsCurrentMatchSession(token) || !this.isStartCheck) return;"),
            "Timer and watchdog can arrive in either order; the transition must be single-entry and session-bound.");
        Assert.That(source, Does.Contain(
            "this.matchWatchdogDeadlineRealtime = -1f;\n"
            + "        this.matchLoadFinished = false;"),
            "ResetState must disarm the view-owned watchdog before reuse or close.");
        Assert.That(source, Does.Not.Contain("this.matchLoadToken = 0;"));
    }

    [Test]
    public void SessionGate_RejectsInactiveAndStaleCallbacks()
    {
        Assert.That(FightPVPLoadingView.CanAdvanceMatchSession(4, 4, true), Is.True);
        Assert.That(FightPVPLoadingView.CanAdvanceMatchSession(3, 4, true), Is.False);
        Assert.That(FightPVPLoadingView.CanAdvanceMatchSession(4, 4, false), Is.False);
    }

    [Test]
    public void MatchSuccess_RendersThenReleasesMainBeforeFullPreload()
    {
        string sourcePath = Path.Combine(Application.dataPath, "Src", "Game", "Modules", "Fight", "PVP", "FightPVPLoadingView.cs");
        string source = File.ReadAllText(sourcePath).Replace("\r\n", "\n");
        int method = source.IndexOf("private IEnumerator PreloadThenEnterFight", System.StringComparison.Ordinal);
        int frame = source.IndexOf("yield return null;", method, System.StringComparison.Ordinal);
        int unload = source.IndexOf("MainUIResourceReleaser.UnloadForFight()", method, System.StringComparison.Ordinal);
        int preload = source.IndexOf("FightUnitAddressablesPreloader.PreloadForEnemyData", method, System.StringComparison.Ordinal);

        Assert.That(method, Is.GreaterThanOrEqualTo(0));
        Assert.That(frame, Is.GreaterThan(method));
        Assert.That(unload, Is.GreaterThan(frame));
        Assert.That(preload, Is.GreaterThan(unload));
        Assert.That(source, Does.Contain("MAIN_UNLOAD_TIMEOUT_SECONDS"));
        Assert.That(source, Does.Not.Contain("ConservativePreloadDuringMatching"));
        Assert.That(source, Does.Not.Contain("loadAssets: true"),
            "Matching-stage load prewarm had no cancellation owner and must remain disabled.");
    }

    [Test]
    public void MiniGamePreloader_IsSerialGenerationBoundAndDoesNotOverlapFallback()
    {
        string sourcePath = Path.Combine(Application.dataPath, "Src", "Game", "Modules", "Fight", "FightUnitAddressablesPreloader.cs");
        string source = File.ReadAllText(sourcePath).Replace("\r\n", "\n");

        Assert.That(source, Does.Contain("private const int MAX_CONCURRENT_LOADS = 1;"));
        Assert.That(source, Does.Contain("#if WECHAT_MINIGAME\n"));
        Assert.That(source, Does.Not.Contain("#if WECHAT_MINIGAME || DOUYIN_MINIGAME"));
        Assert.That(source, Does.Contain("private const bool ALLOW_PER_KEY_DOWNLOAD_FALLBACK = false;"));
        Assert.That(source, Does.Contain("int generation = ++s_preloadGeneration;"));
        Assert.That(source, Does.Contain("if (generation != s_preloadGeneration) yield break;"));
        Assert.That(source, Does.Contain("s_preloadGeneration++;"));
    }

    [Test]
    public void Cancel_WaitsForOutstandingUnloadBeforeRebuildingMain()
    {
        string sourcePath = Path.Combine(Application.dataPath, "Src", "Game", "Modules", "Fight", "PVP", "FightPVPLoadingView.cs");
        string source = File.ReadAllText(sourcePath).Replace("\r\n", "\n");
        int method = source.IndexOf("private IEnumerator ReturnToMainAfterUnload", System.StringComparison.Ordinal);
        int waitExisting = source.IndexOf("this.mainUnloadOperation != null && !this.mainUnloadOperation.isDone", method, System.StringComparison.Ordinal);
        int finalUnload = source.IndexOf("Resources.UnloadUnusedAssets()", method, System.StringComparison.Ordinal);
        int waitFinal = source.IndexOf("finalUnload != null && !finalUnload.isDone", method, System.StringComparison.Ordinal);
        int reopen = source.IndexOf("PanelOpen.Main();", method, System.StringComparison.Ordinal);

        Assert.That(waitExisting, Is.GreaterThan(method));
        Assert.That(finalUnload, Is.GreaterThan(waitExisting));
        Assert.That(waitFinal, Is.GreaterThan(finalUnload));
        Assert.That(reopen, Is.GreaterThan(waitFinal));
    }
}
