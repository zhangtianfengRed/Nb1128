using UnityEditor;
using UnityEngine;

/// <summary>
/// 广告平台宏定义编辑器工具
/// 长工
/// 2025-01-XX
/// </summary>
public class AdPlatformMacroEditor
{
    private const string USE_PC_AD_IN_EDITOR_MACRO = "USE_PC_AD_IN_EDITOR";
    private const string DOUYIN_MINIGAME_MACRO = "DOUYIN_MINIGAME";
    private const string WECHAT_MINIGAME_MACRO = "WECHAT_MINIGAME";
    // Legacy macro (historical). We no longer set it, but we still clean it up to avoid pollution.
    private const string WEIXINMINIGAME_MACRO = "WEIXINMINIGAME";

    public enum MiniGamePlatform
    {
        None = 0,
        Douyin = 1,
        WeChat = 2,
    }

    /// <summary>
    /// 检查是否启用了在Editor下使用PC平台广告的宏
    /// </summary>
    public static bool IsUsePCAdInEditorEnabled()
    {
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(EditorUserBuildSettings.selectedBuildTargetGroup);
        return defines.Contains(USE_PC_AD_IN_EDITOR_MACRO);
    }

    /// <summary>
    /// 切换在Editor下是否使用PC平台广告
    /// </summary>
    public static void ToggleUsePCAdInEditor()
    {
        bool currentState = IsUsePCAdInEditorEnabled();
        SetUsePCAdInEditor(!currentState);
    }

    /// <summary>
    /// 设置是否在Editor下使用PC平台广告
    /// </summary>
    public static void SetUsePCAdInEditor(bool enable)
    {
        BuildTargetGroup buildTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup);
        
