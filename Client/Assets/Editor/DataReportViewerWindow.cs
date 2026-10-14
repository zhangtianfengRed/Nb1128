using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// DataReport 打点查看器（Editor 工具）。
/// 菜单：Tools/NumberBattle/Analytics/Data Report Viewer
/// </summary>
public class DataReportViewerWindow : EditorWindow
{
    private enum QuickFilter
    {
        All,
        LoginFlow,
        LevelEndFlow
    }

    private static readonly string[] QuickFilterLabels = { "All", "LoginFlow", "LevelEndFlow" };

    private Vector2 scroll;
    private string search = string.Empty;
    private QuickFilter quickFilter = QuickFilter.All;
    private bool autoScroll = true;

    [MenuItem("Tools/NumberBattle/Analytics/Data Report Viewer")]
    public static void Open()
    {
        var win = GetWindow<DataReportViewerWindow>("Data Report Viewer");
        win.minSize = new Vector2(760, 420);
        win.Show();
    }

    private void OnGUI()
    {
        DrawToolbar();

        DataReportDebug.Record[] list = GetFiltered();
        if (autoScroll && Event.current.type == EventType.Repaint)
        {
            scroll.y = float.MaxValue;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (list.Length == 0)
        {
            EditorGUILayout.HelpBox(
                "暂无 DataReport 记录。进入 Play 模式并触发埋点后会显示在这里；退出 Play 后会保留最后一轮结果，下一次进入 Play 时自动清空。",
                MessageType.Info);
        }
        else
        {
            foreach (DataReportDebug.Record record in list)
            {
                DrawRecord(record);
            }
        }
        EditorGUILayout.EndScrollView();

        Repaint();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("Search:", GUILayout.Width(50));
        search = GUILayout.TextField(search, EditorStyles.toolbarTextField, GUILayout.MinWidth(220));
        GUILayout.Space(8);
        quickFilter = (QuickFilter)GUILayout.Toolbar((int)quickFilter, QuickFilterLabels, EditorStyles.toolbarButton, GUILayout.Width(260));
        GUILayout.FlexibleSpace();
        GUILayout.Label($"Total {DataReportDebug.Records.Count}", EditorStyles.miniLabel, GUILayout.Width(72));
        autoScroll = GUILayout.Toggle(autoScroll, "AutoScroll", EditorStyles.toolbarButton, GUILayout.Width(90));

        if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(60)))
        {
            DataReportDebug.Clear();
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawRecord(DataReportDebug.Record record)
    {
        string payload = string.IsNullOrEmpty(record.propsJson) ? "{}" : record.propsJson;

        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(record.time ?? string.Empty, GUILayout.Width(90));
        EditorGUILayout.LabelField(record.state ?? string.Empty, GUILayout.Width(70));
        EditorGUILayout.LabelField(record.eventName ?? string.Empty, EditorStyles.boldLabel);

        if (GUILayout.Button("Copy", GUILayout.Width(60)))
        {
            EditorGUIUtility.systemCopyBuffer =
                $"{record.time} [{record.state}] {record.eventName}{Environment.NewLine}{payload}";
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.TextArea(payload, GUILayout.MinHeight(40));
        EditorGUILayout.EndVertical();
    }

    private DataReportDebug.Record[] GetFiltered()
    {
        var arr = DataReportDebug.Records.ToArray();
        string keyword = search != null ? search.Trim() : string.Empty;

        return arr.Where(record =>
            MatchesQuickFilter(record) &&
            MatchesKeyword(record, keyword))
            .ToArray();
    }

    private bool MatchesQuickFilter(DataReportDebug.Record record)
    {
        string eventName = record != null ? record.eventName : string.Empty;
        switch (quickFilter)
        {
            case QuickFilter.LoginFlow:
                return string.Equals(eventName, "LoginFlow", StringComparison.Ordinal);
            case QuickFilter.LevelEndFlow:
                return string.Equals(eventName, "LevelEndFlow", StringComparison.Ordinal);
            case QuickFilter.All:
            default:
                return true;
        }
    }

    private static bool MatchesKeyword(DataReportDebug.Record record, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return true;
        }

        return (record.eventName != null && record.eventName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) ||
               (record.propsJson != null && record.propsJson.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
