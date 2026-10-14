#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// 将 Resources/GUI/Icon 下的散图与图集迁移到 AddressablesContent，并保持 Address key 与配置表 icon 路径一致。
/// 菜单：Tools/NumberBattle/GUI/Icon 迁移到 Addressables
/// </summary>
public sealed class IconAddressablesMigratorWindow : EditorWindow
{
    private const string MenuPath = "Tools/NumberBattle/GUI/Icon 迁移到 Addressables";

    private const string GroupName = "Icon_UI";
    private const string CdnAllLabel = "cdn_all";
    private const string IconUiLabel = "Icon_UI";

    private string resourcesRootFolder = "Assets/Resources";
    private string sourceIconFolder = "Assets/Resources/GUI/Icon";
    private string targetIconFolder = "Assets/AddressablesContent/GUI/Icon";
    private bool scanTargetFolderToo = true;
    private bool moveOutOfResources = true;
    private bool addCdnAllLabel = true;
    private bool addIconUiLabel = true;

    private string groupName = GroupName;

    private string runtimeKeysOutputPath = "Assets/Src/Game/Com/UI/IconAddressables.cs";

    private readonly string[] refJsonPaths =
    {
        "Assets/Resources/Ref/tb_item_ref.json",
        "Assets/Resources/Ref/tb_skill_ref.json",
        "Assets/Resources/Ref/tb_unit_ref.json",
        "Assets/Resources/Ref/tb_card_ref.json",
        "Assets/Resources/Ref/tb_level_ref.json",
    };

    private Vector2 scroll;
    private string lastReport = string.Empty;

    [MenuItem(MenuPath, priority = 2210)]
    public static void Open()
    {
        var win = GetWindow<IconAddressablesMigratorWindow>("Icon 迁移(Addressables)");
        win.minSize = new Vector2(820, 560);
        win.Show();
    }

