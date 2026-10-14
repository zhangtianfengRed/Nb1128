using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// PSD Builder MCP：将 PSD 分析/切图/组件扫描/布局转换 与 Unity UI 构建能力整合为一组可被 MCP 暴露的方法。
/// </summary>
public static class PsdBuilderMcp
{
    // --- 感知组 ---

    [McpTool]
    public static string GetPsdStructure(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path 不能为空。", nameof(path));

        var result = PsdStructureAnalyzer.AnalyzePsd(path);
        // 直接返回 JSON（字符串）
        return JsonUtility.ToJson(result, true);
    }

    [McpTool]
    public static string GetProjectComponents()
    {
        return ProjectContextScanner.ScanCommonComponents();
    }

    // --- 资源组 ---

    [McpTool]
    public static string FetchLayerSlice(string psdPath, string layerId)
    {
        if (string.IsNullOrWhiteSpace(psdPath))
            throw new ArgumentException("psdPath 不能为空。", nameof(psdPath));
        if (string.IsNullOrWhiteSpace(layerId))
            throw new ArgumentException("layerId 不能为空。", nameof(layerId));

        return PsdSlicingService.SliceLayer(psdPath, layerId);
    }

    // --- 构建组 (Unity API 封装) ---

    [McpTool]
    public static string CreateCanvasNode(string parentPath, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("name 不能为空。", nameof(name));

        GameObject parent = string.IsNullOrWhiteSpace(parentPath) ? null : FindGameObjectByPath(parentPath);

        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;

        if (parent != null)
            go.transform.SetParent(parent.transform, false);

        return GetHierarchyPath(go);
    }

    [McpTool]
    public static string InstantiateComponent(string parentPath, string prefabPath)
    {
#if UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(prefabPath))
            throw new ArgumentException("prefabPath 不能为空。", nameof(prefabPath));

        GameObject parent = string.IsNullOrWhiteSpace(parentPath) ? null : FindGameObjectByPath(parentPath);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
            throw new FileNotFoundException($"Prefab 不存在或无法加载: {prefabPath}", prefabPath);

        var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance == null)
            throw new InvalidOperationException($"实例化 Prefab 失败: {prefabPath}");

        if (parent != null)
            instance.transform.SetParent(parent.transform, false);

        return GetHierarchyPath(instance);
#else
        throw new NotSupportedException("InstantiateComponent 仅可在 Unity Editor 环境中使用。");
#endif
    }

    [McpTool]
    public static string SetElementLayout(
        string path,
        float psdX,
        float psdY,
        float width,
        float height,
        float canvasWidth = 0f,
        float canvasHeight = 0f,
        string layoutMode = "edge")
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path 不能为空。", nameof(path));

        var go = FindGameObjectByPath(path);
        var rt = go.GetComponent<RectTransform>();
        if (rt == null)
            throw new InvalidOperationException($"目标对象缺少 RectTransform: {path}");

        var parentRt = rt.parent as RectTransform;
        if (parentRt == null)
            throw new InvalidOperationException($"父节点缺少 RectTransform（无法计算 parentSize）: {path}");

        var parentSize = parentRt.rect.size;

        // 若外部显式提供 PSD 画布尺寸，则用于缩放映射；否则回退到旧行为：canvasSize=parentSize
        var canvasSize = (canvasWidth > 0f && canvasHeight > 0f)
            ? new Vector2(canvasWidth, canvasHeight)
            : parentSize;

        var mode = ParseLayoutMode(layoutMode);
        var res = PsdCoordinateConverter.ConvertPsdRectToAnchor(
            new Rect(psdX, psdY, width, height),
            parentSize,
            canvasSize,
            mode,
            edgeThreshold: 20f
        );

        rt.anchorMin = res.anchorMin;
        rt.anchorMax = res.anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = res.sizeDelta;
        rt.anchoredPosition = res.anchoredPosition;

#if UNITY_EDITOR
        EditorUtility.SetDirty(rt);
#endif
        return "OK";
    }

    private static PsdCoordinateConverter.AnchorMode ParseLayoutMode(string layoutMode)
    {
        var m = (layoutMode ?? string.Empty).Trim().ToLowerInvariant();
        return m switch
        {
            "absolute" or "center" or "center_only" => PsdCoordinateConverter.AnchorMode.CenterOnly,
            "edge_stretch" or "stretch" or "edgeandstretch" or "edge_and_stretch" => PsdCoordinateConverter.AnchorMode.EdgeAndStretch,
            _ => PsdCoordinateConverter.AnchorMode.Edge,
        };
    }

    [McpTool]
    public static string SetImageSprite(string path, string spritePath)
    {
#if UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path 不能为空。", nameof(path));
        if (string.IsNullOrWhiteSpace(spritePath))
            throw new ArgumentException("spritePath 不能为空。", nameof(spritePath));

        var go = FindGameObjectByPath(path);
        var image = go.GetComponent<Image>();
        if (image == null)
            image = go.AddComponent<Image>();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        if (sprite == null)
        {
            // 兜底：如果是 Texture2D，运行时创建一个 Sprite
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath);
            if (tex == null)
                throw new FileNotFoundException($"无法加载 Sprite/Texture2D: {spritePath}", spritePath);

            sprite = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
        }

        image.sprite = sprite;
        EditorUtility.SetDirty(image);
        return "OK";
#else
        throw new NotSupportedException("SetImageSprite 仅可在 Unity Editor 环境中使用。");
#endif
    }

    [McpTool]
    public static string SetTextContent(string path, string content)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("path 不能为空。", nameof(path));

        var go = FindGameObjectByPath(path);
        var text = go.GetComponent<TMP_Text>();
        if (text == null)
            text = go.GetComponentInChildren<TMP_Text>(true);

        if (text == null)
            throw new InvalidOperationException($"未找到 TMP_Text 组件: {path}");

        text.text = content ?? string.Empty;
#if UNITY_EDITOR
        EditorUtility.SetDirty(text);
#endif
        return "OK";
    }

    // ----------------------------
    // Scene Path Helpers
    // ----------------------------

    private static GameObject FindGameObjectByPath(string scenePath)
    {
        if (string.IsNullOrWhiteSpace(scenePath))
            return null;

        var normalized = scenePath.Replace('\\', '/').Trim();
        if (normalized.StartsWith("/"))
            normalized = normalized.TrimStart('/');

        // 尝试 Unity 内置的路径查找（支持 "Root/Child/GrandChild"）
        var found = GameObject.Find(normalized);
        if (found != null)
            return found;

        // 手动：从根节点开始逐级匹配（避免特殊字符导致 Find 失败）
        var parts = normalized.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return null;

        GameObject current = null;
        foreach (var root in UnityEngine.Object.FindObjectsOfType<GameObject>(true))
        {
            if (root.transform.parent != null)
                continue;
            if (string.Equals(root.name, parts[0], StringComparison.Ordinal))
            {
                current = root;
                break;
            }
        }
        if (current == null)
            throw new InvalidOperationException($"未找到根对象: {parts[0]} (path={scenePath})");

        for (int i = 1; i < parts.Length; i++)
        {
            var child = current.transform.Find(parts[i]);
            if (child == null)
                throw new InvalidOperationException($"未找到子节点: {parts[i]} (path={scenePath})");
            current = child.gameObject;
        }

        return current;
    }

    private static string GetHierarchyPath(GameObject go)
    {
        if (go == null)
            return string.Empty;

        var t = go.transform;
        var path = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            path = $"{t.name}/{path}";
        }
        return path;
    }
}
