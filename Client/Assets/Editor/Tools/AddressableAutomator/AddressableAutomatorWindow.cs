using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.AnalyzeRules;
using UnityEditor.AddressableAssets.Build.Layout;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace AddressableAutomator
{
    /// <summary>
    /// Addressable Automator Toolset (Odin UI).
    /// Dependencies: com.unity.addressables, Sirenix.OdinInspector.
    /// </summary>
    public class AddressableAutomatorWindow : OdinEditorWindow
    {
        private const string DuplicateAssetIsolationGroupName = "Duplicate Asset Isolation";

        [MenuItem("Tools/Addressables/Addressable Automator")]
        public static void Open()
        {
            var w = GetWindow<AddressableAutomatorWindow>();
            w.titleContent = new GUIContent("Addressable Automator");
            w.minSize = new Vector2(920, 640);
            w.Show();
            w.EnsureSettings();
        }

        [Title("Settings")]
        [InfoBox("Address/Group Format Tokens: {relPath}, {relPathExt}, {relDir}, {fileName}, {ext}, {folderName}, {assetPath}, {assetPathExt}, {guid}, {type}. " +
                 "Transform: {lower:token} / {upper:token}. Example: Test/{relPath}/{fileName}.{ext}. " +
                 "Group name cannot include '/' or '\\\\' (Addressables will replace with '-').")]
        [InlineEditor(InlineEditorModes.FullEditor)]
        public AddressableAutomatorSettings Settings;

        [Title("Auto-Importer Actions")]
        [Button(ButtonSizes.Large)]
        public void ApplyAllRules()
        {
            if (!EnsureSettings()) return;
            int changed = AddressableAutoImporter.ApplyAllRules(Settings);
            Debug.Log($"[AddressableAutomator] ApplyAllRules done. Changed={changed}");
        }

        [ShowInInspector]
        [LabelText("Preview Include Unchanged (Importer)")]
        public bool AutoImporterPreviewIncludeUnchanged = false;

        [Button(ButtonSizes.Medium)]
        public void PreviewAllImporterRules()
        {
            if (!EnsureSettings()) return;
            AutoImporterPreview = AddressableAutoImporter.PreviewAllRules(Settings, AutoImporterPreviewIncludeUnchanged);
            Debug.Log($"[AddressableAutomator] PreviewAllImporterRules done. Rows={AutoImporterPreview.Count}");
        }

        [ShowInInspector]
        [ValueDropdown(nameof(GetRuleOptions))]
        [LabelText("Selected Rule")]
        public int SelectedRuleIndex = -1;

        [Button(ButtonSizes.Medium)]
        public void ApplySelectedRule()
        {
            if (!EnsureSettings()) return;
            if (Settings.autoImportRules == null || Settings.autoImportRules.Count == 0) return;
            int idx = Mathf.Clamp(SelectedRuleIndex, 0, Settings.autoImportRules.Count - 1);
            var rule = Settings.autoImportRules[idx];
            int changed = AddressableAutoImporter.ApplyRule(Settings, rule);
            Debug.Log($"[AddressableAutomator] ApplySelectedRule done. Index={idx}, Changed={changed}");
        }

        [Button(ButtonSizes.Medium)]
        public void PreviewSelectedImporterRule()
        {
            if (!EnsureSettings()) return;
            if (Settings.autoImportRules == null || Settings.autoImportRules.Count == 0) return;
            int idx = Mathf.Clamp(SelectedRuleIndex, 0, Settings.autoImportRules.Count - 1);
            var rule = Settings.autoImportRules[idx];
            AutoImporterPreview = AddressableAutoImporter.PreviewRule(Settings, rule, AutoImporterPreviewIncludeUnchanged);
            Debug.Log($"[AddressableAutomator] PreviewSelectedImporterRule done. Index={idx}, Rows={AutoImporterPreview.Count}");
        }

        [Button(ButtonSizes.Medium)]
        public void SaveImporterPreviewReport()
        {
            SaveAutoImportReport("AutoImporterPreview", AutoImporterPreview);
        }

        [Title("Auto-Label Actions")]
        [Button(ButtonSizes.Large)]
        public void ApplyAllLabelRules()
        {
            if (!EnsureSettings()) return;
            int changed = AddressableAutoLabeler.ApplyAllLabelRules(Settings);
            Debug.Log($"[AddressableAutomator] ApplyAllLabelRules done. Changed={changed}");
        }

        [ShowInInspector]
        [LabelText("Preview Include Unchanged (Labeler)")]
        public bool AutoLabelPreviewIncludeUnchanged = false;

        [Button(ButtonSizes.Medium)]
        public void PreviewAllLabelRules()
        {
            if (!EnsureSettings()) return;
            AutoLabelPreview = AddressableAutoLabeler.PreviewAllLabelRules(Settings, AutoLabelPreviewIncludeUnchanged);
            Debug.Log($"[AddressableAutomator] PreviewAllLabelRules done. Rows={AutoLabelPreview.Count}");
        }

        [ShowInInspector]
        [ValueDropdown(nameof(GetLabelRuleOptions))]
        [LabelText("Selected Label Rule")]
        public int SelectedLabelRuleIndex = -1;

        [Button(ButtonSizes.Medium)]
        public void ApplySelectedLabelRule()
        {
            if (!EnsureSettings()) return;
            if (Settings.autoLabelRules == null || Settings.autoLabelRules.Count == 0) return;
            int idx = Mathf.Clamp(SelectedLabelRuleIndex, 0, Settings.autoLabelRules.Count - 1);
            var rule = Settings.autoLabelRules[idx];
            int changed = AddressableAutoLabeler.ApplyLabelRule(Settings, rule);
            Debug.Log($"[AddressableAutomator] ApplySelectedLabelRule done. Index={idx}, Changed={changed}");
        }

        [Button(ButtonSizes.Medium)]
        public void PreviewSelectedLabelRule()
        {
            if (!EnsureSettings()) return;
            if (Settings.autoLabelRules == null || Settings.autoLabelRules.Count == 0) return;
            int idx = Mathf.Clamp(SelectedLabelRuleIndex, 0, Settings.autoLabelRules.Count - 1);
            var rule = Settings.autoLabelRules[idx];
            AutoLabelPreview = AddressableAutoLabeler.PreviewLabelRule(Settings, rule, AutoLabelPreviewIncludeUnchanged);
            Debug.Log($"[AddressableAutomator] PreviewSelectedLabelRule done. Index={idx}, Rows={AutoLabelPreview.Count}");
        }

        [Button(ButtonSizes.Medium)]
        public void SaveLabelPreviewReport()
        {
            SaveAutoLabelReport("AutoLabelPreview", AutoLabelPreview);
        }

        [ShowInInspector, TableList(AlwaysExpanded = true)]
        [LabelText("Auto-Importer Preview")]
        public List<AutoImportPreviewItem> AutoImporterPreview = new List<AutoImportPreviewItem>();

        [ShowInInspector, TableList(AlwaysExpanded = true)]
        [LabelText("Auto-Label Preview")]
        public List<AutoLabelPreviewItem> AutoLabelPreview = new List<AutoLabelPreviewItem>();

        [Title("Group Configuring")]
        [Button(ButtonSizes.Large)]
        public void ApplyGroupConfigs()
        {
            if (!EnsureSettings()) return;

            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null)
            {
                Debug.LogWarning("[AddressableAutomator] AddressableAssetSettings not found.");
                return;
            }

            int groupsTouched = 0;
            foreach (var cfg in Settings.groupConfigs)
            {
                if (cfg == null || !cfg.enabled) continue;
                foreach (var g in addrSettings.groups)
                {
                    if (g == null) continue;
                    if (!MatchGroup(cfg, g.Name)) continue;

                    var schema = g.GetSchema<BundledAssetGroupSchema>();
                    if (schema == null) continue;

                    if (cfg.applyCompression)
                        schema.Compression = cfg.compression;
                    if (cfg.applyBundleMode)
                        schema.BundleMode = cfg.bundleMode;
                    if (cfg.applyRetryCount)
                        schema.RetryCount = Mathf.Max(0, cfg.retryCount);
                    if (cfg.applyTimeout)
                        schema.Timeout = Mathf.Max(0, cfg.timeoutSeconds);

                    groupsTouched++;
                    EditorUtility.SetDirty(schema);
                }
            }

            if (groupsTouched > 0)
            {
                EditorUtility.SetDirty(addrSettings);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[AddressableAutomator] ApplyGroupConfigs done. Groups touched={groupsTouched}");
        }

        [Title("Fix Duplicate Dependencies")]
        [Button(ButtonSizes.Large)]
        public void FixDuplicateBundleDependencies()
        {
            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null)
            {
                Debug.LogWarning("[AddressableAutomator] AddressableAssetSettings not found.");
                return;
            }

            if (!EditorUtility.DisplayDialog(
                    "Addressables",
                    "将执行 Analyze: Check Duplicate Bundle Dependencies 的 Fix。\n\n" +
                    "它会创建一个新组并搬运部分隐式依赖以消除重复打包。\n" +
                    "如果项目有“同一 FBX 不同组引用不同子对象”的情况，Fix 可能并不合适。\n\n" +
                    "是否继续？",
                    "Continue",
                    "Cancel"))
            {
                return;
            }

            RemovePreviousDuplicateIsolationGroup(addrSettings);

            EditorUtility.DisplayProgressBar("Addressables", "Analyze: Checking duplicate bundle dependencies...", 0.05f);
            var rule = new CheckBundleDupeDependencies();
            rule.RefreshAnalysis(addrSettings);

            EditorUtility.DisplayProgressBar("Addressables", "Analyze: Fixing duplicate bundle dependencies...", 0.15f);
            rule.FixIssues(addrSettings);

            EditorUtility.ClearProgressBar();
            Debug.Log("[AddressableAutomator] FixDuplicateBundleDependencies done.");
        }

        [Title("Cleanup")]
        [Button(ButtonSizes.Medium)]
        public void CleanupAutoImporterManagedEntries()
        {
            if (!EnsureSettings()) return;
            int removed = AddressableAutoImporter.CleanupManagedEntries(Settings);
            Debug.Log($"[AddressableAutomator] CleanupAutoImporterManagedEntries done. Removed={removed}");
        }

        [Button(ButtonSizes.Medium)]
        public void CleanupAutoLabelManagedEntries()
        {
            if (!EnsureSettings()) return;
            int changed = AddressableAutoLabeler.CleanupManagedEntries(Settings);
            Debug.Log($"[AddressableAutomator] CleanupAutoLabelManagedEntries done. Changed={changed}");
        }

        [Button(ButtonSizes.Medium)]
        public void CleanupEmptyGroups()
        {
            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null) return;
            int removed = AddressableAutomatorCleanup.CleanupEmptyGroups(addrSettings);
            Debug.Log($"[AddressableAutomator] CleanupEmptyGroups done. Removed={removed}");
        }

        [Button(ButtonSizes.Medium)]
        public void CleanupUnusedLabels()
        {
            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null) return;
            int removed = AddressableAutomatorCleanup.CleanupUnusedLabels(addrSettings);
            Debug.Log($"[AddressableAutomator] CleanupUnusedLabels done. Removed={removed}");
        }

        [Title("Bundle Size Check")]
        [Button(ButtonSizes.Large)]
        public void AnalyzeLatestBuildReport()
        {
            if (!EnsureSettings()) return;

            if (!AddressableAutomatorAnalyzer.TryLoadLatestBuildLayout(out var layout, out var reportPath))
            {
                Debug.LogWarning("[AddressableAutomator] No BuildReport found. Please build Addressables first.");
                return;
            }

            Settings.lastReportPath = reportPath;
            EditorUtility.SetDirty(Settings);
            AnalyzeWithLayout(layout);
        }

        [Button(ButtonSizes.Medium)]
        public void AnalyzeFromLastReportPath()
        {
            if (!EnsureSettings()) return;
            if (string.IsNullOrEmpty(Settings.lastReportPath))
            {
                Debug.LogWarning("[AddressableAutomator] lastReportPath is empty.");
                return;
            }

            if (!AddressableAutomatorAnalyzer.TryLoadBuildLayout(Settings.lastReportPath, out var layout))
            {
                Debug.LogWarning($"[AddressableAutomator] Report file not found: {Settings.lastReportPath}");
                return;
            }

            AnalyzeWithLayout(layout);
        }

        [Button(ButtonSizes.Medium)]
        public void PickReportFile()
        {
            string path = EditorUtility.OpenFilePanelWithFilters(
                "Select Addressables Build Report",
                Addressables.BuildReportPath,
                new[] { "Build Report", "json" });
            if (string.IsNullOrEmpty(path)) return;

            Settings.lastReportPath = path;
            EditorUtility.SetDirty(Settings);
            AnalyzeFromLastReportPath();
        }

        [ShowInInspector, ReadOnly]
        [LabelText("Active Report Path")]
        public string ActiveReportPath => Settings != null ? Settings.lastReportPath : string.Empty;

        [ShowInInspector, TableList(AlwaysExpanded = true)]
        [LabelText("Fragmentation (< threshold)")]
        public List<BundleReportEntry> SmallBundles = new List<BundleReportEntry>();

        [ShowInInspector, TableList(AlwaysExpanded = true)]
        [LabelText("Oversize Risk (> threshold)")]
        public List<BundleReportEntry> LargeBundles = new List<BundleReportEntry>();

        [Serializable]
        public class BundleReportEntry
        {
            [TableColumnWidth(140, Resizable = true)]
            public string Group;
            [TableColumnWidth(320, Resizable = true)]
            public string Bundle;
            [TableColumnWidth(120)]
            public string Size;
            [HideInInspector]
            public ulong SizeBytes;
        }

        private bool EnsureSettings()
        {
            if (Settings != null) return true;
            Settings = AddressableAutomatorSettingsUtility.GetOrCreateSettings();
            return Settings != null;
        }

        private IEnumerable<ValueDropdownItem<int>> GetRuleOptions()
        {
            if (Settings == null || Settings.autoImportRules == null || Settings.autoImportRules.Count == 0)
                yield break;

            for (int i = 0; i < Settings.autoImportRules.Count; i++)
            {
                var r = Settings.autoImportRules[i];
                string name = r != null ? (!string.IsNullOrEmpty(r.ruleName) ? r.ruleName : (r.groupName ?? "Rule")) : "Rule";
                yield return new ValueDropdownItem<int>($"{i}: {name}", i);
            }
        }

        private IEnumerable<ValueDropdownItem<int>> GetLabelRuleOptions()
        {
            if (Settings == null || Settings.autoLabelRules == null || Settings.autoLabelRules.Count == 0)
                yield break;

            for (int i = 0; i < Settings.autoLabelRules.Count; i++)
            {
                var r = Settings.autoLabelRules[i];
                string name = r != null ? (r.ruleName ?? "LabelRule") : "LabelRule";
                yield return new ValueDropdownItem<int>($"{i}: {name}", i);
            }
        }

        private void AnalyzeWithLayout(BuildLayout layout)
        {
            if (layout == null) return;
            try
            {
                var bundles = AddressableAutomatorAnalyzer.CollectBundles(layout);
                SmallBundles = new List<BundleReportEntry>();
                LargeBundles = new List<BundleReportEntry>();

                ulong small = (ulong)Mathf.Max(0, Settings.smallBundleThresholdBytes);
                ulong large = (ulong)Mathf.Max(0, Settings.largeBundleThresholdBytes);

                foreach (var b in bundles)
                {
                    if (b == null) continue;
                    if (b.SizeBytes < small)
                    {
                        SmallBundles.Add(ToEntry(b));
                    }
                    if (b.SizeBytes > large)
                    {
                        LargeBundles.Add(ToEntry(b));
                    }
                }

                SmallBundles = SmallBundles.OrderBy(x => x.SizeBytes).ToList();
                LargeBundles = LargeBundles.OrderByDescending(x => x.SizeBytes).ToList();

                Debug.Log($"[AddressableAutomator] Analyze done. Small={SmallBundles.Count}, Large={LargeBundles.Count}");
            }
            finally
            {
                layout.Close();
            }
        }

        private void SaveAutoImportReport(string prefix, List<AutoImportPreviewItem> list)
        {
            if (!EnsureSettings()) return;
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[AddressableAutomator] No Auto-Importer preview data.");
                return;
            }
            string folder = EnsureReportFolder();
            if (string.IsNullOrEmpty(folder)) return;

            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string path = $"{folder}/{prefix}_{ts}.csv";
            using (var sw = new StreamWriter(path))
            {
                sw.WriteLine("AssetPath,Rule,TargetGroup,TargetAddress,Labels,Action,Reason");
                foreach (var r in list)
                {
                    sw.WriteLine(string.Join(",",
                        EscapeCsv(r.AssetPath),
                        EscapeCsv(r.Rule),
                        EscapeCsv(r.TargetGroup),
                        EscapeCsv(r.TargetAddress),
                        EscapeCsv(r.Labels),
                        EscapeCsv(r.Action.ToString()),
                        EscapeCsv(r.Reason)));
                }
            }
            AssetDatabase.Refresh();
            Debug.Log($"[AddressableAutomator] Auto-Importer report saved: {path}");
        }

        private void SaveAutoLabelReport(string prefix, List<AutoLabelPreviewItem> list)
        {
            if (!EnsureSettings()) return;
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("[AddressableAutomator] No Auto-Label preview data.");
                return;
            }
            string folder = EnsureReportFolder();
            if (string.IsNullOrEmpty(folder)) return;

            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string path = $"{folder}/{prefix}_{ts}.csv";
            using (var sw = new StreamWriter(path))
            {
                sw.WriteLine("AssetPath,Rule,TargetGroup,TargetAddress,Labels,Action,Reason");
                foreach (var r in list)
                {
                    sw.WriteLine(string.Join(",",
                        EscapeCsv(r.AssetPath),
                        EscapeCsv(r.Rule),
                        EscapeCsv(r.TargetGroup),
                        EscapeCsv(r.TargetAddress),
                        EscapeCsv(r.Labels),
                        EscapeCsv(r.Action.ToString()),
                        EscapeCsv(r.Reason)));
                }
            }
            AssetDatabase.Refresh();
            Debug.Log($"[AddressableAutomator] Auto-Label report saved: {path}");
        }

        private string EnsureReportFolder()
        {
            string folder = Settings != null ? Settings.reportOutputFolder : "Assets/Editor/Tools/AddressableAutomator/Reports";
            if (string.IsNullOrEmpty(folder))
                folder = "Assets/Editor/Tools/AddressableAutomator/Reports";
            folder = folder.Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(folder))
            {
                CreateFoldersRecursively(folder);
            }
            return folder;
        }

        private static void CreateFoldersRecursively(string assetPath)
        {
            assetPath = assetPath.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(assetPath)) return;

            string parent = Path.GetDirectoryName(assetPath);
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                CreateFoldersRecursively(parent);
            }
            if (!string.IsNullOrEmpty(parent))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static string EscapeCsv(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            if (v.Contains(",") || v.Contains("\"") || v.Contains("\n"))
            {
                return "\"" + v.Replace("\"", "\"\"") + "\"";
            }
            return v;
        }

        private static BundleReportEntry ToEntry(AddressableAutomatorAnalyzer.BundleInfo info)
        {
            return new BundleReportEntry
            {
                Group = info.GroupName,
                Bundle = string.IsNullOrEmpty(info.BundleName) ? info.InternalName : info.BundleName,
                SizeBytes = info.SizeBytes,
                Size = FormatBytes(info.SizeBytes)
            };
        }

        private static string FormatBytes(ulong bytes)
        {
            const double KB = 1024.0;
            const double MB = 1024.0 * 1024.0;
            const double GB = 1024.0 * 1024.0 * 1024.0;
            if (bytes >= (ulong)GB) return $"{bytes / GB:0.##} GB";
            if (bytes >= (ulong)MB) return $"{bytes / MB:0.##} MB";
            if (bytes >= (ulong)KB) return $"{bytes / KB:0.##} KB";
            return $"{bytes} B";
        }

        private static bool MatchGroup(GroupConfig cfg, string groupName)
        {
            if (cfg == null) return false;
            if (string.IsNullOrEmpty(cfg.groupName)) return false;
            if (string.IsNullOrEmpty(groupName)) return false;

            switch (cfg.matchMode)
            {
                case GroupMatchMode.Exact:
                    return string.Equals(groupName, cfg.groupName, StringComparison.OrdinalIgnoreCase);
                case GroupMatchMode.Contains:
                    return groupName.IndexOf(cfg.groupName, StringComparison.OrdinalIgnoreCase) >= 0;
                case GroupMatchMode.StartsWith:
                    return groupName.StartsWith(cfg.groupName, StringComparison.OrdinalIgnoreCase);
                case GroupMatchMode.EndsWith:
                    return groupName.EndsWith(cfg.groupName, StringComparison.OrdinalIgnoreCase);
                case GroupMatchMode.Regex:
                    try { return Regex.IsMatch(groupName, cfg.groupName); } catch { return false; }
            }
            return false;
        }

        private static void RemovePreviousDuplicateIsolationGroup(AddressableAssetSettings settings)
        {
            if (settings == null) return;

            AddressableAssetGroup group = settings.FindGroup(DuplicateAssetIsolationGroupName);
            if (group == null) return;

            var schemaPaths = new List<string>();
            foreach (var schema in group.Schemas)
            {
                if (schema == null) continue;
                string path = AssetDatabase.GetAssetPath(schema);
                if (!string.IsNullOrEmpty(path)) schemaPaths.Add(path);
            }

            string groupPath = AssetDatabase.GetAssetPath(group);
            settings.RemoveGroup(group);
            EditorUtility.SetDirty(settings);

            if (!string.IsNullOrEmpty(groupPath))
                AssetDatabase.DeleteAsset(groupPath);
            foreach (var p in schemaPaths)
                AssetDatabase.DeleteAsset(p);

            Debug.Log($"[AddressableAutomator] Removed previous analyze group: {DuplicateAssetIsolationGroupName}");
        }
    }
}