        if (enable)
        {
            // 添加宏
            if (!defines.Contains(USE_PC_AD_IN_EDITOR_MACRO))
            {
                if (string.IsNullOrEmpty(defines))
                {
                    defines = USE_PC_AD_IN_EDITOR_MACRO;
                }
                else
                {
                    defines += ";" + USE_PC_AD_IN_EDITOR_MACRO;
                }
                PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, defines);
                Debug.Log($"[AdPlatformMacroEditor] 已启用 {USE_PC_AD_IN_EDITOR_MACRO} 宏");
            }
        }
        else
        {
            // 移除宏
            if (defines.Contains(USE_PC_AD_IN_EDITOR_MACRO))
            {
                string[] defineArray = defines.Split(';');
                System.Collections.Generic.List<string> newDefines = new System.Collections.Generic.List<string>();
                foreach (string define in defineArray)
                {
                    if (define != USE_PC_AD_IN_EDITOR_MACRO)
                    {
                        newDefines.Add(define);
                    }
                }
                defines = string.Join(";", newDefines.ToArray());
                PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, defines);
                Debug.Log($"[AdPlatformMacroEditor] 已禁用 {USE_PC_AD_IN_EDITOR_MACRO} 宏");
            }
        }
        
        AssetDatabase.Refresh();
    }

    /// <summary>
    /// 获取当前平台宏状态信息
    /// </summary>
    public static string GetPlatformMacroStatus()
    {
        BuildTargetGroup buildTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup);
        
        System.Text.StringBuilder status = new System.Text.StringBuilder();
        status.AppendLine($"当前构建目标: {buildTargetGroup}");
        status.AppendLine($"USE_PC_AD_IN_EDITOR: {(defines.Contains(USE_PC_AD_IN_EDITOR_MACRO) ? "启用" : "禁用")}");
        status.AppendLine($"DOUYIN_MINIGAME: {(defines.Contains(DOUYIN_MINIGAME_MACRO) ? "启用" : "禁用")}");
        status.AppendLine($"WECHAT_MINIGAME: {(defines.Contains(WECHAT_MINIGAME_MACRO) ? "启用" : "禁用")}");
        status.AppendLine($"WEIXINMINIGAME: {(defines.Contains(WEIXINMINIGAME_MACRO) ? "启用" : "禁用")}");
        
        return status.ToString();
    }

    public static MiniGamePlatform GetMiniGamePlatform()
    {
        BuildTargetGroup buildTargetGroup = EditorUserBuildSettings.selectedBuildTargetGroup;
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup);
        if (defines.Contains(DOUYIN_MINIGAME_MACRO)) return MiniGamePlatform.Douyin;
        // Treat legacy WEIXINMINIGAME as WeChat for display, but we won't set it anymore.
        if (defines.Contains(WECHAT_MINIGAME_MACRO) || defines.Contains(WEIXINMINIGAME_MACRO)) return MiniGamePlatform.WeChat;
        return MiniGamePlatform.None;
    }

    /// <summary>
    /// 切换小游戏平台宏（互斥）：
    /// - 抖音：DOUYIN_MINIGAME
    /// - 微信：WECHAT_MINIGAME
    /// - None：清除上述宏
    /// </summary>
    public static void SetMiniGamePlatform(MiniGamePlatform platform)
    {
        // 关键：宏是按 BuildTargetGroup 存的。
        // 纯 WebGL 打包时真正生效的是 BuildTargetGroup.WebGL；只改 selectedBuildTargetGroup 可能导致“看似切了，但纯WebGL包没切”的问题。
        // 因此这里统一对：Selected + WebGL + Standalone 三个组同时应用（避免 Editor 测试/打包混用导致困扰）。

        var groups = new System.Collections.Generic.HashSet<BuildTargetGroup>();
        groups.Add(EditorUserBuildSettings.selectedBuildTargetGroup);
        groups.Add(BuildTargetGroup.WebGL);
        groups.Add(BuildTargetGroup.Standalone);

        foreach (var g in groups)
        {
            ApplyMiniGameDefinesForGroup(g, platform);
        }

        Debug.Log($"[AdPlatformMacroEditor] 已切换小游戏平台宏：{platform}（已同步到 Selected/WebGL/Standalone）");
        AssetDatabase.Refresh();
    }

    private static void ApplyMiniGameDefinesForGroup(BuildTargetGroup group, MiniGamePlatform platform)
    {
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(group);

        var defineArray = string.IsNullOrEmpty(defines) ? new string[0] : defines.Split(';');
        var newDefines = new System.Collections.Generic.List<string>();
        foreach (string d in defineArray)
        {
            if (string.IsNullOrWhiteSpace(d)) continue;
            if (d == DOUYIN_MINIGAME_MACRO) continue;
            if (d == WECHAT_MINIGAME_MACRO) continue;
            if (d == WEIXINMINIGAME_MACRO) continue;
            newDefines.Add(d);
        }

        if (platform == MiniGamePlatform.Douyin)
        {
            newDefines.Add(DOUYIN_MINIGAME_MACRO);
        }
        else if (platform == MiniGamePlatform.WeChat)
        {
            newDefines.Add(WECHAT_MINIGAME_MACRO);
        }

        defines = string.Join(";", newDefines.ToArray());
        PlayerSettings.SetScriptingDefineSymbolsForGroup(group, defines);
    }
}

/// <summary>
/// 广告平台宏定义菜单
/// </summary>
public class AdPlatformMacroMenu
{
    [MenuItem("Tools/广告平台/切换Editor下使用PC平台广告", false, 1)]
    public static void ToggleUsePCAdInEditor()
    {
        AdPlatformMacroEditor.ToggleUsePCAdInEditor();
    }

    [MenuItem("Tools/广告平台/切换Editor下使用PC平台广告", true)]
    public static bool ToggleUsePCAdInEditorValidate()
    {
        // 只在Editor下显示
        return Application.isEditor;
    }

    [MenuItem("Tools/广告平台/查看平台宏状态", false, 2)]
    public static void ShowPlatformMacroStatus()
    {
        string status = AdPlatformMacroEditor.GetPlatformMacroStatus();
        EditorUtility.DisplayDialog("广告平台宏状态", status, "确定");
        Debug.Log($"[AdPlatformMacroMenu] 平台宏状态:\n{status}");
    }

