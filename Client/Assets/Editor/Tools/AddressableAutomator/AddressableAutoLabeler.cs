using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace AddressableAutomator
{
    public static class AddressableAutoLabeler
    {
        private static readonly HashSet<string> kDefaultDependencySkipExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".cs", ".js", ".dll", ".asmdef", ".asmref", ".meta"
        };

        public static List<AutoLabelPreviewItem> PreviewAllLabelRules(AddressableAutomatorSettings settings, bool includeUnchanged = false)
        {
            if (settings == null) return new List<AutoLabelPreviewItem>();
            var list = new List<AutoLabelPreviewItem>();
            foreach (var rule in settings.autoLabelRules)
            {
                if (rule == null || !rule.enabled) continue;
                list.AddRange(PreviewLabelRule(settings, rule, includeUnchanged));
            }
            return list;
        }

        public static List<AutoLabelPreviewItem> PreviewLabelRule(AddressableAutomatorSettings settings, AutoLabelRule rule, bool includeUnchanged = false)
        {
            if (settings == null || rule == null) return new List<AutoLabelPreviewItem>();
            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null) return new List<AutoLabelPreviewItem>();

            var addressMap = BuildAddressMap(addrSettings);
            var targets = CollectTargetAssetPaths(addrSettings, rule);
            var list = new List<AutoLabelPreviewItem>();
            foreach (var path in targets)
            {
                ApplyLabelToAsset(addrSettings, rule, path, addressMap, list, includeUnchanged);
            }
            if (rule.propagateToDependencies)
            {
                foreach (var dep in EnumerateDependencies(targets, rule))
                {
                    ApplyLabelToDependency(addrSettings, rule, dep, addressMap, list, includeUnchanged);
                }
            }
            return list;
        }

        public static int ApplyAllLabelRules(AddressableAutomatorSettings settings)
        {
            if (settings == null) return 0;
            int changed = 0;
            foreach (var rule in settings.autoLabelRules)
            {
                if (rule == null || !rule.enabled) continue;
                changed += ApplyLabelRule(settings, rule);
            }
            return changed;
        }

        public static int ApplyLabelRule(AddressableAutomatorSettings settings, AutoLabelRule rule)
        {
            if (settings == null || rule == null || !rule.enabled) return 0;

            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null)
            {
                Debug.LogWarning("[AddressableAutomator] AddressableAssetSettings not found.");
                return 0;
            }

            EnsureLabels(addrSettings, rule.labels);
            if (rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
            {
                EnsureLabels(addrSettings, new List<string> { rule.managedLabel });
            }

            var addressMap = BuildAddressMap(addrSettings);
            HashSet<string> targets = CollectTargetAssetPaths(addrSettings, rule);
            if (targets.Count == 0)
                return 0;

            int changed = 0;
            foreach (var path in targets)
            {
                if (ApplyLabelToAsset(addrSettings, rule, path, addressMap, null, false))
                    changed++;
            }

            if (rule.propagateToDependencies)
            {
                foreach (var dep in EnumerateDependencies(targets, rule))
                {
                    if (ApplyLabelToDependency(addrSettings, rule, dep, addressMap, null, false))
                        changed++;
                }
            }

            if (changed > 0)
            {
                addrSettings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
                EditorUtility.SetDirty(addrSettings);
                AssetDatabase.SaveAssets();
            }

            return changed;
        }

        private static HashSet<string> CollectTargetAssetPaths(AddressableAssetSettings addrSettings, AutoLabelRule rule)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(rule.addressRegex))
            {
                var regex = new Regex(rule.addressRegex, RegexOptions.IgnoreCase);
                foreach (var group in addrSettings.groups)
                {
                    if (group == null) continue;
                    foreach (var entry in group.entries)
                    {
                        if (entry == null) continue;
                        if (string.IsNullOrEmpty(entry.address)) continue;
                        if (!regex.IsMatch(entry.address)) continue;
                        if (!IsValidAssetPath(entry.AssetPath)) continue;
                        set.Add(entry.AssetPath);
                    }
                }
            }

            if (!string.IsNullOrEmpty(rule.assetPathRegex))
            {
                var regex = new Regex(rule.assetPathRegex, RegexOptions.IgnoreCase);
                foreach (var path in AssetDatabase.GetAllAssetPaths())
                {
                    if (!IsValidAssetPath(path)) continue;
                    if (regex.IsMatch(path))
                        set.Add(path);
                }
            }

            if (rule.folders != null && rule.folders.Count > 0)
            {
                foreach (var folder in rule.folders)
                {
                    if (folder == null) continue;
                    string folderPath = AssetDatabase.GetAssetPath(folder);
                    if (!AssetDatabase.IsValidFolder(folderPath)) continue;

                    string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folderPath });
                    foreach (var guid in guids)
                    {
                        string path = AssetDatabase.GUIDToAssetPath(guid);
                        if (!IsValidAssetPath(path)) continue;
                        if (!rule.includeSubfolders)
                        {
                            string dir = AddressableAutomatorFormat.NormalizePath(Path.GetDirectoryName(path) ?? string.Empty);
                            string target = AddressableAutomatorFormat.NormalizePath(folderPath);
                            if (!string.Equals(dir, target, StringComparison.OrdinalIgnoreCase))
                                continue;
                        }
                        set.Add(path);
                    }
                }
            }

            if (rule.explicitAssets != null && rule.explicitAssets.Count > 0)
            {
                foreach (var obj in rule.explicitAssets)
                {
                    if (obj == null) continue;
                    string path = AssetDatabase.GetAssetPath(obj);
                    if (!IsValidAssetPath(path)) continue;
                    set.Add(path);
                }
            }

            var filtered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var path in set)
            {
                if (AddressableAutomatorFilter.PassesFilters(
                        path,
                        rule.assetPathRegex,
                        rule.includePathGlobs,
                        rule.excludePathGlobs,
                        rule.includeExtensions,
                        rule.excludeExtensions,
                        rule.includeTypeNames,
                        rule.excludeTypeNames,
                        rule.minFileSizeBytes,
                        rule.maxFileSizeBytes))
                {
                    filtered.Add(path);
                }
            }
            return filtered;
        }

        private static bool ApplyLabelToAsset(
            AddressableAssetSettings addrSettings,
            AutoLabelRule rule,
            string assetPath,
            Dictionary<string, AddressableAssetEntry> addressMap,
            List<AutoLabelPreviewItem> previewList,
            bool includeUnchanged)
        {
            if (!AddressableAutomatorFilter.IsValidAssetPath(assetPath)) return false;

            string rootPath = GetRuleRootPath(rule);
            string address = AddressableAutomatorFormat.FormatAddress(rule.addressFormat, assetPath, rootPath);
            if (string.IsNullOrEmpty(address))
                address = AddressableAutomatorFormat.FormatAddress("{assetPath}", assetPath, rootPath);

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;

            string conflictReason;
            string resolvedAddress = AddressableAutomatorAddress.ResolveConflict(address, guid, addressMap, rule.addressConflictStrategy, out conflictReason);
            if (string.IsNullOrEmpty(resolvedAddress))
            {
                if (previewList != null)
                {
                    previewList.Add(new AutoLabelPreviewItem
                    {
                        AssetPath = assetPath,
                        Rule = rule.ruleName,
                        TargetGroup = rule.groupName,
                        TargetAddress = address,
                        Labels = BuildLabelString(rule),
                        Action = AutomatorAction.Conflict,
                        Reason = conflictReason
                    });
                }
                return false;
            }
            address = resolvedAddress;

            var group = GetOrCreateGroup(addrSettings, rule.groupName, rule.createGroupIfMissing);
            if (group == null)
                return false;

            var entry = addrSettings.FindAssetEntry(guid);
            if (entry != null)
            {
                if (!rule.overrideExistingGroup && entry.parentGroup != group)
                {
                    if (previewList != null)
                    {
                        previewList.Add(new AutoLabelPreviewItem
                        {
                            AssetPath = assetPath,
                            Rule = rule.ruleName,
                            TargetGroup = rule.groupName,
                            TargetAddress = address,
                            Labels = BuildLabelString(rule),
                            Action = AutomatorAction.Skip,
                            Reason = "Existing group, override disabled."
                        });
                    }
                    return false;
                }
                if (!rule.overrideExistingAddress && !string.IsNullOrEmpty(entry.address))
                {
                    if (previewList != null)
                    {
                        previewList.Add(new AutoLabelPreviewItem
                        {
                            AssetPath = assetPath,
                            Rule = rule.ruleName,
                            TargetGroup = rule.groupName,
                            TargetAddress = address,
                            Labels = BuildLabelString(rule),
                            Action = AutomatorAction.Skip,
                            Reason = "Existing address, override disabled."
                        });
                    }
                    return false;
                }
            }

            bool movedGroup = false;
            bool addressChanged = false;
            bool labelsChanged = false;
            var prevGroup = entry != null ? entry.parentGroup : null;

            if (previewList == null)
            {
                entry = addrSettings.CreateOrMoveEntry(guid, group, false, false);
                movedGroup = prevGroup != group;
            }
            else if (entry != null && entry.parentGroup != group)
            {
                movedGroup = true;
            }

            if (entry == null || !string.Equals(entry.address, address, StringComparison.OrdinalIgnoreCase))
            {
                addressChanged = true;
            }

            if (rule.labels != null && rule.labels.Count > 0)
            {
                labelsChanged |= ApplyLabels(entry, rule.labels, previewList == null);
            }

            if (rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
            {
                labelsChanged |= ApplyLabels(entry, new List<string> { rule.managedLabel }, previewList == null);
            }

            if (previewList != null)
            {
                AutomatorAction action = AutomatorAction.None;
                if (entry == null) action = AutomatorAction.AddEntry;
                else if (movedGroup) action = AutomatorAction.MoveGroup;
                else if (addressChanged) action = AutomatorAction.UpdateEntry;
                else if (labelsChanged) action = AutomatorAction.AddLabel;
                else action = AutomatorAction.None;

                if (action != AutomatorAction.None || includeUnchanged)
                {
                    previewList.Add(new AutoLabelPreviewItem
                    {
                        AssetPath = assetPath,
                        Rule = rule.ruleName,
                        TargetGroup = rule.groupName,
                        TargetAddress = address,
                        Labels = BuildLabelString(rule),
                        Action = action,
                        Reason = conflictReason
                    });
                }
                if (action != AutomatorAction.None && addressMap != null)
                {
                    addressMap[address] = entry;
                }
                return action != AutomatorAction.None;
            }

            if (entry != null && addressChanged)
            {
                entry.address = address;
            }

            bool changed = movedGroup || addressChanged || labelsChanged;
            if (changed && entry != null && addressMap != null)
            {
                addressMap[entry.address] = entry;
            }
            return changed;
        }

        private static bool ApplyLabelToDependency(
            AddressableAssetSettings addrSettings,
            AutoLabelRule rule,
            string assetPath,
            Dictionary<string, AddressableAssetEntry> addressMap,
            List<AutoLabelPreviewItem> previewList,
            bool includeUnchanged)
        {
            string depGroupName = string.IsNullOrEmpty(rule.dependencyGroupName) ? rule.groupName : rule.dependencyGroupName;
            string depAddressFormat = string.IsNullOrEmpty(rule.dependencyAddressFormat) ? rule.addressFormat : rule.dependencyAddressFormat;

            string rootPath = GetRuleRootPath(rule);
            string address = AddressableAutomatorFormat.FormatAddress(depAddressFormat, assetPath, rootPath);
            if (string.IsNullOrEmpty(address))
                address = AddressableAutomatorFormat.FormatAddress("{assetPath}", assetPath, rootPath);

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;

            string conflictReason;
            string resolvedAddress = AddressableAutomatorAddress.ResolveConflict(address, guid, addressMap, rule.addressConflictStrategy, out conflictReason);
            if (string.IsNullOrEmpty(resolvedAddress))
            {
                if (previewList != null)
                {
                    previewList.Add(new AutoLabelPreviewItem
                    {
                        AssetPath = assetPath,
                        Rule = rule.ruleName,
                        TargetGroup = depGroupName,
                        TargetAddress = address,
                        Labels = BuildLabelString(rule),
                        Action = AutomatorAction.Conflict,
                        Reason = conflictReason
                    });
                }
                return false;
            }
            address = resolvedAddress;

            var group = GetOrCreateGroup(addrSettings, depGroupName, rule.createGroupIfMissing);
            if (group == null)
                return false;

            var entry = addrSettings.FindAssetEntry(guid);
            if (entry != null)
            {
                if (!rule.overrideExistingGroup && entry.parentGroup != group)
                    return false;
                if (!rule.overrideExistingAddress && !string.IsNullOrEmpty(entry.address))
                    return false;
            }

            bool movedGroup = false;
            bool addressChanged = false;
            bool labelsChanged = false;
            var prevGroup = entry != null ? entry.parentGroup : null;

            if (previewList == null)
            {
                entry = addrSettings.CreateOrMoveEntry(guid, group, false, false);
                movedGroup = prevGroup != group;
            }
            else if (entry != null && entry.parentGroup != group)
            {
                movedGroup = true;
            }

            if (entry == null || !string.Equals(entry.address, address, StringComparison.OrdinalIgnoreCase))
            {
                addressChanged = true;
            }

            labelsChanged |= ApplyLabels(entry, rule.labels, previewList == null);
            if (rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
            {
                labelsChanged |= ApplyLabels(entry, new List<string> { rule.managedLabel }, previewList == null);
            }

            if (previewList != null)
            {
                AutomatorAction action = AutomatorAction.None;
                if (entry == null) action = AutomatorAction.AddEntry;
                else if (movedGroup) action = AutomatorAction.MoveGroup;
                else if (addressChanged) action = AutomatorAction.UpdateEntry;
                else if (labelsChanged) action = AutomatorAction.AddLabel;
                else action = AutomatorAction.None;

                if (action != AutomatorAction.None || includeUnchanged)
                {
                    previewList.Add(new AutoLabelPreviewItem
                    {
                        AssetPath = assetPath,
                        Rule = rule.ruleName,
                        TargetGroup = depGroupName,
                        TargetAddress = address,
                        Labels = BuildLabelString(rule),
                        Action = action,
                        Reason = conflictReason
                    });
                }
                if (action != AutomatorAction.None && addressMap != null)
                {
                    addressMap[address] = entry;
                }
                return action != AutomatorAction.None;
            }

            if (entry != null && addressChanged)
            {
                entry.address = address;
            }

            bool changed = movedGroup || addressChanged || labelsChanged;
            if (changed && entry != null && addressMap != null)
            {
                addressMap[entry.address] = entry;
            }
            return changed;
        }

        private static bool ApplyLabels(AddressableAssetEntry entry, List<string> labels, bool apply)
        {
            if (labels == null || labels.Count == 0) return false;
            bool changed = false;
            foreach (var label in labels)
            {
                if (string.IsNullOrEmpty(label)) continue;
                if (entry == null || !entry.labels.Contains(label))
                {
                    if (apply && entry != null)
                    {
                        entry.SetLabel(label, true, true);
                    }
                    changed = true;
                }
            }
            return changed;
        }

        private static void EnsureLabels(AddressableAssetSettings settings, List<string> labels)
        {
            if (settings == null || labels == null) return;
            foreach (var label in labels)
            {
                if (string.IsNullOrEmpty(label)) continue;
                if (!settings.GetLabels().Contains(label))
                    settings.AddLabel(label);
            }
        }

        private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName, bool createIfMissing)
        {
            if (settings == null || string.IsNullOrEmpty(groupName))
                return settings != null ? settings.DefaultGroup : null;

            var group = settings.FindGroup(groupName);
            if (group != null) return group;
            if (!createIfMissing) return null;

            group = settings.CreateGroup(groupName, false, false, false, null,
                typeof(BundledAssetGroupSchema),
                typeof(ContentUpdateGroupSchema));
            return group;
        }

        private static bool IsValidAssetPath(string path)
        {
            return AddressableAutomatorFilter.IsValidAssetPath(path);
        }

        private static bool ShouldSkipDependency(string path, AutoLabelRule rule)
        {
            if (rule == null) return true;
            if (!AddressableAutomatorFilter.IsValidAssetPath(path)) return true;

            string ext = Path.GetExtension(path);
            if (!string.IsNullOrEmpty(ext))
            {
                if (kDefaultDependencySkipExts.Contains(ext)) return true;
                if (rule.dependencySkipExtensions != null)
                {
                    foreach (var e in rule.dependencySkipExtensions)
                    {
                        if (string.IsNullOrEmpty(e)) continue;
                        string v = e.StartsWith(".") ? e : "." + e;
                        if (string.Equals(v, ext, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }

            if (rule.dependencySkipFolders != null && rule.dependencySkipFolders.Count > 0)
            {
                foreach (var f in rule.dependencySkipFolders)
                {
                    if (f == null) continue;
                    string folderPath = AssetDatabase.GetAssetPath(f);
                    if (string.IsNullOrEmpty(folderPath)) continue;
                    if (path.StartsWith(folderPath, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            if (!AddressableAutomatorFilter.MatchGlobs(path, rule.dependencyIncludePathGlobs, true)) return true;
            if (AddressableAutomatorFilter.MatchGlobs(path, rule.dependencyExcludePathGlobs, false)) return true;
            if (!AddressableAutomatorFilter.MatchType(path, rule.dependencyIncludeTypeNames, rule.dependencyExcludeTypeNames)) return true;

            return false;
        }

        private static IEnumerable<string> EnumerateDependencies(IEnumerable<string> roots, AutoLabelRule rule)
        {
            int maxDepth = rule != null ? Mathf.Max(1, rule.dependencyDepth) : 1;
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<(string path, int depth)>();

            foreach (var r in roots)
            {
                if (!AddressableAutomatorFilter.IsValidAssetPath(r)) continue;
                queue.Enqueue((r, 0));
                visited.Add(r);
            }

            while (queue.Count > 0)
            {
                var (path, depth) = queue.Dequeue();
                if (depth >= maxDepth) continue;

                string[] deps = AssetDatabase.GetDependencies(path, false);
                foreach (var dep in deps)
                {
                    if (string.Equals(dep, path, StringComparison.OrdinalIgnoreCase)) continue;
                    if (visited.Contains(dep)) continue;
                    visited.Add(dep);

                    if (!ShouldSkipDependency(dep, rule))
                    {
                        yield return dep;
                        queue.Enqueue((dep, depth + 1));
                    }
                }
            }
        }

        private static Dictionary<string, AddressableAssetEntry> BuildAddressMap(AddressableAssetSettings settings)
        {
            var map = new Dictionary<string, AddressableAssetEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var group in settings.groups)
            {
                if (group == null) continue;
                foreach (var entry in group.entries)
                {
                    if (entry == null) continue;
                    if (string.IsNullOrEmpty(entry.address)) continue;
                    if (!map.ContainsKey(entry.address))
                        map[entry.address] = entry;
                }
            }
            return map;
        }

        public static int CleanupManagedEntries(AddressableAutomatorSettings settings)
        {
            if (settings == null) return 0;
            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null) return 0;

            int changed = 0;
            foreach (var rule in settings.autoLabelRules)
            {
                if (rule == null || !rule.enabled) continue;
                if (!rule.addManagedLabel || string.IsNullOrEmpty(rule.managedLabel)) continue;

                var valid = CollectTargetAssetPaths(addrSettings, rule);
                if (rule.propagateToDependencies)
                {
                    foreach (var dep in EnumerateDependencies(valid, rule))
                        valid.Add(dep);
                }

                var entries = new List<AddressableAssetEntry>();
                foreach (var group in addrSettings.groups)
                {
                    if (group == null) continue;
                    entries.AddRange(group.entries);
                }

                foreach (var entry in entries)
                {
                    if (entry == null) continue;
                    if (!entry.labels.Contains(rule.managedLabel)) continue;
                    if (valid.Contains(entry.AssetPath)) continue;

                    if (rule.labels != null)
                    {
                        foreach (var label in rule.labels)
                        {
                            if (string.IsNullOrEmpty(label)) continue;
                            entry.SetLabel(label, false, true);
                        }
                    }
                    entry.SetLabel(rule.managedLabel, false, true);
                    changed++;

                    if (rule.removeEntryWhenNoLabels && entry.labels.Count == 0)
                    {
                        if (entry.parentGroup != null)
                        {
                            entry.parentGroup.RemoveAssetEntry(entry, false);
                        }
                        else
                        {
                            addrSettings.RemoveAssetEntry(entry.guid, false);
                        }
                        changed++;
                    }
                }
            }

            if (changed > 0)
            {
                addrSettings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
                EditorUtility.SetDirty(addrSettings);
                AssetDatabase.SaveAssets();
            }
            return changed;
        }

        private static string BuildLabelString(AutoLabelRule rule)
        {
            var list = new List<string>();
            if (rule != null && rule.labels != null)
                list.AddRange(rule.labels);
            if (rule != null && rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
                list.Add(rule.managedLabel);
            return string.Join(",", list);
        }

        private static string GetRuleRootPath(AutoLabelRule rule)
        {
            if (rule == null || rule.addressRootFolder == null)
                return "Assets";
            string p = AssetDatabase.GetAssetPath(rule.addressRootFolder);
            return string.IsNullOrEmpty(p) ? "Assets" : p;
        }
    }
}

