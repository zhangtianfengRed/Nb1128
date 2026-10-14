#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// DataReport 调试记录器（用于 Editor 下查看本轮运行时实际触发的上报内容）。
/// 使用 SessionState 保留上一轮 Play 结果，并在下一次进入 Play 时自动清空。
/// </summary>
[InitializeOnLoad]
public static class DataReportDebug
{
    public const string StateDispatch = "Dispatch";
    public const string StateQueued = "Queued";

    private const int MAX = 500;
    private const string SessionStateKey = "NumberBattle.DataReportDebug.Snapshot";

    [Serializable]
    public class Record
    {
        public string time;
        public string state;
        public string eventName;
        public string propsJson;
    }

    [Serializable]
    private class Snapshot
    {
        public List<Record> records = new List<Record>();
    }

    private static readonly List<Record> records = new List<Record>(MAX);

    public static IReadOnlyList<Record> Records => records;

    static DataReportDebug()
    {
        RestoreSnapshot();
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    public static void Clear()
    {
        records.Clear();
        SaveSnapshot();
    }

    public static void Add(string state, string eventName, string propsJson)
    {
        if (string.IsNullOrEmpty(state))
        {
            state = StateDispatch;
        }

        if (eventName == null)
        {
            eventName = string.Empty;
        }

        if (propsJson == null)
        {
            propsJson = string.Empty;
        }

        if (records.Count >= MAX)
        {
            records.RemoveAt(0);
        }

        records.Add(new Record
        {
            time = DateTime.Now.ToString("HH:mm:ss.fff"),
            state = state,
            eventName = eventName,
            propsJson = propsJson,
        });

        SaveSnapshot();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode)
        {
            Clear();
        }
    }

    private static void SaveSnapshot()
    {
        Snapshot snapshot = new Snapshot();
        snapshot.records.AddRange(records);
        SessionState.SetString(SessionStateKey, JsonUtility.ToJson(snapshot));
    }

    private static void RestoreSnapshot()
    {
        records.Clear();

        string json = SessionState.GetString(SessionStateKey, string.Empty);
        if (string.IsNullOrEmpty(json))
        {
            return;
        }

        try
        {
            Snapshot snapshot = JsonUtility.FromJson<Snapshot>(json);
            if (snapshot == null || snapshot.records == null)
            {
                return;
            }

            int startIndex = Mathf.Max(0, snapshot.records.Count - MAX);
            for (int i = startIndex; i < snapshot.records.Count; i++)
            {
                records.Add(snapshot.records[i]);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DataReportDebug] RestoreSnapshot failed: " + e.Message);
            SessionState.SetString(SessionStateKey, string.Empty);
        }
    }
}
#endif