    private void OnGUI()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("GUI/Icon 图片迁移到 Addressables", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Address key = 原 Resources 相对路径（无扩展名），例如 GUI/Icon/Com/Gold，与配置表字段一致。\n" +
                "迁移后请执行「生成运行时 IconAddressables.cs」并重新构建 Addressables。",
                MessageType.Info);
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("路径", EditorStyles.boldLabel);
            resourcesRootFolder = EditorGUILayout.TextField("Resources 根（计算 Address）", resourcesRootFolder);
            sourceIconFolder = EditorGUILayout.TextField("源目录（Resources）", sourceIconFolder);
            targetIconFolder = EditorGUILayout.TextField("目标目录（AddressablesContent）", targetIconFolder);
            scanTargetFolderToo = EditorGUILayout.ToggleLeft("同时扫描目标目录（迁移后再次运行）", scanTargetFolderToo);
            moveOutOfResources = EditorGUILayout.ToggleLeft("从 Resources 移出到 AddressablesContent", moveOutOfResources);
            runtimeKeysOutputPath = EditorGUILayout.TextField("IconAddressables.cs 输出路径", runtimeKeysOutputPath);
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Addressables", EditorStyles.boldLabel);
            groupName = EditorGUILayout.TextField("Group", groupName);
            addCdnAllLabel = EditorGUILayout.ToggleLeft("打标签 cdn_all（全量预下载）", addCdnAllLabel);
            addIconUiLabel = EditorGUILayout.ToggleLeft("打标签 Icon_UI（细分）", addIconUiLabel);
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("执行", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("校验配置表 icon 路径", GUILayout.Width(180)))
                {
                    lastReport = ValidateRefJsonIcons();
                }
                if (GUILayout.Button("预览将处理的资源", GUILayout.Width(160)))
                {
                    lastReport = PreviewKeys();
                }
                if (GUILayout.Button("开始迁移/注册 Addressables", GUILayout.Width(220), GUILayout.Height(28)))
                {
                    RunMigrate();
                }
                if (GUILayout.Button("生成运行时 IconAddressables.cs", GUILayout.Width(220), GUILayout.Height(28)))
                {
                    GenerateRuntimeIconAddressablesCs();
                }
                GUILayout.FlexibleSpace();
            }
        }

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("报告", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.Height(240));
            EditorGUILayout.TextArea(lastReport ?? string.Empty, GUILayout.ExpandHeight(true));
            EditorGUILayout.EndScrollView();
        }
    }

    private string PreviewKeys()
    {
        var map = CollectKeyToAssetPath();
        var sb = new StringBuilder();
        sb.AppendLine($"count={map.Count}");
        foreach (var kv in map.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase).Take(400))
        {
            sb.AppendLine($"{kv.Key} <= {kv.Value}");
        }
        if (map.Count > 400) sb.AppendLine("...");
        return sb.ToString();
    }

    private string ValidateRefJsonIcons()
    {
        var map = CollectKeyToAssetPath();
        var refKeys = ReadIconLikeKeysFromRefJsons();
        var sb = new StringBuilder();
        sb.AppendLine($"资源 key 数={map.Count}, 配置表引用数={refKeys.Count}");
        var missing = refKeys.Where(k => !map.ContainsKey(k)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(s => s).ToList();
        if (missing.Count > 0)
        {
            sb.AppendLine($"[WARN] 配置表中有但当前资源未解析到：{missing.Count}");
            foreach (var m in missing.Take(50))
                sb.AppendLine("  - " + m);
            if (missing.Count > 50) sb.AppendLine("  ...");
        }
        else
        {
            sb.AppendLine("[OK] 配置表引用的 icon/unlockIcon 均在当前扫描结果中。");
        }
        return sb.ToString();
    }

    private HashSet<string> ReadIconLikeKeysFromRefJsons()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rx = new Regex("\"(?:icon|unlockIcon)\"\\s*:\\s*\"(?<v>[^\"]+)\"", RegexOptions.IgnoreCase);
        foreach (var rel in refJsonPaths)
        {
            var p = rel.Replace("\\", "/");
            if (!File.Exists(p)) continue;
            var text = File.ReadAllText(p);
            foreach (Match m in rx.Matches(text))
            {
                var v = m.Groups["v"]?.Value?.Trim();
                if (string.IsNullOrEmpty(v)) continue;
                set.Add(v);
            }
        }
        return set;
    }

    private Dictionary<string, string> CollectKeyToAssetPath()
    {
        var keyToPath = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void ScanFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder)) return;
            var guids = AssetDatabase.FindAssets(string.Empty, new[] { folder });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                var ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".spriteatlas" && ext != ".spriteatlasv2")
                    continue;
                var key = MakeAddressFromResourcesPath(path, resourcesRootFolder);
                if (string.IsNullOrEmpty(key)) continue;
                if (!keyToPath.ContainsKey(key))
                    keyToPath[key] = path;
            }
        }

        ScanFolder(sourceIconFolder);
        if (scanTargetFolderToo)
            ScanFolder(targetIconFolder);
        return keyToPath;
    }

    private void RunMigrate()
    {
        lastReport = string.Empty;
        try
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null)
                throw new Exception("未找到 AddressableAssetSettings。");

            EnsureFolder(targetIconFolder);
            var group = EnsureGroup(settings, groupName);
            if (addCdnAllLabel) EnsureLabel(settings, CdnAllLabel);
            if (addIconUiLabel) EnsureLabel(settings, IconUiLabel);

            var keyToAssetPath = CollectKeyToAssetPath();
            if (keyToAssetPath.Count == 0)
                throw new Exception("未扫描到任何 png/jpg/图集资源。请检查源/目标目录。");

            int moved = 0, marked = 0, failed = 0;
            var report = new List<string>
            {
                $"assets={keyToAssetPath.Count}",
                $"moveOutOfResources={moveOutOfResources}",
                $"group={groupName}",
                "",
            };

            AssetDatabase.StartAssetEditing();
            int idx = 0;
            foreach (var kv in keyToAssetPath.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
            {
                idx++;
                var key = kv.Key;
                var assetPath = kv.Value.Replace("\\", "/");
                if (EditorUtility.DisplayCancelableProgressBar("Icon 迁移", $"{idx}/{keyToAssetPath.Count}\n{key}", idx / (float)keyToAssetPath.Count))
                    throw new Exception("用户取消。");

                if (string.IsNullOrEmpty(assetPath) || !File.Exists(Path.GetFullPath(assetPath)))
                {
                    failed++;
                    report.Add($"[FAIL] key={key} path missing");
                    continue;
                }

                var guid = SafeAssetPathToGuid(assetPath);
                if (string.IsNullOrEmpty(guid))
                {
                    failed++;
                    report.Add($"[FAIL] no guid: {assetPath}");
                    continue;
                }

                var finalPath = assetPath;
                var resNorm = resourcesRootFolder.TrimEnd('/').Replace("\\", "/");
                if (moveOutOfResources && finalPath.StartsWith(resNorm + "/", StringComparison.OrdinalIgnoreCase))
                {
                    var relUnderRes = finalPath.Substring((resNorm + "/").Length);
                    if (relUnderRes.StartsWith("GUI/Icon/", StringComparison.OrdinalIgnoreCase))
                    {
                        var tail = relUnderRes.Substring("GUI/Icon/".Length);
                        var dst = $"{targetIconFolder.TrimEnd('/')}/{tail}";
                        var dstDir = Path.GetDirectoryName(dst)?.Replace("\\", "/");
                        if (!string.IsNullOrEmpty(dstDir))
                            EnsureFolder(dstDir);
                        if (!string.Equals(finalPath, dst, StringComparison.OrdinalIgnoreCase))
                        {
                            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(dst) == null)
                            {
                                var err = AssetDatabase.MoveAsset(finalPath, dst);
                                if (!string.IsNullOrEmpty(err))
                                {
                                    failed++;
                                    report.Add($"[FAIL] MoveAsset {finalPath} -> {dst}: {err}");
                                    continue;
                                }
                                moved++;
                            }
                            finalPath = dst;
                            guid = SafeAssetPathToGuid(finalPath);
                            if (string.IsNullOrEmpty(guid))
                            {
                                failed++;
                                report.Add($"[FAIL] guid after move: {finalPath}");
                                continue;
                            }
                        }
                    }
                }

                var entry = settings.CreateOrMoveEntry(guid, group);
                entry.address = key;
                if (addCdnAllLabel) entry.SetLabel(CdnAllLabel, true, true);
                if (addIconUiLabel) entry.SetLabel(IconUiLabel, true, true);
                marked++;
                report.Add($"[OK] {key} <= {finalPath}");
            }

            AssetDatabase.StopAssetEditing();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            report.Add("");
            report.Add($"Done. moved={moved}, marked={marked}, failed={failed}");
            lastReport = string.Join("\n", report);
            EditorUtility.DisplayDialog("Icon 迁移", $"完成。\nmoved={moved}\nmarked={marked}\nfailed={failed}", "OK");
        }
        catch (Exception ex)
        {
            lastReport = (lastReport ?? "") + "\n\n" + ex;
            EditorUtility.DisplayDialog("Icon 迁移 - 失败", ex.Message, "OK");
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }
    }

    private void GenerateRuntimeIconAddressablesCs()
    {
        try
        {
            var map = CollectKeyToAssetPath();
            if (map.Count == 0)
            {
                EditorUtility.DisplayDialog("IconAddressables", "未扫描到资源。请先迁移或检查目录。", "OK");
                return;
            }

            var keys = map.Keys.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("/// <summary>");
            sb.AppendLine("/// GUI/Icon 资源的 Addressables key（与配置表 icon 字段、Resources 相对路径一致）。");
            sb.AppendLine("/// 由 IconAddressablesMigratorWindow 生成，请勿手改列表；用菜单重新生成。");
            sb.AppendLine("/// </summary>");
            sb.AppendLine("public static class IconAddressables");
            sb.AppendLine("{");
            sb.AppendLine("    public const string IconAtlasKey = \"GUI/Icon/Icon_Atlas\";");
            sb.AppendLine();
            sb.AppendLine("    public static readonly string[] AllKeys = new string[]");
            sb.AppendLine("    {");
            foreach (var k in keys)
            {
                var esc = k.Replace("\\", "\\\\").Replace("\"", "\\\"");
                sb.AppendLine($"        \"{esc}\",");
            }
            sb.AppendLine("    };");
            sb.AppendLine("}");

            var outPath = (runtimeKeysOutputPath ?? string.Empty).Trim().Replace("\\", "/");
            if (string.IsNullOrEmpty(outPath) || !outPath.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("IconAddressables", "输出路径必须以 Assets/ 开头。", "OK");
                return;
            }

            var dir = Path.GetDirectoryName(outPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(dir))
                EnsureFolder(dir);
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            lastReport = $"已生成: {outPath}\nkeys={keys.Count}";
            EditorUtility.DisplayDialog("IconAddressables", $"已写入 {keys.Count} 个 key。\n{outPath}", "OK");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorUtility.DisplayDialog("IconAddressables", "生成失败，见 Console。", "OK");
        }
    }

    private static string MakeAddressFromResourcesPath(string assetPath, string resourcesRoot)
    {
        if (string.IsNullOrEmpty(assetPath)) return string.Empty;
        assetPath = assetPath.Replace("\\", "/");
        resourcesRoot = (resourcesRoot ?? "Assets/Resources").Replace("\\", "/").TrimEnd('/');
        var marker = resourcesRoot + "/";
        if (!assetPath.StartsWith(marker, StringComparison.OrdinalIgnoreCase))
        {
            // 已在 AddressablesContent：按 GUI/Icon 子路径推 key
            var idx = assetPath.IndexOf("/GUI/Icon/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var tail = assetPath.Substring(idx + 1); // GUI/Icon/...
                return Path.ChangeExtension(tail, null)?.Replace("\\", "/") ?? string.Empty;
            }
            return string.Empty;
        }

        var rel = assetPath.Substring(marker.Length);
        if (string.IsNullOrEmpty(rel)) return string.Empty;
        var noExt = Path.ChangeExtension(rel, null);
        return (noExt ?? string.Empty).Replace("\\", "/");
    }

    private static string SafeAssetPathToGuid(string assetPath)
    {
        if (string.IsNullOrEmpty(assetPath)) return string.Empty;
        assetPath = assetPath.Replace("\\", "/");
        var guid = AssetDatabase.AssetPathToGUID(assetPath);
        return string.IsNullOrEmpty(guid) ? string.Empty : guid;
    }

    private static void EnsureFolder(string assetFolder)
    {
        if (string.IsNullOrEmpty(assetFolder)) return;
        assetFolder = assetFolder.Replace("\\", "/").TrimEnd('/');
        if (AssetDatabase.IsValidFolder(assetFolder)) return;
        var parent = Path.GetDirectoryName(assetFolder)?.Replace("\\", "/");
        var name = Path.GetFileName(assetFolder);
        if (string.IsNullOrEmpty(parent)) return;
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(assetFolder))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static AddressableAssetGroup EnsureGroup(AddressableAssetSettings settings, string name)
    {
        var g = settings.FindGroup(name);
        if (g != null) return g;
        return settings.CreateGroup(name, false, false, false, null,
            typeof(BundledAssetGroupSchema),
            typeof(ContentUpdateGroupSchema));
    }

    private static void EnsureLabel(AddressableAssetSettings settings, string label)
    {
        if (string.IsNullOrEmpty(label)) return;
        var labels = settings.GetLabels();
        for (int i = 0; i < labels.Count; i++)
        {
            if (string.Equals(labels[i], label, StringComparison.OrdinalIgnoreCase))
                return;
        }
        settings.AddLabel(label);
    }
}
#endif
