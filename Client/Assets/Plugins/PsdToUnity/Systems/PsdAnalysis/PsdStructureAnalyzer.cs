using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using SubjectNerd.PsdImporter.PsdParser;
#endif

/// <summary>
/// PSD 结构与全景图分析工具（Editor-only）。
/// </summary>
public static class PsdStructureAnalyzer
{
    private static readonly string[] ReferenceNameKeywords =
    {
        "参考", "参照", "底图", "背景参考", "整屏参考", "全屏参考", "主界面", "主界面背景", "全景", "全图",
        "标注", "注释", "说明", "备注", "提示", "规则", "尺寸", "对齐", "安全框", "出血", "切图说明",
    };

    private static readonly string[] AnnotationNameKeywords =
    {
        "标注", "注释", "说明", "备注", "尺寸", "对齐", "安全框", "出血"
    };

    /// <summary>
    /// 读取 PSD 并生成结构树 + 全景参考图。
    /// </summary>
    /// <param name="psdAssetPath">Unity 资产路径，例如 "Assets/Arts/foo.psd"</param>
    public static PsdParseResult AnalyzePsd(string psdAssetPath)
    {
#if UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(psdAssetPath))
            throw new ArgumentException("psdAssetPath 不能为空。", nameof(psdAssetPath));
        if (!psdAssetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
            !psdAssetPath.StartsWith("Assets\\", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("psdAssetPath 必须是以 Assets/ 开头的 Unity 资产路径。", nameof(psdAssetPath));
        if (!psdAssetPath.EndsWith(".psd", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("psdAssetPath 必须以 .psd 结尾。", nameof(psdAssetPath));

        var psdFullPath = AssetPathToFullPath(psdAssetPath);
        if (string.IsNullOrEmpty(psdFullPath) || !File.Exists(psdFullPath))
            throw new FileNotFoundException($"PSD 文件不存在: {psdAssetPath}", psdFullPath);

        var result = new PsdParseResult
        {
            psdPath = psdAssetPath
        };

        using (var psd = PsdDocument.Create(psdFullPath))
        {
            result.canvasSize = new Vector2(psd.Width, psd.Height);

            // Root node: 包裹所有根图层
            var root = new PsdLayerNode
            {
                layerId = StableLayerId("ROOT", "root"),
                name = Path.GetFileNameWithoutExtension(psdAssetPath),
                type = "Group",
                rect = new Rect(0, 0, psd.Width, psd.Height),
                isSliceable = false,
                textData = null,
                children = new List<PsdLayerNode>()
            };
            // Root 默认可见/UI
            root.visible = true;
            root.opacity = 1f;
            root.isLocked = false;
            root.purpose = "ui";
            root.skipInPrefab = false;

            var rootLayers = psd.Childs ?? Array.Empty<IPsdLayer>();
            for (int i = 0; i < rootLayers.Length; i++)
            {
                if (rootLayers[i] is PsdLayer layer)
                {
                    var node = BuildNodeRecursive(layer, i.ToString(), result.canvasSize);
                    root.children.Add(node);
                }
            }

            // 根节点是否可切片：任意子节点可切片即 true
            root.isSliceable = root.children.Any(c => c != null && c.isSliceable);
            result.rootNode = root;

            // 全景图：使用 PSD 的兼容合成图通道（如果存在）
            var overviewAssetPath = GenerateOverviewPng(psdAssetPath, psd);
            result.overviewImagePath = overviewAssetPath;
        }

        return result;
#else
        throw new NotSupportedException("PsdStructureAnalyzer 仅可在 Unity Editor 环境中使用（需要 AssetDatabase）。");
#endif
    }

#if UNITY_EDITOR
    private static PsdLayerNode BuildNodeRecursive(PsdLayer layer, string indexPath, Vector2 canvasSize)
    {
        var node = new PsdLayerNode
        {
            layerId = StableLayerId(layer.Name, indexPath),
            name = layer.Name,
            rect = new Rect(layer.Left, layer.Top, layer.Width, layer.Height),
            children = new List<PsdLayerNode>()
        };

        // --- 基础属性（尽量从 PsdLayer 读取；读取不到时使用默认值） ---
        node.visible = GetBool(layer, true, "Visible", "IsVisible", "visible");
        node.isLocked = GetBool(layer, false, "IsLocked", "Locked", "isLocked");
        node.opacity = GetOpacity01(layer);

        // --- 用途/跳过初判（规则优先；后续可由 AI/策略修正） ---
        node.purpose = InferPurpose(node.name, node.visible, node.opacity, node.isLocked, node.rect, canvasSize);
        node.skipInPrefab = node.purpose != "ui";

        bool isGroup = layer.IsGroup;
        bool isText = IsTextLayer(layer);

        if (isGroup)
            node.type = "Group";
        else if (isText)
            node.type = "Text";
        else
            node.type = "Image";

        if (isText)
        {
            node.textData = new PsdLayerNode.PsdTextData
            {
                content = string.Empty,
                fontName = string.Empty,
                fontSize = 0,
                colorHex = string.Empty
            };
            TryFillTextData(layer, node.textData);
        }
        else
        {
            node.textData = null;
        }

        // Slice 判定：
        // - Image: 有像素（HasImage）即 true
        // - Group: 子孙中存在 sliceable 即 true（非空组）
        if (!isGroup)
        {
            node.isSliceable = layer.HasImage;
        }

        var childs = layer.Childs ?? Array.Empty<PsdLayer>();
        for (int i = 0; i < childs.Length; i++)
        {
            var childLayer = childs[i];
            if (childLayer == null)
                continue;
            var childNode = BuildNodeRecursive(childLayer, $"{indexPath}/{i}", canvasSize);
            node.children.Add(childNode);
        }

        if (isGroup)
        {
            node.isSliceable = node.children.Any(c => c != null && c.isSliceable);
            // Group 的用途：若子节点全是 reference/annotation，则 group 也按 reference/annotation（更容易整体跳过）
            if (node.children.Count > 0)
            {
                bool anyUi = node.children.Any(c => c != null && c.purpose == "ui");
                if (!anyUi)
                {
                    // 有 annotation 则 annotation，否则 reference
                    node.purpose = node.children.Any(c => c != null && c.purpose == "annotation")
                        ? "annotation"
                        : "reference";
                    node.skipInPrefab = true;
                }
            }
        }

        return node;
    }

    private static string InferPurpose(string layerName, bool visible, float opacity01, bool isLocked, Rect rect, Vector2 canvasSize)
    {
        // 隐藏/几乎透明/锁定：优先认为是 reference（不进 Prefab）
        if (!visible || opacity01 <= 0.01f || isLocked)
            return "reference";

        if (string.IsNullOrWhiteSpace(layerName))
            return "ui";

        var n = layerName.Trim();

        // 标注优先
        if (ContainsAny(n, AnnotationNameKeywords))
            return "annotation";

        if (ContainsAny(n, ReferenceNameKeywords))
            return "reference";

        // 兜底：超大整屏、且名字明确带“参考/主界面/全景/全图/整屏”语义时，倾向 reference（避免把主界面整图塞进 prefab）
        float cw = canvasSize.x > 0 ? canvasSize.x : 1080f;
        float ch = canvasSize.y > 0 ? canvasSize.y : 1920f;
        bool looksFullscreen = rect.width >= 0.9f * cw && rect.height >= 0.9f * ch;
        if (looksFullscreen && (n.Contains("参考") || n.Contains("主界面") || n.Contains("整屏") || n.Contains("全景") || n.Contains("全图")))
            return "reference";

        return "ui";
    }

    private static bool ContainsAny(string text, IReadOnlyList<string> keywords)
    {
        if (string.IsNullOrEmpty(text) || keywords == null) return false;
        for (int i = 0; i < keywords.Count; i++)
        {
            if (text.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    private static bool GetBool(object obj, bool fallback, params string[] propNames)
    {
        if (obj == null || propNames == null || propNames.Length == 0) return fallback;
        var t = obj.GetType();

        for (int i = 0; i < propNames.Length; i++)
        {
            var p = t.GetProperty(propNames[i], BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (p == null) continue;
            if (p.PropertyType != typeof(bool)) continue;
            try
            {
                return (bool)p.GetValue(obj);
            }
            catch { /* ignore */ }
        }
        return fallback;
    }

    private static float GetOpacity01(object obj)
    {
        if (obj == null) return 1f;
        var t = obj.GetType();

        // 常见：Opacity / Alpha 为 byte(0-255) 或 float(0-1)
        foreach (var name in new[] { "Opacity", "opacity", "Alpha", "alpha" })
        {
            var p = t.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (p == null) continue;
            try
            {
                object v = p.GetValue(obj);
                if (v == null) continue;
                if (v is byte b) return b / 255f;
                if (v is int i) return Mathf.Clamp01(i / 255f);
                if (v is float f) return Mathf.Clamp01(f);
                if (v is double d) return Mathf.Clamp01((float)d);
            }
            catch { /* ignore */ }
        }

        return 1f;
    }

    private static bool IsTextLayer(PsdLayer layer)
    {
        if (layer == null || layer.Resources == null)
            return false;
        return layer.Resources.Contains("TySh");
    }

    private static void TryFillTextData(PsdLayer layer, PsdLayerNode.PsdTextData textData)
    {
        if (layer == null || layer.Resources == null || textData == null)
            return;
        if (!layer.Resources.Contains("TySh"))
            return;

        var tysh = layer.Resources["TySh"] as IProperties;
        if (tysh == null)
            return;

        var textDesc = (tysh.Contains("Text") ? tysh["Text"] : null) as IProperties;
        if (textDesc != null)
        {
            // 常见：Descriptor 里会有 "Txt" 字段（注意 Key 会被 Trim）
            if (TryFindFirstString(textDesc, new[] { "Txt", "Text" }, out var content))
                textData.content = content;

            // 尝试从 EngineData 深处提取
            var engineData = (textDesc.Contains("EngineData") ? textDesc["EngineData"] : null) as IProperties;
            if (engineData != null)
            {
                if (string.IsNullOrEmpty(textData.content) &&
                    TryFindFirstString(engineData, new[] { "Txt", "Text", "TextValue" }, out content))
                    textData.content = content;

                if (TryFindFirstNumber(engineData, new[] { "FontSize", "Size" }, out var fontSize))
                    textData.fontSize = Mathf.RoundToInt(fontSize);

                if (TryFindFirstString(engineData, new[] { "FontName", "Font", "FontPostScriptName" }, out var fontName))
                    textData.fontName = fontName;

                if (TryExtractColorHex(engineData, out var hex))
                    textData.colorHex = hex;
            }
        }

        // 兜底：至少保证 content 不为 null
        if (textData.content == null)
            textData.content = string.Empty;
        if (textData.fontName == null)
            textData.fontName = string.Empty;
        if (textData.colorHex == null)
            textData.colorHex = string.Empty;
    }

    private static bool TryFindFirstString(IProperties props, IReadOnlyList<string> keys, out string value)
    {
        value = null;
        if (props == null)
            return false;

        var keySet = new HashSet<string>(keys.Select(k => k.Trim()), StringComparer.OrdinalIgnoreCase);
        string foundValue = null;
        bool found = TryTraverse(props, 0, 12, (k, v) =>
        {
            if (!keySet.Contains(k))
                return false;
            if (v is string s)
            {
                foundValue = s;
                return true;
            }
            return false;
        });
        value = foundValue;
        return found;
    }

    private static bool TryFindFirstNumber(IProperties props, IReadOnlyList<string> keys, out float number)
    {
        number = 0;
        if (props == null)
            return false;

        var keySet = new HashSet<string>(keys.Select(k => k.Trim()), StringComparer.OrdinalIgnoreCase);
        float foundNumber = 0;
        bool found = TryTraverse(props, 0, 12, (k, v) =>
        {
            if (!keySet.Contains(k))
                return false;

            switch (v)
            {
                case int i:
                    foundNumber = i;
                    return true;
                case float f:
                    foundNumber = f;
                    return true;
                case double d:
                    foundNumber = (float)d;
                    return true;
            }
            return false;
        });
        if (found)
            number = foundNumber;
        return found;
    }

    private static bool TryExtractColorHex(IProperties props, out string hex)
    {
        hex = null;
        if (props == null)
            return false;

        // 在 EngineData 里颜色可能出现在 FillColor/Color 结构中，尝试找到包含 RGB 的子对象
        string foundHex = null;
        bool found = TryTraverse(props, 0, 14, (k, v) =>
        {
            if (v is IProperties p &&
                (k.IndexOf("color", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 k.IndexOf("fill", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                if (TryReadRgb(p, out var c))
                {
                    foundHex = "#" + ColorUtility.ToHtmlStringRGBA(c);
                    return true;
                }
            }

            // 有些实现直接把 Rd/Grn/Bl 作为同一层级字段
            if (TryReadRgb(props, out var c2))
            {
                foundHex = "#" + ColorUtility.ToHtmlStringRGBA(c2);
                return true;
            }

            return false;
        });

        hex = foundHex;
        return found;
    }

    private static bool TryReadRgb(IProperties props, out Color32 color)
    {
        color = new Color32(255, 255, 255, 255);
        if (props == null)
            return false;

        if (!TryGetNumber(props, new[] { "Rd", "Red", "R" }, out var r) ||
            !TryGetNumber(props, new[] { "Grn", "Green", "G" }, out var g) ||
            !TryGetNumber(props, new[] { "Bl", "Blue", "B" }, out var b))
        {
            return false;
        }

        float a = 1f;
        TryGetNumber(props, new[] { "Alpha", "A", "Alph" }, out a);

        byte rb = ToByte01or255(r);
        byte gb = ToByte01or255(g);
        byte bb = ToByte01or255(b);
        byte ab = ToByte01or255(a);
        color = new Color32(rb, gb, bb, ab);
        return true;
    }

    private static bool TryGetNumber(IProperties props, IReadOnlyList<string> keys, out float number)
    {
        number = 0;
        if (props == null)
            return false;

        foreach (var key in keys)
        {
            foreach (var kv in props)
            {
                if (!string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                    continue;

                switch (kv.Value)
                {
                    case int i:
                        number = i;
                        return true;
                    case float f:
                        number = f;
                        return true;
                    case double d:
                        number = (float)d;
                        return true;
                }
            }
        }
        return false;
    }

    private static byte ToByte01or255(float v)
    {
        // 兼容 0~1 与 0~255 两种表示
        if (v <= 1f)
            return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);
        return (byte)Mathf.Clamp(Mathf.RoundToInt(v), 0, 255);
    }

    private static bool TryTraverse(IProperties props, int depth, int maxDepth, Func<string, object, bool> onVisit)
    {
        if (props == null)
            return false;
        if (depth > maxDepth)
            return false;

        foreach (var kv in props)
        {
            if (onVisit != null && onVisit(kv.Key, kv.Value))
                return true;

            if (kv.Value is IProperties p)
            {
                if (TryTraverse(p, depth + 1, maxDepth, onVisit))
                    return true;
            }
            else if (kv.Value is IEnumerable list && kv.Value is not string)
            {
                foreach (var item in list)
                {
                    if (item is IProperties ip && TryTraverse(ip, depth + 1, maxDepth, onVisit))
                        return true;
                }
            }
        }
        return false;
    }

    private static string StableLayerId(string layerName, string indexPath)
    {
        layerName ??= string.Empty;
        indexPath ??= string.Empty;

        var safeName = layerName.Replace("/", "_").Replace("\\", "_");
        var raw = $"{layerName}_{indexPath}";
        var hash = Hash128.Compute(raw).ToString();
        return $"{safeName}_{hash}";
    }

    private static string GenerateOverviewPng(string psdAssetPath, PsdDocument psd)
    {
        if (psd == null)
            return string.Empty;

        var psdName = Path.GetFileNameWithoutExtension(psdAssetPath);
        var overviewAssetPath = $"Assets/Generated/Overview/{psdName}_Full.png";
        var overviewFullPath = AssetPathToFullPath(overviewAssetPath);

        if (string.IsNullOrEmpty(overviewFullPath))
            return string.Empty;

        Directory.CreateDirectory(Path.GetDirectoryName(overviewFullPath) ?? string.Empty);

        // 使用兼容合成图通道生成整图 Texture2D
        var tex = RasterizeDocument(psd);
        if (tex == null)
            return string.Empty;

        var bytes = tex.EncodeToPNG();
        File.WriteAllBytes(overviewFullPath, bytes);

        AssetDatabase.ImportAsset(overviewAssetPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();

        return overviewAssetPath;
    }

    private static Texture2D RasterizeDocument(PsdDocument psd)
    {
        // 优先使用 PSD 兼容合成图（如果没有，返回 null）
        if (!psd.HasImage)
            return null;

        var width = psd.Width;
        var height = psd.Height;
        if (width <= 0 || height <= 0)
            return null;

        var channels = ((IImageSource)psd).Channels;
        if (channels == null || channels.Length == 0)
            return null;

        var red = channels.FirstOrDefault(c => c.Type == ChannelType.Red)?.Data;
        var green = channels.FirstOrDefault(c => c.Type == ChannelType.Green)?.Data;
        var blue = channels.FirstOrDefault(c => c.Type == ChannelType.Blue)?.Data;
        var alpha = channels.FirstOrDefault(c => c.Type == ChannelType.Alpha)?.Data;

        // 没有 alpha 时默认不透明
        var pixelCount = width * height;
        var pixels = new Color32[pixelCount];

        for (int i = 0; i < pixelCount; i++)
        {
            byte r = (red != null && i < red.Length) ? red[i] : (byte)0;
            byte g = (green != null && i < green.Length) ? green[i] : (byte)0;
            byte b = (blue != null && i < blue.Length) ? blue[i] : (byte)0;
            byte a = (alpha != null && i < alpha.Length) ? alpha[i] : (byte)255;

            // PSD 数据是自上而下；Unity Texture2D 像素数组是自下而上：做一次垂直翻转
            int mod = i % width;
            int n = ((width - mod - 1) + i) - mod;
            pixels[pixels.Length - n - 1] = new Color32(r, g, b, a);
        }

        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply(false, false);
        return tex;
    }

    private static string AssetPathToFullPath(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath))
            return string.Empty;

        var projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, assetPath));
    }
#endif
}

