using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;

/// <summary>
/// 自动递增小版本号。
/// 约定：版本号格式为 MainVersion.SubVersion.BuildVersion。
/// </summary>
public sealed class AutoBuildVersion : IPreprocessBuildWithReport
{
    // Legacy path (old pipeline). Prefer BuildTool selected config when available.
    private const string LegacyBuildSettingPath = "Assets/Editor/BuildSetting.asset";
    private const string BuildToolActiveConfigPrefsKey = "BuildTool.ActiveConfigPath";

    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (BuildTool.Entry.AndroidApkBuild.IsBuilding)
            return;

        if (!TryBumpBuildVersion(out var versionString))
        {
            Debug.LogWarning("[AutoBuildVersion] 未能更新版本号（未找到可用的 BuildToolConfig 或 Legacy BuildSetting）。");
            return;
        }
    }

    private static bool TryBumpBuildVersion(out string versionString)
    {
        versionString = string.Empty;

        // 1) Prefer BuildTool selected config (CLI -configPath or EditorPrefs selection)
        var cfgPath = GetBuildToolConfigPath();
        if (!string.IsNullOrEmpty(cfgPath))
        {
            var cfgAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(cfgPath);
            if (cfgAsset != null && TryBumpBuildToolConfig(cfgAsset, cfgPath, out versionString))
                return true;
        }

        // 2) Legacy fallback
        var legacy = AssetDatabase.LoadAssetAtPath<ScriptableObject>(LegacyBuildSettingPath);
        if (legacy == null)
        {
            Debug.LogWarning($"[AutoBuildVersion] 找不到 Legacy BuildSetting.asset：{LegacyBuildSettingPath}（已尝试使用当前 BuildToolConfig）。");
            return false;
        }

        var soLegacy = new SerializedObject(legacy);
        var mainProp = soLegacy.FindProperty("MainVersion");
        var subProp = soLegacy.FindProperty("SubVersion");
        var buildProp = soLegacy.FindProperty("BuildVersion");

        if (mainProp == null || subProp == null || buildProp == null)
        {
            Debug.LogWarning("[AutoBuildVersion] Legacy BuildSetting.asset 缺少版本字段。");
            return false;
        }

        var newBuild = Mathf.Max(0, buildProp.intValue + 1);
        buildProp.intValue = newBuild;
        soLegacy.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(legacy);
        AssetDatabase.SaveAssets();

        versionString = $"{mainProp.intValue}.{subProp.intValue}.{newBuild}";
        Debug.Log($"[AutoBuildVersion] Legacy 版本号已更新为 {versionString}");
        return true;
    }

    private static bool TryBumpBuildToolConfig(ScriptableObject cfgAsset, string cfgPath, out string versionString)
    {
        versionString = string.Empty;

        try
        {
            var so = new SerializedObject(cfgAsset);
            var buildVersionProp = so.FindProperty("buildVersion");
            if (buildVersionProp == null || buildVersionProp.propertyType != SerializedPropertyType.String)
                return false;

            var old = (buildVersionProp.stringValue ?? string.Empty).Trim();
            if (!TryParseSemver3(old, out var a, out var b, out var c))
            {
                Debug.LogWarning($"[AutoBuildVersion] BuildToolConfig.buildVersion 格式不正确：'{old}'（期望类似 1.2.3） path={cfgPath}");
                return false;
            }

            c = Mathf.Max(0, c + 1);
            versionString = $"{a}.{b}.{c}";

            buildVersionProp.stringValue = versionString;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(cfgAsset);
            AssetDatabase.SaveAssets();

            Debug.Log($"[AutoBuildVersion] BuildToolConfig 版本号已更新为 {versionString}  ({cfgPath})");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AutoBuildVersion] 更新 BuildToolConfig 版本号失败：{ex.Message} path={cfgPath}");
            return false;
        }
    }

    private static bool TryParseSemver3(string s, out int a, out int b, out int c)
    {
        a = 0; b = 0; c = 0;
        if (string.IsNullOrEmpty(s)) return false;
        var parts = s.Split('.');
        if (parts.Length < 3) return false;
        return int.TryParse(parts[0], out a) && int.TryParse(parts[1], out b) && int.TryParse(parts[2], out c);
    }

    private static string GetBuildToolConfigPath()
    {
        // CLI build: prefer -configPath
        try
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
            {
                var k = args[i];
                if (string.Equals(k, "-configPath", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(k, "configPath", StringComparison.OrdinalIgnoreCase))
                {
                    var v = args[i + 1];
                    if (!string.IsNullOrEmpty(v))
                        return v;
                }
            }
        }
        catch
        {
            // ignore
        }

        // GUI build: prefer the currently selected config in BuildTool window.
        var p = EditorPrefs.GetString(BuildToolActiveConfigPrefsKey, string.Empty);
        return string.IsNullOrEmpty(p) ? string.Empty : p;
    }

    // NOTE:
    // We intentionally do NOT sync version into StarkBuilderSetting.asset anymore.
    // Reason: StarkSDK uses that version to name output files (e.g. "0.0.2.framework.js"),
    // which may break downstream toolchains expecting fixed names (e.g. "webgl.framework.js").
}
