using UnityEditor;

/// <summary>
/// 旧版入口：批量优化 Sprite 纹理导入设置（WebGL）。
/// 已整合到 `Tools/Texture/Import Optimization/...`（ASTC 6x6 + NPOT，且不再包含 MaxSize 功能）。
/// </summary>
public static class SpriteWebGLImportOptimizer
{
    [MenuItem("Tools/Texture/Optimize Sprites For WebGL (Legacy Wrapper)")]
    public static void OptimizeAllSpritesForWebGL()
    {
        // 兼容旧菜单：调用统一工具对整个 Assets 执行（会同时处理 PSD/PSB 与 Sprite）
        TextureImportOptimizationTool.InvokeOptimizeAllForLegacy();
    }

    [MenuItem("Tools/Texture/Optimize Sprites For WebGL (Selected Folders, Legacy Wrapper)")]
    public static void OptimizeSelectedFoldersForWebGL()
    {
        // 兼容旧菜单：调用统一工具对 Selection 执行
        TextureImportOptimizationTool.InvokeOptimizeSelectedForLegacy();
    }
}

