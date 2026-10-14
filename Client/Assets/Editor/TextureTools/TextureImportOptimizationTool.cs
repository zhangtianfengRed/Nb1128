using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

#if UNITY_2020_2_OR_NEWER
using UnityEditor.U2D.PSD;
#endif

/// <summary>
/// 统一导入优化工具（PSDImporter + Sprite TextureImporter）。
/// 规则：
/// - 关闭 Read/Write
/// - 关闭 MipMaps
/// - NPOT：ToNearest（nPO2）
/// - 平台压缩：Android/iOS/WebGL -> ASTC 6x6
/// </summary>
public static class TextureImportOptimizationTool
{
    private const string MenuRoot = "Tools/Texture/Import Optimization";
    private const string MenuOptimizeSelected = MenuRoot + "/Optimize Selected (PSD + Sprites)";
    private const string MenuOptimizeAll = MenuRoot + "/Optimize All Under Assets (PSD + Sprites)";

    [MenuItem(MenuOptimizeSelected)]
    private static void OptimizeSelected()
    {
        var targets = CollectTargetsFromSelection();
        if (targets.psdPaths.Count == 0 && targets.spriteTexturePaths.Count == 0)
        {
            EditorUtility.DisplayDialog("Import Optimization", "未在选择中找到 PSD/PSB 或 Sprite 贴图（支持选择文件或文件夹）。", "OK");
            return;
        }

        OptimizeInternal(targets.psdPaths, targets.spriteTexturePaths, "Selected");
    }

    [MenuItem(MenuOptimizeAll)]
    private static void OptimizeAllUnderAssets()
    {
        if (!EditorUtility.DisplayDialog("Import Optimization",
                "将扫描整个 Assets 下的 PSD/PSB 与 Sprite 贴图并批量优化，可能耗时较久，是否继续？",
                "继续", "取消"))
            return;

        var psdPaths = CollectAllPsdPathsUnder("Assets");
        var spriteTexturePaths = CollectAllSpriteTexturePathsUnder("Assets");
        OptimizeInternal(psdPaths, spriteTexturePaths, "Assets");
    }

    // 兼容旧工具的 wrapper（避免散落多份实现）
    public static void InvokeOptimizeSelectedForLegacy() => OptimizeSelected();
    public static void InvokeOptimizeAllForLegacy() => OptimizeAllUnderAssets();

