using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// P8SDK 上报可视化（Editor 工具）
/// 菜单：Tools/P8SDK/Upload Viewer
/// </summary>
public class P8ReportViewerWindow : EditorWindow
{
    private Vector2 scroll;
    private string search = "";
    private bool autoScroll = true;

    [MenuItem("Tools/P8SDK/Upload Viewer")]
    public static void Open()
    {
        var win = GetWindow<P8ReportViewerWindow>("P8 Upload Viewer");
        win.minSize = new Vector2(700, 400);
        win.Show();
    }

    private void OnGUI()
    {
        DrawToolbar();

        var list = GetFiltered();
        if (autoScroll && Event.current.type == EventType.Repaint)
        {
            // 当有新数据时自动滚到底部（简单处理：每帧跟随）
            scroll.y = float.MaxValue;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (list.Length == 0)
        {
            EditorGUILayout.HelpBox("暂无记录。请在运行过程中触发 P8SDK 上报（P8PlatformsSDK 会写入记录）。", MessageType.Info);
        }
        else
        {
            foreach (var r in list)
            {
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(r.time, GUILayout.Width(90));
                EditorGUILayout.LabelField(r.method, EditorStyles.boldLabel);
                if (GUILayout.Button("Copy", GUILayout.Width(60)))
                {
                    EditorGUIUtility.systemCopyBuffer = $"{r.time} {r.method}\n{r.payload}";
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.TextArea(r.payload, GUILayout.MinHeight(40));
                EditorGUILayout.EndVertical();
            }
        }
        EditorGUILayout.EndScrollView();

        Repaint(); // 实时刷新
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
        GUILayout.Label("Search:", GUILayout.Width(50));
        search = GUILayout.TextField(search, EditorStyles.toolbarTextField, GUILayout.MinWidth(200));

        GUILayout.FlexibleSpace();
        autoScroll = GUILayout.Toggle(autoScroll, "AutoScroll", EditorStyles.toolbarButton, GUILayout.Width(90));

        if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(60)))
        {
#if UNITY_EDITOR
            P8ReportDebug.Clear();
#endif
        }

        EditorGUILayout.EndHorizontal();
    }

    private P8ReportDebug.Record[] GetFiltered()
    {
#if UNITY_EDITOR
        var arr = P8ReportDebug.Records.ToArray();
        if (string.IsNullOrWhiteSpace(search))
            return arr;

        string s = search.Trim();
        return arr.Where(r =>
                (r.method != null && r.method.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) ||
                (r.payload != null && r.payload.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0))
            .ToArray();
#else
        return Array.Empty<P8ReportDebug.Record>();
#endif
    }
}

