#if UNITY_EDITOR
using System;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Tools;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PsdTooling.McpTools.Editor
{
    internal static class McpParam
    {
        public static string S(JObject p, params string[] keys)
        {
            if (p == null || keys == null) return null;
            foreach (var k in keys)
            {
                var t = p[k];
                if (t == null || t.Type == JTokenType.Null) continue;
                var s = t.ToString();
                if (!string.IsNullOrWhiteSpace(s)) return s;
            }
            return null;
        }

        public static float F(JObject p, params string[] keys)
        {
            if (p == null || keys == null) return 0f;
            foreach (var k in keys)
            {
                var t = p[k];
                if (t == null || t.Type == JTokenType.Null) continue;

                try
                {
                    if (t.Type == JTokenType.Float || t.Type == JTokenType.Integer)
                        return t.Value<float>();
                }
                catch { /* ignore */ }

                var s = t.ToString();
                if (float.TryParse(s, out var f)) return f;
                if (double.TryParse(s, out var d)) return (float)d;
            }
            return 0f;
        }
    }

    [McpForUnityTool("GetPsdStructure", Description = "读取目标 PSD，返回结构树与画布信息（含 isSliceable）。", AutoRegister = true)]
    public static class GetPsdStructureTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var path = McpParam.S(@params, "path", "psdPath", "psd_path");
                if (string.IsNullOrWhiteSpace(path))
                    return new ErrorResponse("参数缺失：需要 'path'（例如 'Assets/Arts/foo.psd'）。");

                var result = PsdStructureAnalyzer.AnalyzePsd(path);
                return new SuccessResponse("OK", result);
            }
            catch (Exception e)
            {
                // 这里用 ToString() 而不是 Message：
                // - 某些异常的 Message 可能为空（当前现象：MCP 返回空 error）
                // - ToString() 能带出异常类型与堆栈，便于定位 PSD 解析失败原因
                return new ErrorResponse(e.ToString());
            }
        }
    }

    [McpForUnityTool("GetProjectComponents", Description = "扫描项目 Common UI Prefab 组件库，返回可复用组件清单。", AutoRegister = true)]
    public static class GetProjectComponentsTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var json = ProjectContextScanner.ScanCommonComponents();
                try
                {
                    // 组件扫描返回的是顶层数组 JSON；尽量返回结构化数据
                    var token = JToken.Parse(json);
                    return new SuccessResponse("OK", token);
                }
                catch
                {
                    return new SuccessResponse("OK", json);
                }
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("FetchLayerSlice", Description = "对指定 PSD 的指定 layerId 进行切图，返回生成的 Sprite 资产路径。", AutoRegister = true)]
    public static class FetchLayerSliceTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var psdPath = McpParam.S(@params, "psdPath", "psd_path", "path");
                var layerId = McpParam.S(@params, "layerId", "layer_id", "id");

                if (string.IsNullOrWhiteSpace(psdPath))
                    return new ErrorResponse("参数缺失：需要 'psdPath'（例如 'Assets/Arts/foo.psd'）。");
                if (string.IsNullOrWhiteSpace(layerId))
                    return new ErrorResponse("参数缺失：需要 'layerId'（来自 GetPsdStructure 的节点 layerId）。");

                var spriteAssetPath = PsdSlicingService.SliceLayer(psdPath, layerId);
                return new SuccessResponse("OK", new { spritePath = spriteAssetPath });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.ToString());
            }
        }
    }

    [McpForUnityTool("CreateCanvasNode", Description = "在场景中创建一个 RectTransform 节点（用于 UI 组装），返回层级路径。", AutoRegister = true)]
    public static class CreateCanvasNodeTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var parentPath = McpParam.S(@params, "parentPath", "parent_path", "parent");
                var name = McpParam.S(@params, "name");
                if (string.IsNullOrWhiteSpace(name))
                    return new ErrorResponse("参数缺失：需要 'name'。");

                var createdPath = PsdBuilderMcp.CreateCanvasNode(parentPath, name);
                return new SuccessResponse("OK", new { path = createdPath });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("InstantiateComponent", Description = "实例化一个 Prefab 到指定父节点下，返回实例层级路径。", AutoRegister = true)]
    public static class InstantiateComponentTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var parentPath = McpParam.S(@params, "parentPath", "parent_path", "parent");
                var prefabPath = McpParam.S(@params, "prefabPath", "prefab_path", "path");
                if (string.IsNullOrWhiteSpace(prefabPath))
                    return new ErrorResponse("参数缺失：需要 'prefabPath'（例如 'Assets/Prefabs/UI/Common/Btn_Common.prefab'）。");

                var createdPath = PsdBuilderMcp.InstantiateComponent(parentPath, prefabPath);
                return new SuccessResponse("OK", new { path = createdPath });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("SetElementLayout", Description = "还原 RectTransform 布局：直接传入 PSD 原始坐标 (psdX,psdY,width,height)。", AutoRegister = true)]
    public static class SetElementLayoutTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var path = McpParam.S(@params, "path");
                if (string.IsNullOrWhiteSpace(path))
                    return new ErrorResponse("参数缺失：需要 'path'（层级路径）。");

                var psdX = McpParam.F(@params, "psdX", "x", "psd_x");
                var psdY = McpParam.F(@params, "psdY", "y", "psd_y");
                var w = McpParam.F(@params, "width", "w");
                var h = McpParam.F(@params, "height", "h");
                var canvasW = McpParam.F(@params, "canvasWidth", "canvasW", "canvas_width");
                var canvasH = McpParam.F(@params, "canvasHeight", "canvasH", "canvas_height");
                var layoutMode = McpParam.S(@params, "layoutMode", "layout_mode", "mode");
                if (string.IsNullOrWhiteSpace(layoutMode))
                    layoutMode = "edge"; // backward-compatible default

                var ok = PsdBuilderMcp.SetElementLayout(path, psdX, psdY, w, h, canvasW, canvasH, layoutMode);
                return new SuccessResponse("OK", new { result = ok });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("SetImageSprite", Description = "给指定节点挂载/设置 Image.sprite（spritePath 为 Assets 相对路径）。", AutoRegister = true)]
    public static class SetImageSpriteTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var path = McpParam.S(@params, "path");
                var spritePath = McpParam.S(@params, "spritePath", "sprite_path", "path2");

                if (string.IsNullOrWhiteSpace(path))
                    return new ErrorResponse("参数缺失：需要 'path'（层级路径）。");
                if (string.IsNullOrWhiteSpace(spritePath))
                    return new ErrorResponse("参数缺失：需要 'spritePath'（例如 'Assets/Generated/.../Slices/foo.png'）。");

                var ok = PsdBuilderMcp.SetImageSprite(path, spritePath);
                return new SuccessResponse("OK", new { result = ok });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }

    [McpForUnityTool("SetTextContent", Description = "设置节点（或子节点）上的 TMP_Text 文本内容。", AutoRegister = true)]
    public static class SetTextContentTool
    {
        public static object HandleCommand(JObject @params)
        {
            try
            {
                var path = McpParam.S(@params, "path");
                var content = (@params?["content"] ?? @params?["text"])?.ToString();
                if (string.IsNullOrWhiteSpace(path))
                    return new ErrorResponse("参数缺失：需要 'path'（层级路径）。");

                var ok = PsdBuilderMcp.SetTextContent(path, content);
                return new SuccessResponse("OK", new { result = ok });
            }
            catch (Exception e)
            {
                return new ErrorResponse(e.Message);
            }
        }
    }
}
#endif

