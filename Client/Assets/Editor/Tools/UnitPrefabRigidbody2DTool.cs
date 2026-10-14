using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Batch add Rigidbody2D (Kinematic) for unit prefabs configured in tb_unit_ref.json.
/// </summary>
public static class UnitPrefabRigidbody2DTool
{
    private const string UnitTableJsonPath = "Assets/Resources/Ref/tb_unit_ref.json";
    private const string AddressablesContentRoot = "Assets/AddressablesContent/";
    private const string MenuPath = "Tools/Fight/Units/Add Rigidbody2D (Kinematic)";

    [Serializable]
    private class UnitTable
    {
        public UnitRow[] datas;
    }

    [Serializable]
    private class UnitRow
    {
        public string link;
        public string link01;
    }

    [MenuItem(MenuPath)]
    private static void AddRigidbody2DToUnits()
    {
        var unitTable = LoadUnitTable();
        if (unitTable == null || unitTable.datas == null || unitTable.datas.Length == 0)
        {
            Debug.LogError($"[UnitRigidbody2D] Unit table is empty or missing: {UnitTableJsonPath}");
            return;
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in unitTable.datas)
        {
            if (row == null) continue;
            if (!string.IsNullOrEmpty(row.link)) keys.Add(row.link);
            if (!string.IsNullOrEmpty(row.link01)) keys.Add(row.link01);
        }

        if (keys.Count == 0)
        {
            Debug.LogWarning("[UnitRigidbody2D] No prefab keys found in unit table.");
            return;
        }

        int processed = 0;
        int changed = 0;
        int added = 0;
        int updatedExisting = 0;
        int updatedChildOnly = 0;
        int errors = 0;
        var missing = new List<string>();

        AssetDatabase.StartAssetEditing();
        try
        {
            int idx = 0;
            foreach (var key in keys)
            {
                idx++;
                string prefabPath = ResolvePrefabPath(key);
                if (string.IsNullOrEmpty(prefabPath))
                {
                    missing.Add(key);
                    continue;
                }

                EditorUtility.DisplayProgressBar(
                    "Unit Rigidbody2D",
                    $"[{idx}/{keys.Count}] {prefabPath}",
                    idx / (float)keys.Count);

                try
                {
                    if (ProcessPrefab(prefabPath, ref added, ref updatedExisting, ref updatedChildOnly))
                    {
                        changed++;
                    }
                    processed++;
                }
                catch (Exception e)
                {
                    errors++;
                    Debug.LogError($"[UnitRigidbody2D] Failed: {prefabPath}\n{e}");
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log(
            $"[UnitRigidbody2D] Done. Keys={keys.Count}, Processed={processed}, " +
            $"Changed={changed}, Added={added}, UpdatedExisting={updatedExisting}, " +
            $"UpdatedChildOnly={updatedChildOnly}, Missing={missing.Count}, Errors={errors}");

        if (missing.Count > 0)
        {
            string preview = string.Join("\n", missing.GetRange(0, Mathf.Min(30, missing.Count)));
            string suffix = missing.Count > 30 ? "\n..." : "";
            Debug.LogWarning($"[UnitRigidbody2D] Missing prefab keys:\n{preview}{suffix}");
        }
    }

    private static bool ProcessPrefab(string prefabPath, ref int added, ref int updatedExisting, ref int updatedChildOnly)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        if (root == null)
        {
            return false;
        }

        bool modified = false;
        try
        {
            var rootRb = root.GetComponent<Rigidbody2D>();
            var allRb = root.GetComponentsInChildren<Rigidbody2D>(true);

            if (rootRb != null)
            {
                if (rootRb.bodyType != RigidbodyType2D.Kinematic)
                {
                    rootRb.bodyType = RigidbodyType2D.Kinematic;
                    modified = true;
                }
                updatedExisting++;
            }
            else if (allRb != null && allRb.Length > 0)
            {
                foreach (var rb in allRb)
                {
                    if (rb != null && rb.bodyType != RigidbodyType2D.Kinematic)
                    {
                        rb.bodyType = RigidbodyType2D.Kinematic;
                        modified = true;
                    }
                }
                updatedChildOnly++;
            }
            else
            {
                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                added++;
                modified = true;
            }

            if (modified)
            {
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return modified;
    }

    private static UnitTable LoadUnitTable()
    {
        try
        {
            if (!File.Exists(UnitTableJsonPath))
            {
                Debug.LogError($"[UnitRigidbody2D] Unit table not found: {UnitTableJsonPath}");
                return null;
            }
            string json = File.ReadAllText(UnitTableJsonPath);
            return JsonUtility.FromJson<UnitTable>(json);
        }
        catch (Exception e)
        {
            Debug.LogError("[UnitRigidbody2D] Failed to parse unit table:\n" + e);
            return null;
        }
    }

    private static string ResolvePrefabPath(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        string normalized = key.Replace("\\", "/");
        if (normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
        {
            if (!normalized.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                normalized += ".prefab";
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(normalized) != null)
            {
                return normalized;
            }
        }

        string candidate = AddressablesContentRoot + normalized + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(candidate) != null)
        {
            return candidate;
        }

        candidate = "Assets/Resources/" + normalized + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(candidate) != null)
        {
            return candidate;
        }

        string fileName = Path.GetFileName(normalized);
        string fileBase = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrEmpty(fileBase))
        {
            return null;
        }

        string[] guids = AssetDatabase.FindAssets($"{fileBase} t:Prefab");
        if (guids != null && guids.Length > 0)
        {
            string expectedSuffix = normalized.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)
                ? normalized
                : normalized + ".prefab";
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]).Replace("\\", "/");
                if (path.EndsWith(expectedSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    return path;
                }
            }
        }

        return null;
    }
}

