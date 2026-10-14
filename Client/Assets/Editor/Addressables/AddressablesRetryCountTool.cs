using System.Reflection;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// 一键将项目内所有 BundledAssetGroupSchema 的重试次数（RetryCount）设置为指定值。
/// 说明：
/// - 这里直接扫描并修改 Schema 资产（t:BundledAssetGroupSchema），覆盖所有 Addressables 组/模板等。
/// - 通过反射兼容不同 Addressables 包版本（字段/属性名可能变化）。
/// </summary>
public static class AddressablesRetryCountTool
{
    private const int TargetRetryCount = 5;
    private const string AddressablesTemplatesRoot = "Assets/AddressableAssetsData/AssetGroupTemplates";

    [MenuItem("Tools/Addressables/Set RetryCount = 5 (All Bundled Schemas)")]
    public static void SetAllBundledSchemasRetryCountTo5()
    {
        if (!EditorUtility.DisplayDialog(
                "Addressables",
                $"将项目内所有 BundledAssetGroupSchema 的 RetryCount 设置为 {TargetRetryCount}？\n\n" +
                "这会修改 AddressablesData 下的 schema 资产并保存。",
                "OK",
                "Cancel"))
        {
            return;
        }

        // Settings 可能为空（例如 Addressables 尚未初始化），但我们仍然可以扫描 schema 资产并修改。
        if (AddressableAssetSettingsDefaultObject.Settings == null)
            Debug.LogWarning("[AddressablesRetryCountTool] AddressableAssetSettingsDefaultObject.Settings is null. Will still scan BundledAssetGroupSchema assets.");

        int visited = 0;
        int changed = 0;
        int missing = 0;
        int unsupported = 0;
        int subAssetsChanged = 0;

        string[] schemaGuids = AssetDatabase.FindAssets("t:BundledAssetGroupSchema");
        foreach (var guid in schemaGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var schema = AssetDatabase.LoadAssetAtPath<BundledAssetGroupSchema>(path);
            if (schema == null)
            {
                missing++;
                continue;
            }

            visited++;
            var result = TrySetRetryCount(schema, TargetRetryCount);
            if (result == SetResult.Changed)
            {
                changed++;
                EditorUtility.SetDirty(schema);
            }
            else if (result == SetResult.Unsupported)
            {
                unsupported++;
            }
        }

        // Some Addressables assets (especially group templates) may contain BundledAssetGroupSchema as sub-assets.
        // Example: Assets/AddressableAssetsData/AssetGroupTemplates/Packed Assets.asset contains m_RetryCount.
        if (AssetDatabase.IsValidFolder(AddressablesTemplatesRoot))
        {
            string[] templateRootGuids = AssetDatabase.FindAssets("t:Object", new[] { AddressablesTemplatesRoot });
            foreach (var guid in templateRootGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;

                var objs = AssetDatabase.LoadAllAssetsAtPath(path);
                if (objs == null || objs.Length <= 0) continue;

                foreach (var obj in objs)
                {
                    var schema = obj as BundledAssetGroupSchema;
                    if (schema == null) continue;

                    var result = TrySetRetryCount(schema, TargetRetryCount);
                    if (result == SetResult.Changed)
                    {
                        subAssetsChanged++;
                        EditorUtility.SetDirty(schema);
                    }
                    else if (result == SetResult.Unsupported)
                    {
                        unsupported++;
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[AddressablesRetryCountTool] Done. target={TargetRetryCount}, visited={visited}, changed={changed}, subAssetsChanged={subAssetsChanged}, missing={missing}, unsupported={unsupported}");
        EditorUtility.DisplayDialog(
            "Addressables",
            $"完成。\n\nTarget: {TargetRetryCount}\nVisited: {visited}\nChanged: {changed}\nSubAssetsChanged: {subAssetsChanged}\nMissing: {missing}\nUnsupported: {unsupported}",
            "OK");
    }

    private enum SetResult
    {
        NoChange = 0,
        Changed = 1,
        Unsupported = 2,
    }

    private static SetResult TrySetRetryCount(BundledAssetGroupSchema schema, int retryCount)
    {
        if (schema == null)
            return SetResult.Unsupported;

        var t = schema.GetType();

        // Newer/alternate versions may expose a property.
        var prop = t.GetProperty("RetryCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(int))
        {
            int old = (int)prop.GetValue(schema, null);
            if (old == retryCount) return SetResult.NoChange;
            prop.SetValue(schema, retryCount, null);
            return SetResult.Changed;
        }

        // Common serialized field name seen in schema YAML: m_RetryCount
        var field = t.GetField("m_RetryCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field != null && field.FieldType == typeof(int))
        {
            int old = (int)field.GetValue(schema);
            if (old == retryCount) return SetResult.NoChange;
            field.SetValue(schema, retryCount);
            return SetResult.Changed;
        }

        Debug.LogWarning($"[AddressablesRetryCountTool] Unsupported schema type or missing field/property. type={t.FullName}, asset='{AssetDatabase.GetAssetPath(schema)}'");
        return SetResult.Unsupported;
    }
}

