using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using SubjectNerd.PsdImporter.PsdParser;
#endif

/// <summary>
/// PSD 切图服务（Editor-only）。
/// </summary>
public static class PsdSlicingService
{
    /// <summary>
    /// 根据 layerId 切出图层 PNG，并返回生成的资产路径。
    /// </summary>
    public static string SliceLayer(string psdAssetPath, string layerId)
    {
#if UNITY_EDITOR
        if (string.IsNullOrWhiteSpace(psdAssetPath))
            throw new ArgumentException("psdAssetPath 不能为空。", nameof(psdAssetPath));
        if (string.IsNullOrWhiteSpace(layerId))
            throw new ArgumentException("layerId 不能为空。", nameof(layerId));
        if (!psdAssetPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
            !psdAssetPath.StartsWith("Assets\\", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("psdAssetPath 必须是以 Assets/ 开头的 Unity 资产路径。", nameof(psdAssetPath));
        if (!psdAssetPath.EndsWith(".psd", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("psdAssetPath 必须以 .psd 结尾。", nameof(psdAssetPath));

        var psdFullPath = AssetPathToFullPath(psdAssetPath);
        if (string.IsNullOrEmpty(psdFullPath) || !File.Exists(psdFullPath))
            throw new FileNotFoundException($"PSD 文件不存在: {psdAssetPath}", psdFullPath);

        using var psd = PsdDocument.Create(psdFullPath);

        // 递归查找 layerId 对应的图层
        if (!TryFindLayerById(psd, layerId, out var targetLayer, out var indexPath))
            throw new InvalidOperationException($"未找到 layerId 对应的图层: {layerId}");

        // 计算 bounds（像素坐标）
        // 注意：普通图层 bounds 直接来自 Left/Top/Right/Bottom。
        // 若是 Group，则 ComputeBounds() 仅影响 group 的 bounds，但 group 本身不可光栅化。
        var rect = new Rect(targetLayer.Left, targetLayer.Top, targetLayer.Width, targetLayer.Height);
        if (rect.width <= 0 || rect.height <= 0)
            throw new InvalidOperationException($"图层尺寸非法，无法切图。layer={targetLayer.Name}, rect={rect}");

        // 仅光栅化该图层区域（图层自身像素）
        if (targetLayer.IsGroup || !targetLayer.HasImage)
            throw new InvalidOperationException($"目标图层不包含像素数据，无法切图。layer={targetLayer.Name}, indexPath={indexPath}");

        var texture = RasterizeLayer(targetLayer);
        if (texture == null)
            throw new InvalidOperationException($"图层光栅化失败。layer={targetLayer.Name}, indexPath={indexPath}");

        // 保存 PNG
        var psdName = Path.GetFileNameWithoutExtension(psdAssetPath);
        var safeLayerName = SanitizeFileName(targetLayer.Name);
        var outAssetPath = $"Assets/Generated/{psdName}/Slices/{safeLayerName}.png";
        var outFullPath = AssetPathToFullPath(outAssetPath);
        if (string.IsNullOrEmpty(outFullPath))
            throw new InvalidOperationException("生成输出路径失败。");

        Directory.CreateDirectory(Path.GetDirectoryName(outFullPath) ?? string.Empty);
        File.WriteAllBytes(outFullPath, texture.EncodeToPNG());

        AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);

        // 自动导入设置：Sprite (UI) / Single
        var importer = AssetImporter.GetAtPath(outAssetPath) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException($"无法获取 TextureImporter: {outAssetPath}");

        importer.textureType = TextureImporterType.Sprite; // Sprite (2D and UI)
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.SaveAndReimport();

        return outAssetPath;
#else
        throw new NotSupportedException("PsdSlicingService 仅可在 Unity Editor 环境中使用（需要 AssetDatabase）。");
#endif
    }

#if UNITY_EDITOR
    private static bool TryFindLayerById(PsdDocument psd, string layerId, out PsdLayer layer, out string indexPath)
    {
        layer = null;
        indexPath = null;
        if (psd == null)
            return false;

        var rootLayers = psd.Childs ?? Array.Empty<IPsdLayer>();
        for (int i = 0; i < rootLayers.Length; i++)
        {
            if (rootLayers[i] is not PsdLayer root)
                continue;

            if (TryFindLayerByIdRecursive(root, i.ToString(), layerId, out layer, out indexPath))
                return true;
        }

        return false;
    }

    private static bool TryFindLayerByIdRecursive(PsdLayer current, string currentIndexPath, string targetLayerId,
        out PsdLayer found, out string foundIndexPath)
    {
        found = null;
        foundIndexPath = null;
        if (current == null)
            return false;

        var currentId = StableLayerId(current.Name, currentIndexPath);
        if (string.Equals(currentId, targetLayerId, StringComparison.Ordinal))
        {
            found = current;
            foundIndexPath = currentIndexPath;
            return true;
        }

        var childs = current.Childs ?? Array.Empty<PsdLayer>();
        for (int i = 0; i < childs.Length; i++)
        {
            var child = childs[i];
            if (child == null)
                continue;
            if (TryFindLayerByIdRecursive(child, $"{currentIndexPath}/{i}", targetLayerId, out found, out foundIndexPath))
                return true;
        }

        return false;
    }

    private static Texture2D RasterizeLayer(PsdLayer layer)
    {
        if (layer == null || layer.Width <= 0 || layer.Height <= 0)
            return null;

        // 复制自 PsdImporter.GetTexture 的核心逻辑：按通道组装 RGBA，并进行垂直翻转。
        var texture = new Texture2D(layer.Width, layer.Height, TextureFormat.RGBA32, false);
        var pixels = new Color32[layer.Width * layer.Height];

        var red = layer.Channels?.FirstOrDefault(c => c.Type == ChannelType.Red)?.Data;
        var green = layer.Channels?.FirstOrDefault(c => c.Type == ChannelType.Green)?.Data;
        var blue = layer.Channels?.FirstOrDefault(c => c.Type == ChannelType.Blue)?.Data;
        var alpha = layer.Channels?.FirstOrDefault(c => c.Type == ChannelType.Alpha)?.Data;
        var mask = layer.Channels?.FirstOrDefault(c => c.Type == ChannelType.Mask)?.Data;

        for (int i = 0; i < pixels.Length; i++)
        {
            byte r = (red != null && i < red.Length) ? red[i] : (byte)0;
            byte g = (green != null && i < green.Length) ? green[i] : (byte)0;
            byte b = (blue != null && i < blue.Length) ? blue[i] : (byte)0;
            byte a = (alpha != null && i < alpha.Length) ? alpha[i] : (byte)255;

            if (mask != null && i < mask.Length)
                a = (byte)((a * mask[i]) / 255);

            int mod = i % texture.width;
            int n = ((texture.width - mod - 1) + i) - mod;
            pixels[pixels.Length - n - 1] = new Color32(r, g, b, a);
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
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

    private static string SanitizeFileName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "Layer";

        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');

        // 避免空文件名
        return string.IsNullOrWhiteSpace(name) ? "Layer" : name;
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

