using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Exercises the real analytics state machine, not a reimplementation of it.
// This does not claim platform playback or live DataNexus acceptance.
public sealed class DataNexusRewardCountBoundaryTests
{
    private TencentAdsMgr mgr;
    private readonly List<string> captured = new List<string>();
    private DataReportMgr originalReporter;
    private List<DataReportDebug.Record> originalDebugRecords;
    private string originalDebugSnapshot;
    private const string DebugSnapshotKey = "NumberBattle.DataReportDebug.Snapshot";
    private static readonly FieldInfo ReporterInstance = typeof(BaseMgr<DataReportMgr>)
        .GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);

    [SetUp] public void SetUp()
    {
        mgr = new TencentAdsMgr();
        captured.Clear();
        originalDebugRecords = new List<DataReportDebug.Record>(DataReportDebug.Records);
        originalDebugSnapshot = SessionState.GetString(DebugSnapshotKey, string.Empty);
        originalReporter = (DataReportMgr)ReporterInstance.GetValue(null);
        // No Init: the fixture reporter cannot dispatch analytics externally.
        ReporterInstance.SetValue(null, new DataReportMgr());
        Application.logMessageReceived += Capture;
    }

    [TearDown] public void TearDown()
    {
        try
        {
            Application.logMessageReceived -= Capture;
            var records = (List<DataReportDebug.Record>)typeof(DataReportDebug)
                .GetField("records", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            records.Clear();
            records.AddRange(originalDebugRecords);
            SessionState.SetString(DebugSnapshotKey, originalDebugSnapshot);
        }
        finally
        {
            ReporterInstance.SetValue(null, originalReporter);
        }
    }

    private void Capture(string message, string stack, LogType type)
    {
        if (message.StartsWith("[TencentAdsMock]")) captured.Add(message);
    }

    private void Set(string name, object value)
    {
        typeof(TencentAdsMgr).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mgr, value);
    }

    private void Enter(int token, int levelId)
    {
        Set("levelEntered", true);
        Set("resultReported", false);
        Set("loopRewardedVideoCount", 0);
        Set("<CurrentBattleToken>k__BackingField", token);
        Set("enteredLevelProps", new Dictionary<string, object> { { "level_id", levelId } });
    }

    [Test]
    public void ThreeMatchingCompletionsAreIncludedInOneTerminalSnapshot()
    {
        Enter(4, 1001036);
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightRecruitRefresh, 4);
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightSpeedUp, 4);
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightBuff, 4);
        mgr.TrackLevelResult(EFightBalanceType.Win);
        mgr.TrackLevelResult(EFightBalanceType.Out);
        Assert.That(captured.FindAll(x => x.Contains("LEVEL_")).Count, Is.EqualTo(1));
        Assert.That(captured.Find(x => x.Contains("LEVEL_PASS")),
            Does.Contain("\"level_id\":1001036").And.Contain("\"ad_cnt\":3"));
    }

    [Test]
    public void PostResultSettlementCompletionCannotRewritePreviousOrPolluteNextBattle()
    {
        Enter(4, 1001036);
        mgr.TrackLevelResult(EFightBalanceType.Win);
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightSettlementDoubleReward, 4);
        Enter(5, 1001036);
        mgr.TrackRewardedVideoFinished(AdMgr.AdBizSlot.FightBuff, 4);
        mgr.TrackLevelResult(EFightBalanceType.Fail);
        Assert.That(captured.Find(x => x.Contains("LEVEL_PASS")), Does.Contain("\"ad_cnt\":0"));
        Assert.That(captured.Find(x => x.Contains("LEVEL_LOSE")), Does.Contain("\"ad_cnt\":0"));
        Assert.That(captured.FindAll(x => x.Contains("AD_VIDEO_FINISH")).Count, Is.EqualTo(2));
    }
}
