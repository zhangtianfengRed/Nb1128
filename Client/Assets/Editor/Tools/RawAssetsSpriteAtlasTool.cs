using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// SpriteAtlas tools for RawAssets:
/// - Auto create/update atlases by folders
/// - Analyze prefab dependencies to find cross-used RawAssets
/// </summary>
public class RawAssetsSpriteAtlasTool : EditorWindow
{
    private const string DefaultRawAssetsRoot = "Assets/RawAssets";
    private const string DefaultPrefabRoot = "Assets/AddressablesContent/Prefab";
    private const string MenuPath = "Tools/Atlas/RawAssets SpriteAtlas Tool";

    [SerializeField] private DefaultAsset rawAssetsRoot;
    [SerializeField] private bool onlyFirstLevel = true;
    [SerializeField] private string atlasSuffix = "_Atlas";
    [SerializeField] private bool includeInBuild = true;
    [SerializeField] private bool enableTightPacking = true;
    [SerializeField] private bool enableRotation = false;
    [SerializeField] private int padding = 2;
    [SerializeField] private bool forceSpriteImporter = false;

    [SerializeField] private DefaultAsset prefabRoot;
    [SerializeField] private int prefabGroupDepth = 2;
    [SerializeField] private int minSharedGroups = 2;
    [SerializeField] private bool writeReportToFile = true;

    [MenuItem(MenuPath)]
    public static void Open()
    {
        var win = GetWindow<RawAssetsSpriteAtlasTool>();
        win.titleContent = new GUIContent("RawAssets Atlas");
        win.minSize = new Vector2(640, 520);
        win.Show();
    }

    private void OnEnable()
    {
        if (rawAssetsRoot == null)
            rawAssetsRoot = AssetDatabase.LoadAssetAtPath<DefaultAsset>(DefaultRawAssetsRoot);
        if (prefabRoot == null)
            prefabRoot = AssetDatabase.LoadAssetAtPath<DefaultAsset>(DefaultPrefabRoot);
    }

    private void OnGUI()
    {
        DrawAutoAtlasSection();
        EditorGUILayout.Space(8);
        DrawAnalysisSection();
    }

    private void DrawAutoAtlasSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Auto Atlas for RawAssets", EditorStyles.boldLabel);
            rawAssetsRoot = (DefaultAsset)EditorGUILayout.ObjectField("RawAssets Root", rawAssetsRoot, typeof(DefaultAsset), false);
            onlyFirstLevel = EditorGUILayout.ToggleLeft("Only First-Level Subfolders", onlyFirstLevel);
            atlasSuffix = EditorGUILayout.TextField("Atlas Name Suffix", atlasSuffix ?? "_Atlas");

            includeInBuild = EditorGUILayout.ToggleLeft("Include In Build", includeInBuild);
            enableTightPacking = EditorGUILayout.ToggleLeft("Enable Tight Packing", enableTightPacking);
            enableRotation = EditorGUILayout.ToggleLeft("Enable Rotation", enableRotation);
            padding = EditorGUILayout.IntField("Padding", padding);
            if (padding < 0) padding = 0;