    private static void OptimizeInternal(List<string> psdPaths, List<string> spriteTexturePaths, string scopeLabel)
    {
        int processedPsd = 0, changedPsd = 0, skippedPsdNotImporter = 0, failedPsd = 0;
        int processedTex = 0, changedTex = 0, failedTex = 0;

        int total = psdPaths.Count + spriteTexturePaths.Count;
        if (total <= 0)
            return;

        AssetDatabase.StartAssetEditing();
        try
        {
            int idx = 0;

            // PSD/PSB via official PSDImporter
            for (int i = 0; i < psdPaths.Count; i++)
            {
                var path = psdPaths[i];
                idx++;
                EditorUtility.DisplayProgressBar("Import Optimization", $"[PSD] {path}", idx / (float)total);

                processedPsd++;
                try
                {
                    var ai = AssetImporter.GetAtPath(path);
                    if (ai is not PSDImporter psdImporter)
                    {
                        skippedPsdNotImporter++;
                        continue;
                    }

                    bool changed = ApplyPsdImporterOptimization(psdImporter);
                    if (changed)
                    {
                        changedPsd++;
                        psdImporter.SaveAndReimport();
                    }
                }
                catch (Exception e)
                {
                    failedPsd++;
                    Debug.LogError($"[Import Optimization] PSD 失败：{path}\n{e}");
                }
            }

            // Sprite textures via TextureImporter
            for (int i = 0; i < spriteTexturePaths.Count; i++)
            {
                var path = spriteTexturePaths[i];
                idx++;
                EditorUtility.DisplayProgressBar("Import Optimization", $"[Sprite] {path}", idx / (float)total);

                processedTex++;
                try
                {
                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                        continue;

                    bool changed = ApplySpriteTextureOptimization(importer);
                    if (changed)
                    {
                        changedTex++;
                        importer.SaveAndReimport();
                    }
                }
                catch (Exception e)
                {
                    failedTex++;
                    Debug.LogError($"[Import Optimization] Sprite 失败：{path}\n{e}");
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        Debug.Log(
            $"[Import Optimization] 完成(scope={scopeLabel}). " +
            $"PSD: 处理={processedPsd}, 修改={changedPsd}, 跳过(非官方PSDImporter)={skippedPsdNotImporter}, 失败={failedPsd}. " +
            $"Sprite: 处理={processedTex}, 修改={changedTex}, 失败={failedTex}."
        );
    }

#if UNITY_2020_2_OR_NEWER
    private static bool ApplyPsdImporterOptimization(PSDImporter importer)
    {
        bool changed = false;

        if (importer.isReadable)
        {
            importer.isReadable = false;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        // NPOT：PSDImporter 没有公开 API，走 SerializedObject 修改 m_TextureImporterSettings.m_NPOTScale
        changed |= SetPsdImporterNpot(importer, TextureImporterNPOTScale.ToNearest);

        // 平台：Android/iOS/WebGL -> ASTC 6x6
        changed |= SetPsdImporterPlatform(importer, BuildTarget.Android);
        changed |= SetPsdImporterPlatform(importer, BuildTarget.iOS);
        changed |= SetPsdImporterPlatform(importer, BuildTarget.WebGL);

        return changed;
    }

    private static bool SetPsdImporterNpot(PSDImporter importer, TextureImporterNPOTScale npot)
    {
        try
        {
            var so = new SerializedObject(importer);
            var npotProp = so.FindProperty("m_TextureImporterSettings.m_NPOTScale");
            if (npotProp == null)
                return false;

            int v = (int)npot;
            if (npotProp.intValue == v)
                return false;

            npotProp.intValue = v;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool SetPsdImporterPlatform(PSDImporter importer, BuildTarget target)
    {
        var ps = importer.GetImporterPlatformSettings(target);
        bool changed = false;

        if (!ps.overridden)
        {
            ps.overridden = true;
            changed = true;
        }

        if (ps.textureCompression != TextureImporterCompression.Compressed)
        {
            ps.textureCompression = TextureImporterCompression.Compressed;
            changed = true;
        }

        if (ps.format != TextureImporterFormat.ASTC_6x6)
        {
            ps.format = TextureImporterFormat.ASTC_6x6;
            changed = true;
        }

        if (changed)
            importer.SetImporterPlatformSettings(ps);

        return changed;
    }
#endif

    private static bool ApplySpriteTextureOptimization(TextureImporter importer)
    {
        bool changed = false;

        // 安全起见：只处理 Sprite
        if (importer.textureType != TextureImporterType.Sprite)
            return false;

        if (importer.isReadable)
        {
            importer.isReadable = false;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (importer.npotScale != TextureImporterNPOTScale.ToNearest)
        {
            importer.npotScale = TextureImporterNPOTScale.ToNearest;
            changed = true;
        }

        // 平台：Android/iOS/WebGL -> ASTC 6x6
        changed |= SetTextureImporterPlatform(importer, "Android");
        changed |= SetTextureImporterPlatform(importer, "iPhone"); // iOS
        changed |= SetTextureImporterPlatform(importer, "WebGL");

        return changed;
    }

    private static bool SetTextureImporterPlatform(TextureImporter importer, string platformName)
    {
        var ps = importer.GetPlatformTextureSettings(platformName);
        bool changed = false;

        if (!ps.overridden)
        {
            ps.overridden = true;
            changed = true;
        }

        if (ps.textureCompression != TextureImporterCompression.Compressed)
        {
            ps.textureCompression = TextureImporterCompression.Compressed;
            changed = true;
        }

        if (ps.format != TextureImporterFormat.ASTC_6x6)
        {
            ps.format = TextureImporterFormat.ASTC_6x6;
            changed = true;
        }

        if (changed)
            importer.SetPlatformTextureSettings(ps);

        return changed;
    }

    private static (List<string> psdPaths, List<string> spriteTexturePaths) CollectTargetsFromSelection()
    {
        var psd = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tex = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
        if (string.IsNullOrEmpty(projectRoot))
            return (new List<string>(), new List<string>());

        foreach (var obj in Selection.objects ?? Array.Empty<UnityEngine.Object>())
        {
            if (obj == null) continue;
            var path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path)) continue;
            path = path.Replace('\\', '/');

            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (var p in CollectAllPsdPathsUnder(path))
                    psd.Add(p);
                foreach (var p in CollectAllSpriteTexturePathsUnder(path))
                    tex.Add(p);
                continue;
            }

            if (path.EndsWith(".psd", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".psb", StringComparison.OrdinalIgnoreCase))
                psd.Add(path);
            else
            {
                // 单个 Texture2D：只在它是 Sprite 时处理（避免影响非 Sprite 贴图）
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType == TextureImporterType.Sprite)
                    tex.Add(path);
            }
        }

        return (psd.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList(),
            tex.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private static List<string> CollectAllPsdPathsUnder(string rootFolder)
    {
        // 用 FindAssets 先收集后按扩展过滤（兼容）
        var guids = AssetDatabase.FindAssets("", new[] { rootFolder });
        var list = new List<string>();
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(p)) continue;
            if (p.EndsWith(".psd", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".psb", StringComparison.OrdinalIgnoreCase))
                list.Add(p.Replace('\\', '/'));
        }
        return list.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<string> CollectAllSpriteTexturePathsUnder(string rootFolder)
    {
        var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { rootFolder });
        var list = new List<string>(guids.Length);
        foreach (var g in guids)
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (string.IsNullOrEmpty(p)) continue;
            p = p.Replace('\\', '/');

            var importer = AssetImporter.GetAtPath(p) as TextureImporter;
            if (importer == null) continue;
            if (importer.textureType != TextureImporterType.Sprite) continue;
            list.Add(p);
        }
        return list.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }
}

