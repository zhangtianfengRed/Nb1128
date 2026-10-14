using UnityEditor;

/// <summary>
/// 旧版 PSD 优化入口（菜单兼容）。
/// 已整合到 `Tools/Texture/Import Optimization/...`（ASTC 6x6 + NPOT，且不再包含 MaxSize 功能）。
/// </summary>
public static class PsdImporterOptimizerTool
{
    private const string MenuPath = "Tools/PSD Importer 优化/优化选中PSD(含文件夹)";
    private const string MenuPathAll = "Tools/PSD Importer 优化/优化整个项目PSD";
    private const string NewMenuSelected = "Tools/Texture/Import Optimization/Optimize Selected (PSD + Sprites)";
    private const string NewMenuAll = "Tools/Texture/Import Optimization/Optimize All Under Assets (PSD + Sprites)";

    [MenuItem(MenuPath)]
    private static void OptimizeSelected()
    {
        // 通过菜单转发，避免跨脚本引用导致的编译顺序/程序集问题
        EditorApplication.ExecuteMenuItem(NewMenuSelected);
    }

    [MenuItem(MenuPath, true)]
    private static bool OptimizeSelected_Validate()
    {
        // 永远可点：没选中 PSD/PSB 时，执行函数会弹提示
        return true;
    }

#if UNITY_2020_2_OR_NEWER
    [MenuItem(MenuPathAll)]
    private static void OptimizeAll()
    {
        // 通过菜单转发，避免跨脚本引用导致的编译顺序/程序集问题
        EditorApplication.ExecuteMenuItem(NewMenuAll);
    }
#endif
}