            forceSpriteImporter = EditorGUILayout.ToggleLeft("Force TextureImporter to Sprite (PNG/JPG only)", forceSpriteImporter);

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Generate/Update Atlases", GUILayout.Width(200), GUILayout.Height(28)))
                {
                    GenerateAtlases();
                }
            }
        }
    }

    private void DrawAnalysisSection()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Analyze Prefab Dependencies", EditorStyles.boldLabel);
            prefabRoot = (DefaultAsset)EditorGUILayout.ObjectField("Prefab Root", prefabRoot, typeof(DefaultAsset), false);
            rawAssetsRoot = (DefaultAsset)EditorGUILayout.ObjectField("RawAssets Root", rawAssetsRoot, typeof(DefaultAsset), false);
            prefabGroupDepth = EditorGUILayout.IntField("Prefab Group Depth", prefabGroupDepth);
            if (prefabGroupDepth < 1) prefabGroupDepth = 1;
            minSharedGroups = EditorGUILayout.IntField("Min Shared Groups", minSharedGroups);
            if (minSharedGroups < 2) minSharedGroups = 2;
            writeReportToFile = EditorGUILayout.ToggleLeft("Write Report to File", writeReportToFile);

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Run Analysis", GUILayout.Width(200), GUILayout.Height(28)))
                {
                    RunAnalysis();
                }
            }
        }
    }

    private void GenerateAtlases()
    {
        string rootPath = GetFolderPath(rawAssetsRoot, DefaultRawAssetsRoot);
        if (!AssetDatabase.IsValidFolder(rootPath))
        {
            EditorUtility.DisplayDialog("RawAssets Atlas", $"Invalid RawAssets root: {rootPath}", "OK");
            return;
        }

        var folders = CollectTargetFolders(rootPath, onlyFirstLevel);
        if (folders.Count == 0)
        {
            Debug.LogWarning($"[RawAssetsAtlas] No target folders found under {rootPath}");
            return;
        }

        int created = 0;
        int updated = 0;
        int skipped = 0;
        int forcedSprites = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < folders.Count; i++)
            {
                string folder = folders[i];
                EditorUtility.DisplayProgressBar(
                    "RawAssets Atlas",
                    $"[{i + 1}/{folders.Count}] {folder}",
                    (i + 1) / (float)folders.Count);

                if (!FolderHasTextures(folder))
                {
                    skipped++;
                    continue;
                }

                string folderName = Path.GetFileName(folder.TrimEnd('/', '\\'));
                string atlasName = string.IsNullOrEmpty(folderName) ? "RawAssets" : folderName;
                string atlasPath = $"{folder}/{atlasName}{atlasSuffix}.spriteatlasv2";

                bool createdAtlas;
                bool modified = CreateOrUpdateAtlas(folder, atlasPath, out createdAtlas);
                if (createdAtlas) created++;
                else if (modified) updated++;

                if (forceSpriteImporter)
                {
                    forcedSprites += ForceTextureImportAsSprite(folder);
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

        Debug.Log($"[RawAssetsAtlas] Done. Folders={folders.Count}, Created={created}, Updated={updated}, Skipped={skipped}, ForcedSprites={forcedSprites}");
    }

    private bool CreateOrUpdateAtlas(string folderPath, string atlasPath, out bool created)
    {
        created = false;
        bool modified = false;

        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
        if (atlas == null)
        {
            atlas = new SpriteAtlas();
            ApplyAtlasSettings(atlas);
            AssetDatabase.CreateAsset(atlas, atlasPath);
            created = true;
        }
        else
        {
            ApplyAtlasSettings(atlas);
        }

        var folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folderPath);
        if (folderAsset == null)
        {
            return created;
        }

        var packables = SpriteAtlasExtensions.GetPackables(atlas);
        if (packables == null || Array.IndexOf(packables, folderAsset) < 0)
        {
            SpriteAtlasExtensions.Add(atlas, new UnityEngine.Object[] { folderAsset });
            modified = true;
        }

        if (created || modified)
        {
            EditorUtility.SetDirty(atlas);
        }

        return created || modified;
    }

    private void ApplyAtlasSettings(SpriteAtlas atlas)
    {
        if (atlas == null) return;

        var packing = atlas.GetPackingSettings();
        packing.enableTightPacking = enableTightPacking;
        packing.enableRotation = enableRotation;
        packing.padding = padding;
        atlas.SetPackingSettings(packing);

        atlas.SetIncludeInBuild(includeInBuild);
    }

    private static List<string> CollectTargetFolders(string rootPath, bool onlyFirstLevel)
    {
        var folders = new List<string>();
        if (onlyFirstLevel)
        {
            var subs = AssetDatabase.GetSubFolders(rootPath);
            if (subs != null && subs.Length > 0)
            {
                folders.AddRange(subs);
            }
        }
        else
        {
            CollectFoldersRecursive(rootPath, folders);
            folders.Remove(rootPath);
        }
        return folders;
    }

    private static void CollectFoldersRecursive(string root, List<string> result)
    {
        var subs = AssetDatabase.GetSubFolders(root);
        if (subs == null || subs.Length == 0)
        {
            result.Add(root);
            return;
        }

        for (int i = 0; i < subs.Length; i++)
        {
            CollectFoldersRecursive(subs[i], result);
        }
    }

    private static bool FolderHasTextures(string folderPath)
    {
        var sprites = AssetDatabase.FindAssets("t:Sprite", new[] { folderPath });
        if (sprites != null && sprites.Length > 0) return true;
        var textures = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
        return textures != null && textures.Length > 0;
    }

    private static int ForceTextureImportAsSprite(string folderPath)
    {
        int changed = 0;
        var texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { folderPath });
        if (texGuids == null || texGuids.Length == 0) return 0;

        for (int i = 0; i < texGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.SaveAndReimport();
                changed++;
            }
        }
        return changed;
    }

    private void RunAnalysis()
    {
        string prefabRootPath = GetFolderPath(prefabRoot, DefaultPrefabRoot);
        string rawRootPath = GetFolderPath(rawAssetsRoot, DefaultRawAssetsRoot);

        if (!AssetDatabase.IsValidFolder(prefabRootPath))
        {
            EditorUtility.DisplayDialog("RawAssets Analysis", $"Invalid prefab root: {prefabRootPath}", "OK");
            return;
        }
        if (!AssetDatabase.IsValidFolder(rawRootPath))
        {
            EditorUtility.DisplayDialog("RawAssets Analysis", $"Invalid RawAssets root: {rawRootPath}", "OK");
            return;
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { prefabRootPath });
        if (prefabGuids == null || prefabGuids.Length == 0)
        {
            Debug.LogWarning($"[RawAssetsAnalysis] No prefabs found under {prefabRootPath}");
            return;
        }

        var assetToGroups = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);
        var folderToGroups = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            EditorUtility.DisplayProgressBar(
                "RawAssets Analysis",
                $"[{i + 1}/{prefabGuids.Length}] {prefabPath}",
                (i + 1) / (float)prefabGuids.Length);

            string group = GetPrefabGroup(prefabPath, prefabRootPath, prefabGroupDepth);
            string[] deps = AssetDatabase.GetDependencies(prefabPath, true);
            for (int d = 0; d < deps.Length; d++)
            {
                string dep = deps[d].Replace("\\", "/");
                if (!dep.StartsWith(rawRootPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!assetToGroups.TryGetValue(dep, out var set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    assetToGroups[dep] = set;
                }
                set.Add(group);

                string folderKey = GetRawFolderKey(dep, rawRootPath);
                if (!folderToGroups.TryGetValue(folderKey, out var fset))
                {
                    fset = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    folderToGroups[folderKey] = fset;
                }
                fset.Add(group);
            }
        }
        EditorUtility.ClearProgressBar();

        var crossAssets = new List<string>();
        foreach (var kv in assetToGroups)
        {
            if (kv.Value != null && kv.Value.Count >= minSharedGroups)
            {
                crossAssets.Add(kv.Key);
            }
        }

        var sb = new StringBuilder(4096);
        sb.AppendLine("[RawAssetsAnalysis] Summary");
        sb.AppendLine($"PrefabRoot: {prefabRootPath}");
        sb.AppendLine($"RawAssetsRoot: {rawRootPath}");
        sb.AppendLine($"Prefabs: {prefabGuids.Length}");
        sb.AppendLine($"RawAssets Used: {assetToGroups.Count}");
        sb.AppendLine($"Cross Assets (>= {minSharedGroups} groups): {crossAssets.Count}");
        sb.AppendLine();

        sb.AppendLine("[Cross Assets]");
        for (int i = 0; i < crossAssets.Count; i++)
        {
            string asset = crossAssets[i];
            var groups = assetToGroups[asset];
            sb.AppendLine($"{asset} | Groups: {string.Join(", ", groups)}");
        }
        sb.AppendLine();

        sb.AppendLine("[RawAssets Folder Usage]");
        foreach (var kv in folderToGroups)
        {
            sb.AppendLine($"{kv.Key} | Groups: {string.Join(", ", kv.Value)}");
        }

        Debug.Log(sb.ToString());

        if (writeReportToFile)
        {
            string reportDir = "Assets/Editor/Reports";
            if (!AssetDatabase.IsValidFolder(reportDir))
            {
                AssetDatabase.CreateFolder("Assets/Editor", "Reports");
            }

            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string reportPath = $"{reportDir}/RawAssetsAtlasAnalysis_{ts}.txt";
            File.WriteAllText(reportPath, sb.ToString());
            AssetDatabase.Refresh();
            Debug.Log($"[RawAssetsAnalysis] Report saved: {reportPath}");
        }
    }

    private static string GetPrefabGroup(string prefabPath, string rootPath, int depth)
    {
        if (string.IsNullOrEmpty(prefabPath) || string.IsNullOrEmpty(rootPath))
            return "(Unknown)";

        string normalizedRoot = rootPath.Replace("\\", "/").TrimEnd('/');
        string normalizedPath = prefabPath.Replace("\\", "/");

        if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            return "(OutsideRoot)";

        string relative = normalizedPath.Substring(normalizedRoot.Length).TrimStart('/');
        if (string.IsNullOrEmpty(relative))
            return "(Root)";

        string[] parts = relative.Split('/');
        if (parts.Length <= 1)
            return "(Root)";

        int dirCount = parts.Length - 1;
        int take = Mathf.Clamp(depth, 1, dirCount);
        return string.Join("/", parts, 0, take);
    }

    private static string GetRawFolderKey(string assetPath, string rawRoot)
    {
        string normalizedRoot = rawRoot.Replace("\\", "/").TrimEnd('/');
        string normalizedPath = assetPath.Replace("\\", "/");
        if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            return "(OutsideRoot)";

        string relative = normalizedPath.Substring(normalizedRoot.Length).TrimStart('/');
        if (string.IsNullOrEmpty(relative))
            return "(Root)";

        string[] parts = relative.Split('/');
        return parts.Length > 1 ? parts[0] : "(Root)";
    }

    private static string GetFolderPath(DefaultAsset folder, string fallback)
    {
        if (folder == null) return fallback;
        string path = AssetDatabase.GetAssetPath(folder);
        return string.IsNullOrEmpty(path) ? fallback : path;
    }
}

