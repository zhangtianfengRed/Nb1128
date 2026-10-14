using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 项目上下文扫描（组件库 / 常用 UI Prefab 等）。
/// </summary>
public static class ProjectContextScanner
{
    private const string CommonUiPrefabRoot = "Assets/Prefabs/UI/Common";

    /// <summary>
    /// UI 组件定义（用于 JSON 输出）。
    /// </summary>
    [System.Serializable]
    public class UIComponentDef
    {
        public string prefabPath;
        public string description;
        public string[] requiredSlots;
    }

    /// <summary>
    /// 扫描 Common UI 组件并返回 JSON（数组）字符串。
    /// </summary>
    public static string ScanCommonComponents()
    {
#if UNITY_EDITOR
        if (!AssetDatabase.IsValidFolder(CommonUiPrefabRoot))
            return "[]";

        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { CommonUiPrefabRoot });
        var defs = new List<UIComponentDef>(guids.Length);

        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
                continue;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                continue;

            var slots = InferSlots(prefab.transform);
            defs.Add(new UIComponentDef
            {
                prefabPath = path,
                description = prefab.name,
                requiredSlots = slots.ToArray()
            });
        }

        // 输出为 JSON 数组（JsonUtility 不支持顶层数组，手动拼接）
        var items = defs.Select(JsonUtility.ToJson);
        return "[" + string.Join(",", items) + "]";
#else
        throw new NotSupportedException("ProjectContextScanner 仅可在 Unity Editor 环境中使用（需要 AssetDatabase）。");
#endif
    }

#if UNITY_EDITOR
    private static List<string> InferSlots(Transform root)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (root == null)
            return new List<string>();

        // GetComponentsInChildren(true) 会包含 root 本身；我们只看子节点。
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == null || t == root)
                continue;

            if (!IsSlotName(t.name))
                continue;

            set.Add(GetRelativePath(root, t));
        }

        var list = set.ToList();
        list.Sort(StringComparer.OrdinalIgnoreCase);
        return list;
    }

    private static bool IsSlotName(string nodeName)
    {
        if (string.IsNullOrEmpty(nodeName))
            return false;

        var n = nodeName.Trim();
        var lower = n.ToLowerInvariant();

        if (lower.Contains("label") || lower.Contains("text") || lower.Contains("icon"))
            return true;

        // "Bg" 容易误伤（例如 Debug），做更谨慎的匹配
        if (lower == "bg" || lower == "background")
            return true;
        if (lower.StartsWith("bg_") || lower.StartsWith("bg-") || lower.StartsWith("bg "))
            return true;
        if (lower.EndsWith("_bg") || lower.EndsWith("-bg") || lower.EndsWith(" bg") || lower.EndsWith("bg"))
            return true;
        if (lower.Contains("_bg_") || lower.Contains("-bg-") || lower.Contains(" bg "))
            return true;

        return false;
    }

    private static string GetRelativePath(Transform root, Transform node)
    {
        // root/child/grandChild
        var parts = new Stack<string>();
        var cur = node;
        while (cur != null && cur != root)
        {
            parts.Push(cur.name);
            cur = cur.parent;
        }
        return string.Join("/", parts);
    }
#endif
}

