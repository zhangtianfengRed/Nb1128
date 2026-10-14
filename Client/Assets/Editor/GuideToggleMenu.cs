using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor 菜单：Tools/新手引导/启用
/// - 勾选=启用引导；取消勾选=关闭引导（仅 Editor/Development Build 生效）
/// - 状态持久化到 EditorPrefs，并同步写入 PlayerPrefs 以便 Play 模式立即生效
/// </summary>
public static class GuideToggleMenu
{
    private const string MenuPath = "Tools/新手引导/启用";
    private const string EditorPrefsKey = "NumberBattle.__DEV_GUIDE_ENABLED__";

    [MenuItem(MenuPath, priority = 2000)]
    private static void Toggle()
    {
        bool next = !GetEnabled();
        SetEnabled(next);
        ApplyToRuntime(next);
    }

    // 用 validate 来刷新勾选状态
    [MenuItem(MenuPath, validate = true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, GetEnabled());
        return true;
    }

    private static bool GetEnabled()
    {
        return EditorPrefs.GetBool(EditorPrefsKey, true);
    }

    private static void SetEnabled(bool enabled)
    {
        EditorPrefs.SetBool(EditorPrefsKey, enabled);
    }

    private static void ApplyToRuntime(bool enabled)
    {
        // 同步到 PlayerPrefs，让 Play 模式/运行时读取一致
        PlayerPrefs.SetInt(GuideDevSettings.PlayerPrefsKey, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}

