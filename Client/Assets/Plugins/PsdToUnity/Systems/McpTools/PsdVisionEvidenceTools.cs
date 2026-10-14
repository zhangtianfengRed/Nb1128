#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace PsdTooling.McpTools.Editor
{
    internal static class ImageEvidenceUtils
    {
        public static string EnsureFolder(string assetFolder)
        {
            assetFolder = assetFolder.Replace('\\', '/').TrimEnd('/');
            if (!assetFolder.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Folder must be under Assets/: {assetFolder}");

            if (AssetDatabase.IsValidFolder(assetFolder))
                return assetFolder;

            // Create nested folders
            var parts = assetFolder.Split('/');
            string cur = "Assets";
            for (int i = 1; i < parts.Length; i++)
            {
                var next = $"{cur}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
            return assetFolder;
        }

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Image";
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            name = name.Trim();
            return string.IsNullOrWhiteSpace(name) ? "Image" : name;
        }

        public static Texture2D ExtractSpriteTexture(Sprite sprite)
        {
            if (sprite == null) return null;
            var tex = sprite.texture;
            if (tex == null) return null;

            // Copy sprite rect pixels into a new readable texture
            var r = sprite.rect;
            var x = Mathf.RoundToInt(r.x);
            var y = Mathf.RoundToInt(r.y);
            var w = Mathf.RoundToInt(r.width);
            var h = Mathf.RoundToInt(r.height);

            try
            {
                var pixels = tex.GetPixels(x, y, w, h);
                var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                outTex.SetPixels(pixels);
                outTex.Apply(false, false);
                return outTex;
            }
            catch
            {
                // Might be non-readable; caller should make it readable if needed.
                return null;
            }
        }

        public static Texture2D ScaleToMax(Texture2D src, int maxSize)
        {
            if (src == null) return null;
            maxSize = Mathf.Clamp(maxSize, 16, 1024);
            int w = src.width;
            int h = src.height;
            if (w <= 0 || h <= 0) return src;

            float s = Mathf.Min((float)maxSize / w, (float)maxSize / h, 1f);
            int nw = Mathf.Max(1, Mathf.RoundToInt(w * s));
            int nh = Mathf.Max(1, Mathf.RoundToInt(h * s));
            if (nw == w && nh == h) return src;

            var dst = new Texture2D(nw, nh, TextureFormat.RGBA32, false);
            for (int y = 0; y < nh; y++)
            {
                float v = (y + 0.5f) / nh;
                for (int x = 0; x < nw; x++)
                {
                    float u = (x + 0.5f) / nw;
                    var c = src.GetPixelBilinear(u, v);
                    dst.SetPixel(x, y, c);
                }
            }
            dst.Apply(false, false);
            return dst;
        }

        public static object ComputeStats(Texture2D tex, int sampleStep = 2, byte alphaThreshold = 8)
        {
            if (tex == null) return null;
            sampleStep = Mathf.Clamp(sampleStep, 1, 16);

            var pixels = tex.GetPixels32();
            int w = tex.width;
            int h = tex.height;

            int minX = w, minY = h, maxX = -1, maxY = -1;
            long sumR = 0, sumG = 0, sumB = 0, sumA = 0;
            long count = 0;
            long opaqueCount = 0;

            for (int y = 0; y < h; y += sampleStep)
            {
                for (int x = 0; x < w; x += sampleStep)
                {
                    var c = pixels[y * w + x];
                    count++;
                    sumR += c.r;
                    sumG += c.g;
                    sumB += c.b;
                    sumA += c.a;

                    if (c.a >= alphaThreshold)
                    {
                        opaqueCount++;
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            float coverage = count > 0 ? (float)opaqueCount / count : 0f;
            var avg = count > 0
                ? new Color(
                    (float)sumR / count / 255f,
                    (float)sumG / count / 255f,
                    (float)sumB / count / 255f,
                    (float)sumA / count / 255f
                )
                : Color.clear;

            object bounds = null;
            if (maxX >= 0 && maxY >= 0)
            {
                bounds = new
                {
                    minX,
                    minY,
                    maxX,
                    maxY,
                    // normalized 0..1
                    minX01 = w > 0 ? (float)minX / w : 0f,
                    minY01 = h > 0 ? (float)minY / h : 0f,
                    maxX01 = w > 0 ? (float)maxX / w : 0f,
                    maxY01 = h > 0 ? (float)maxY / h : 0f,
                };
            }

            return new
            {
                width = w,
                height = h,
                alphaCoverage = coverage,
                avgColor = new { r = avg.r, g = avg.g, b = avg.b, a = avg.a },
                opaqueBounds = bounds
            };
        }

        // Average Hash (aHash) for quick visual similarity.
        public static string ComputeAHash(Texture2D tex, int size = 8)
        {
            if (tex == null) return null;
            size = Mathf.Clamp(size, 4, 16);

            // Downscale to size x size
            var small = ScaleToMax(tex, size);
            if (small.width != size || small.height != size)
            {
                // Ensure exact size (ScaleToMax keeps aspect); force exact by bilinear sampling.
                var exact = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        exact.SetPixel(x, y, tex.GetPixelBilinear(u, v));
                    }
                }
                exact.Apply(false, false);
                small = exact;
            }

            // Grayscale values
            var pixels = small.GetPixels32();
            int n = size * size;
            int[] g = new int[n];
            int sum = 0;
            for (int i = 0; i < n; i++)
            {
                var c = pixels[i];
                int gray = (c.r * 30 + c.g * 59 + c.b * 11) / 100;
                g[i] = gray;
                sum += gray;
            }
            int avg = sum / Mathf.Max(1, n);

            // Pack bits MSB-first
            ulong bits = 0;
            for (int i = 0; i < n; i++)
            {
                bits <<= 1;
                if (g[i] >= avg) bits |= 1;
            }
            return bits.ToString("X16");
        }

        public static void EnsureReadable(TextureImporter importer)
        {
            if (importer == null) return;
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }
    }

    [McpForUnityTool("CreateSpritePreview", Description = "为指定 sprite 生成缩略图 PNG（便于视觉分析），返回 previewPath。", AutoRegister = true)]
    public static class CreateSpritePreviewTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var spritePath = (@params?["spritePath"] ?? @params?["path"])?.ToString();
                if (string.IsNullOrWhiteSpace(spritePath))
                    return new ErrorResponse("参数缺失：需要 'spritePath'（Assets/.../xxx.png）。");

                int maxSize = @params?["maxSize"]?.ToObject<int?>() ?? @params?["max_size"]?.ToObject<int?>() ?? 256;
                var outFolder = (@params?["outputFolder"] ?? @params?["output_folder"])?.ToString();
                if (string.IsNullOrWhiteSpace(outFolder)) outFolder = "Assets/Generated/Previews";
                outFolder = ImageEvidenceUtils.EnsureFolder(outFolder);

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite == null)
                    return new ErrorResponse($"无法加载 Sprite: {spritePath}");

                // Ensure texture readable
                var importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
                ImageEvidenceUtils.EnsureReadable(importer);

                var tex = ImageEvidenceUtils.ExtractSpriteTexture(sprite);
                if (tex == null)
                    return new ErrorResponse("Sprite 贴图不可读，无法生成预览（请检查 TextureImporter.isReadable）。");

                var previewTex = ImageEvidenceUtils.ScaleToMax(tex, maxSize);
                var bytes = previewTex.EncodeToPNG();

                var baseName = ImageEvidenceUtils.SanitizeFileName(Path.GetFileNameWithoutExtension(spritePath));
                var previewPath = $"{outFolder}/{baseName}_preview_{maxSize}.png";
                var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
                if (string.IsNullOrEmpty(projectRoot))
                    return new ErrorResponse("无法解析 Unity 项目根目录（Directory.GetParent(Application.dataPath) 为 null）。");

                var full = Path.Combine(projectRoot, previewPath).Replace('\\', '/');
                var dir = Path.GetDirectoryName(full);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllBytes(full, bytes);
                AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceUpdate);
                return new SuccessResponse("OK", new { previewPath });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("GetSpriteStats", Description = "计算 sprite 的轻量统计信息（alphaCoverage/平均色/不透明包围盒等）。", AutoRegister = true)]
    public static class GetSpriteStatsTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var spritePath = (@params?["spritePath"] ?? @params?["path"])?.ToString();
                if (string.IsNullOrWhiteSpace(spritePath))
                    return new ErrorResponse("参数缺失：需要 'spritePath'（Assets/.../xxx.png）。");

                int sampleStep = @params?["sampleStep"]?.ToObject<int?>() ?? @params?["sample_step"]?.ToObject<int?>() ?? 2;
                int alphaThreshold = @params?["alphaThreshold"]?.ToObject<int?>() ?? @params?["alpha_threshold"]?.ToObject<int?>() ?? 8;

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite == null)
                    return new ErrorResponse($"无法加载 Sprite: {spritePath}");

                var importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
                ImageEvidenceUtils.EnsureReadable(importer);

                var tex = ImageEvidenceUtils.ExtractSpriteTexture(sprite);
                if (tex == null)
                    return new ErrorResponse("Sprite 贴图不可读，无法计算统计信息（请检查 TextureImporter.isReadable）。");

                var stats = ImageEvidenceUtils.ComputeStats(tex, sampleStep, (byte)Mathf.Clamp(alphaThreshold, 0, 255));
                var hash = ImageEvidenceUtils.ComputeAHash(tex, 8);
                return new SuccessResponse("OK", new { stats, aHash = hash });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("GetSpriteHash", Description = "计算 sprite 的 aHash（用于相似度聚类/动态列表候选识别）。", AutoRegister = true)]
    public static class GetSpriteHashTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var spritePath = (@params?["spritePath"] ?? @params?["path"])?.ToString();
                if (string.IsNullOrWhiteSpace(spritePath))
                    return new ErrorResponse("参数缺失：需要 'spritePath'。");

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite == null)
                    return new ErrorResponse($"无法加载 Sprite: {spritePath}");

                var importer = AssetImporter.GetAtPath(spritePath) as TextureImporter;
                ImageEvidenceUtils.EnsureReadable(importer);

                var tex = ImageEvidenceUtils.ExtractSpriteTexture(sprite);
                if (tex == null)
                    return new ErrorResponse("Sprite 贴图不可读，无法计算 hash（请检查 TextureImporter.isReadable）。");

                var hash = ImageEvidenceUtils.ComputeAHash(tex, 8);
                return new SuccessResponse("OK", new { aHash = hash });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("CollectLayerEvidence", Description = "对指定 PSD 的 layerId 列表按需切图，并返回 spritePath + previewPath + stats（用于视觉/提示词决策）。", AutoRegister = true)]
    public static class CollectLayerEvidenceTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var psdPath = (@params?["psdPath"] ?? @params?["path"])?.ToString();
                if (string.IsNullOrWhiteSpace(psdPath))
                    return new ErrorResponse("参数缺失：需要 'psdPath'。");

                var arr = @params?["layerIds"] as JArray ?? @params?["layer_ids"] as JArray;
                if (arr == null || arr.Count == 0)
                    return new ErrorResponse("参数缺失：需要 'layerIds' 数组。");

                int maxSize = @params?["maxSize"]?.ToObject<int?>() ?? @params?["max_size"]?.ToObject<int?>() ?? 192;
                int sampleStep = @params?["sampleStep"]?.ToObject<int?>() ?? @params?["sample_step"]?.ToObject<int?>() ?? 2;
                int alphaThreshold = @params?["alphaThreshold"]?.ToObject<int?>() ?? @params?["alpha_threshold"]?.ToObject<int?>() ?? 8;

                var items = new List<object>(arr.Count);
                foreach (var t in arr)
                {
                    var layerId = t?.ToString();
                    if (string.IsNullOrWhiteSpace(layerId)) continue;

                    try
                    {
                        var spritePath = PsdSlicingService.SliceLayer(psdPath, layerId);
                        var preview = CreatePreview(spritePath, maxSize);
                        var statsAndHash = GetStats(spritePath, sampleStep, alphaThreshold);
                        items.Add(new { layerId, spritePath, previewPath = preview, evidence = statsAndHash });
                    }
                    catch (Exception ex)
                    {
                        items.Add(new { layerId, error = ex.Message });
                    }
                }

                return new SuccessResponse("OK", new { psdPath, count = items.Count, items });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }

        private static string CreatePreview(string spritePath, int maxSize)
        {
            var p = new JObject
            {
                ["spritePath"] = spritePath,
                ["maxSize"] = maxSize,
                ["outputFolder"] = "Assets/Generated/Previews"
            };
            CreateSpritePreviewTool.HandleCommand(p);
            // 返回可预测路径（与 CreateSpritePreviewTool 一致）
            var baseName = ImageEvidenceUtils.SanitizeFileName(Path.GetFileNameWithoutExtension(spritePath));
            return $"Assets/Generated/Previews/{baseName}_preview_{Mathf.Clamp(maxSize, 16, 1024)}.png";
        }

        private static object GetStats(string spritePath, int sampleStep, int alphaThreshold)
        {
            var p = new JObject
            {
                ["spritePath"] = spritePath,
                ["sampleStep"] = sampleStep,
                ["alphaThreshold"] = alphaThreshold
            };
            // Reuse implementation
            var resp = GetSpriteStatsTool.HandleCommand(p);
            if (resp is SuccessResponse ok)
                return ok.Data;
            return null;
        }
    }
}
#endif

