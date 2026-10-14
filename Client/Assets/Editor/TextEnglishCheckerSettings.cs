#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;

/// <summary>
/// 文本英文检查工具配置
/// 用于保存白名单路径
/// </summary>
[Serializable]
public class TextEnglishCheckerSettings : ScriptableObject
{
    [Title("白名单路径设置", "指定需要扫描的文件夹路径（相对于Assets目录）", TitleAlignments.Centered)]
    [Tooltip("在此添加需要扫描的Prefab和Scene文件夹路径")]
    [ListDrawerSettings(ShowIndexLabels = true, ListElementLabelName = "GetPathLabel")]
    [FolderPath(RequireExistingPath = false)]
    [LabelText("扫描路径")]
    [PropertyOrder(1)]
    public List<string> scanPaths = new List<string>();
    
    private const string SettingsPath = "Assets/Editor/TextEnglishCheckerSettings.asset";
    
    private string GetPathLabel(int index)
    {
        if (index < 0 || index >= scanPaths.Count)
            return $"路径 {index + 1}";
        return string.IsNullOrEmpty(scanPaths[index]) ? $"路径 {index + 1} (空)" : scanPaths[index];
    }
    
    /// <summary>
    /// 加载或创建配置
    /// </summary>
    public static TextEnglishCheckerSettings LoadOrCreate()
    {
        var settings = UnityEditor.AssetDatabase.LoadAssetAtPath<TextEnglishCheckerSettings>(SettingsPath);
        if (settings == null)
        {
            settings = CreateInstance<TextEnglishCheckerSettings>();
            // 设置默认路径
            if (settings.scanPaths.Count == 0)
            {
                settings.scanPaths.Add("Assets");
            }
            UnityEditor.AssetDatabase.CreateAsset(settings, SettingsPath);
            UnityEditor.AssetDatabase.SaveAssets();
        }
        return settings;
    }
    
    /// <summary>
    /// 保存配置
    /// </summary>
    public void Save()
    {
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
    }
}

#endif