    // ===== 小游戏平台切换（抖音/微信） =====

    [MenuItem("Tools/小游戏平台/切换到抖音(设置 DOUYIN_MINIGAME)", false, 1)]
    public static void UseDouyinMiniGame()
    {
        AdPlatformMacroEditor.SetMiniGamePlatform(AdPlatformMacroEditor.MiniGamePlatform.Douyin);
    }

    [MenuItem("Tools/小游戏平台/切换到微信(设置 WECHAT_MINIGAME)", false, 2)]
    public static void UseWeChatMiniGame()
    {
        AdPlatformMacroEditor.SetMiniGamePlatform(AdPlatformMacroEditor.MiniGamePlatform.WeChat);
    }

    [MenuItem("Tools/小游戏平台/清除小游戏平台宏(使用Other/PC逻辑)", false, 3)]
    public static void ClearMiniGamePlatform()
    {
        AdPlatformMacroEditor.SetMiniGamePlatform(AdPlatformMacroEditor.MiniGamePlatform.None);
    }

    [MenuItem("Tools/小游戏平台/查看当前小游戏平台", false, 20)]
    public static void ShowMiniGamePlatform()
    {
        var p = AdPlatformMacroEditor.GetMiniGamePlatform();
        EditorUtility.DisplayDialog("当前小游戏平台", p.ToString(), "确定");
    }

    [MenuItem("Tools/小游戏平台/切换到抖音(设置 DOUYIN_MINIGAME)", true)]
    public static bool UseDouyinMiniGameValidate()
    {
        if (!Application.isEditor) return false;
        var p = AdPlatformMacroEditor.GetMiniGamePlatform();
        Menu.SetChecked("Tools/小游戏平台/切换到抖音(设置 DOUYIN_MINIGAME)", p == AdPlatformMacroEditor.MiniGamePlatform.Douyin);
        return true;
    }

    [MenuItem("Tools/小游戏平台/切换到微信(设置 WECHAT_MINIGAME)", true)]
    public static bool UseWeChatMiniGameValidate()
    {
        if (!Application.isEditor) return false;
        var p = AdPlatformMacroEditor.GetMiniGamePlatform();
        Menu.SetChecked("Tools/小游戏平台/切换到微信(设置 WECHAT_MINIGAME)", p == AdPlatformMacroEditor.MiniGamePlatform.WeChat);
        return true;
    }

    [MenuItem("Tools/小游戏平台/清除小游戏平台宏(使用Other/PC逻辑)", true)]
    public static bool ClearMiniGamePlatformValidate()
    {
        if (!Application.isEditor) return false;
        var p = AdPlatformMacroEditor.GetMiniGamePlatform();
        Menu.SetChecked("Tools/小游戏平台/清除小游戏平台宏(使用Other/PC逻辑)", p == AdPlatformMacroEditor.MiniGamePlatform.None);
        return true;
    }

    [MenuItem("Tools/广告平台/启用Editor下使用PC平台广告", false, 11)]
    public static void EnableUsePCAdInEditor()
    {
        AdPlatformMacroEditor.SetUsePCAdInEditor(true);
    }

    [MenuItem("Tools/广告平台/启用Editor下使用PC平台广告", true)]
    public static bool EnableUsePCAdInEditorValidate()
    {
        if (!Application.isEditor)
            return false;
        // 如果已经启用，则禁用菜单项
        return !AdPlatformMacroEditor.IsUsePCAdInEditorEnabled();
    }

    [MenuItem("Tools/广告平台/禁用Editor下使用PC平台广告", false, 12)]
    public static void DisableUsePCAdInEditor()
    {
        AdPlatformMacroEditor.SetUsePCAdInEditor(false);
    }

    [MenuItem("Tools/广告平台/禁用Editor下使用PC平台广告", true)]
    public static bool DisableUsePCAdInEditorValidate()
    {
        if (!Application.isEditor)
            return false;
        // 如果已经禁用，则禁用菜单项
        return AdPlatformMacroEditor.IsUsePCAdInEditorEnabled();
    }
}

