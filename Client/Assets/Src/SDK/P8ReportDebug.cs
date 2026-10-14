#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// P8SDK 上报/上传参数记录器（用于 Editor 下可视化查看“实际发了什么”）。
/// - 仅在 UNITY_EDITOR 或 DEVELOPMENT_BUILD 下启用
/// - 运行时只做内存环形缓冲，不影响线上包性能
/// </summary>
public static class P8ReportDebug
{
    [Serializable]
    public class Record
    {
        public string time;
        public string method;
        public string payload;
    }

    private const int MAX = 300;
    private static readonly List<Record> records = new List<Record>(MAX);

    public static IReadOnlyList<Record> Records => records;

    public static void Clear()
    {
        records.Clear();
    }

    public static void Add(string method, string payload)
    {
        if (string.IsNullOrEmpty(method)) method = "unknown";
        if (payload == null) payload = "";

        // ring buffer
        if (records.Count >= MAX)
        {
            records.RemoveAt(0);
        }

        records.Add(new Record
        {
            time = DateTime.Now.ToString("HH:mm:ss.fff"),
            method = method,
            payload = payload,
        });
    }

    public static string ToJsonLike(params (string key, string value)[] kvs)
    {
        var sb = new StringBuilder();
        sb.Append("{");
        for (int i = 0; i < kvs.Length; i++)
        {
            var (k, v) = kvs[i];
            if (i > 0) sb.Append(", ");
            sb.Append("\"").Append(Escape(k)).Append("\": ");
            sb.Append("\"").Append(Escape(v ?? "")).Append("\"");
        }
        sb.Append("}");
        return sb.ToString();
    }

    private static string Escape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
    }
}
#endif

