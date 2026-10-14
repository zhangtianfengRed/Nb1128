using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace AddressableAutomator
{
    public static class AddressableAutoImporter
    {
        public static List<AutoImportPreviewItem> PreviewAllRules(AddressableAutomatorSettings settings, bool includeUnchanged = false)
        {
            if (settings == null) return new List<AutoImportPreviewItem>();
            var paths = CollectAllRuleAssetPaths(settings);
            return PreviewToPaths(settings, paths, includeUnchanged);
        }

        public static List<AutoImportPreviewItem> PreviewRule(AddressableAutomatorSettings settings, AutoImportRule rule, bool includeUnchanged = false)
        {
            if (settings == null || rule == null) return new List<AutoImportPreviewItem>();
            string folderPath = GetRuleFolderPath(rule);
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                return new List<AutoImportPreviewItem>();

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folderPath });
            var paths = new List<string>(guids.Length);
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                if (AssetDatabase.IsValidFolder(path)) continue;
                paths.Add(path);
            }
            return PreviewToPaths(settings, paths, includeUnchanged);
        }
        public static int ApplyAllRules(AddressableAutomatorSettings settings)
        {
            if (settings == null) return 0;
            int changed = 0;
            foreach (var rule in settings.autoImportRules)
            {
                if (rule == null || !rule.enabled) continue;
                changed += ApplyRule(settings, rule);
            }
            return changed;
        }

        public static int ApplyRule(AddressableAutomatorSettings settings, AutoImportRule rule)
        {
            if (settings == null || rule == null || !rule.enabled) return 0;
            string folderPath = GetRuleFolderPath(rule);
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                return 0;

            string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folderPath });
            if (guids == null || guids.Length == 0) return 0;

            var paths = new List<string>(guids.Length);
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path)) continue;
                if (AssetDatabase.IsValidFolder(path)) continue;
                paths.Add(path);
            }

            return ApplyToPaths(settings, paths, true);
        }

        public static int ApplyToPaths(AddressableAutomatorSettings settings, IEnumerable<string> assetPaths, bool saveAssets)
        {
            if (settings == null || assetPaths == null) return 0;

            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null)
            {
                Debug.LogWarning("[AddressableAutomator] AddressableAssetSettings not found.");
                return 0;
            }

            int changed = 0;
            var addressMap = BuildAddressMap(addrSettings);
            foreach (var path in assetPaths)
            {
                if (string.IsNullOrEmpty(path)) continue;
                if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                if (path.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                if (AssetDatabase.IsValidFolder(path)) continue;

                var rule = FindBestRule(settings, path);
                if (rule == null) continue;

                if (TryApplyRuleToAsset(addrSettings, rule, path, addressMap, null, false))
                {
                    changed++;
                }
            }

            if (changed > 0)
            {
                addrSettings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
                if (saveAssets)
                {
                    EditorUtility.SetDirty(addrSettings);
                    AssetDatabase.SaveAssets();
                }
            }

            return changed;
        }

        private static AutoImportRule FindBestRule(AddressableAutomatorSettings settings, string assetPath)
        {
            AutoImportRule best = null;
            int bestPriority = int.MinValue;
            int bestPathLen = -1;

            foreach (var rule in settings.autoImportRules)
            {
                if (rule == null || !rule.enabled) continue;
                string folderPath = GetRuleFolderPath(rule);
                if (string.IsNullOrEmpty(folderPath)) continue;
                if (!AddressableAutomatorFormat.IsPathUnderFolder(assetPath, folderPath, rule.includeSubfolders))
                    continue;

                if (!PassFilters(assetPath, rule))
                    continue;

                int priority = rule.priority;
                int pathLen = folderPath.Length;
                if (priority > bestPriority || (priority == bestPriority && pathLen > bestPathLen))
                {
                    best = rule;
                    bestPriority = priority;
                    bestPathLen = pathLen;
                }
            }

            return best;
        }

        private static bool PassFilters(string assetPath, AutoImportRule rule)
        {
            if (rule == null) return false;
            return AddressableAutomatorFilter.PassesFilters(
                assetPath,
                rule.assetPathRegex,
                rule.includePathGlobs,
                rule.excludePathGlobs,
                rule.includeExtensions,
                rule.excludeExtensions,
                rule.includeTypeNames,
                rule.excludeTypeNames,
                rule.minFileSizeBytes,
                rule.maxFileSizeBytes);
        }

        private static bool TryApplyRuleToAsset(
            AddressableAssetSettings addrSettings,
            AutoImportRule rule,
            string assetPath,
            Dictionary<string, AddressableAssetEntry> addressMap,
            List<AutoImportPreviewItem> previewList,
            bool includeUnchanged)
        {
            if (addrSettings == null || rule == null) return false;

            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;

            string folderPath = GetRuleFolderPath(rule);
            string address = AddressableAutomatorFormat.FormatAddress(rule.addressFormat, assetPath, folderPath);
            if (string.IsNullOrEmpty(address))
            {
                Debug.LogWarning($"[AddressableAutomator] Empty address format result. Path={assetPath}");
                return false;
            }

            string conflictReason;
            string resolvedAddress = AddressableAutomatorAddress.ResolveConflict(address, guid, addressMap, rule.addressConflictStrategy, out conflictReason);
            if (string.IsNullOrEmpty(resolvedAddress))
            {
                if (previewList != null)
                {
                    previewList.Add(new AutoImportPreviewItem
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

            string targetGroupName = rule.groupName;
            AddressableAssetGroup templateGroup = null;
            if (rule.generateGroupPerAsset)
            {
                targetGroupName = AddressableAutomatorFormat.FormatAddress(rule.groupNameFormat, assetPath, folderPath);
                if (string.IsNullOrEmpty(targetGroupName))
                {
                    targetGroupName = rule.groupName;
                }
                templateGroup = GetTemplateGroup(addrSettings, rule.groupTemplateName);
            }

            var group = GetOrCreateGroup(addrSettings, targetGroupName, rule.createGroupIfMissing, templateGroup);
            if (group == null)
            {
                Debug.LogWarning($"[AddressableAutomator] Group not found: {targetGroupName}");
                return false;
            }

            var entry = addrSettings.FindAssetEntry(guid);
            if (entry != null)
            {
                if (!rule.overrideExistingGroup && entry.parentGroup != group)
                {
                    if (previewList != null)
                    {
                        previewList.Add(new AutoImportPreviewItem
                        {
                            AssetPath = assetPath,
                            Rule = rule.ruleName,
                            TargetGroup = targetGroupName,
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
                        previewList.Add(new AutoImportPreviewItem
                        {
                            AssetPath = assetPath,
                            Rule = rule.ruleName,
                            TargetGroup = targetGroupName,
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
                foreach (var label in rule.labels)
                {
                    if (string.IsNullOrEmpty(label)) continue;
                    if (previewList == null)
                    {
                        entry.SetLabel(label, true, true);
                    }
                    labelsChanged = true;
                }
            }

            if (rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
            {
                if (previewList == null)
                {
                    entry.SetLabel(rule.managedLabel, true, true);
                }
                labelsChanged = true;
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
                    previewList.Add(new AutoImportPreviewItem
                    {
                        AssetPath = assetPath,
                        Rule = rule.ruleName,
                        TargetGroup = targetGroupName,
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

        private static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName, bool createIfMissing, AddressableAssetGroup templateGroup)
        {
            if (settings == null || string.IsNullOrEmpty(groupName))
                return null;

            var group = settings.FindGroup(groupName);
            if (group != null) return group;
            if (!createIfMissing) return null;

            if (templateGroup != null)
            {
                group = settings.CreateGroup(groupName, false, false, false, templateGroup.Schemas, Array.Empty<Type>());
            }
            else
            {
                var template = settings.DefaultGroup;
                group = settings.CreateGroup(groupName, false, false, false, null,
                    typeof(BundledAssetGroupSchema),
                    typeof(ContentUpdateGroupSchema));

                var from = template != null ? template.GetSchema<BundledAssetGroupSchema>() : null;
                var to = group.GetSchema<BundledAssetGroupSchema>();
                if (from != null && to != null)
                {
                    to.BuildPath.SetVariableById(settings, from.BuildPath.Id);
                    to.LoadPath.SetVariableById(settings, from.LoadPath.Id);
                    to.Compression = from.Compression;
                    to.BundleMode = from.BundleMode;
                    to.BundleNaming = from.BundleNaming;
                    to.UseAssetBundleCrc = from.UseAssetBundleCrc;
                    to.UseAssetBundleCache = from.UseAssetBundleCache;
                    to.ChunkedTransfer = from.ChunkedTransfer;
                    to.RedirectLimit = from.RedirectLimit;
                    to.Timeout = from.Timeout;
                }
            }

            return group;
        }

        private static AddressableAssetGroup GetTemplateGroup(AddressableAssetSettings settings, string templateName)
        {
            if (settings == null) return null;
            if (!string.IsNullOrEmpty(templateName))
            {
                var g = settings.FindGroup(templateName);
                if (g != null) return g;
            }
            return settings.DefaultGroup;
        }

        private static List<string> CollectAllRuleAssetPaths(AddressableAutomatorSettings settings)
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rule in settings.autoImportRules)
            {
                if (rule == null || !rule.enabled) continue;
                string folderPath = GetRuleFolderPath(rule);
                if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                    continue;

                string[] guids = AssetDatabase.FindAssets(string.Empty, new[] { folderPath });
                if (guids == null) continue;
                foreach (var guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(path)) continue;
                    if (AssetDatabase.IsValidFolder(path)) continue;
                    paths.Add(path);
                }
            }
            return new List<string>(paths);
        }

        private static List<AutoImportPreviewItem> PreviewToPaths(AddressableAutomatorSettings settings, IEnumerable<string> assetPaths, bool includeUnchanged)
        {
            var list = new List<AutoImportPreviewItem>();
            if (settings == null || assetPaths == null) return list;

            var addrSettings = AddressableAssetSettingsDefaultObject.Settings;
            if (addrSettings == null) return list;

            var addressMap = BuildAddressMap(addrSettings);
            foreach (var path in assetPaths)
            {
                if (!AddressableAutomatorFilter.IsValidAssetPath(path)) continue;
                var rule = FindBestRule(settings, path);
                if (rule == null) continue;
                TryApplyRuleToAsset(addrSettings, rule, path, addressMap, list, includeUnchanged);
            }
            return list;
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

            int removed = 0;
            var entries = new List<AddressableAssetEntry>();
            foreach (var group in addrSettings.groups)
            {
                if (group == null) continue;
                entries.AddRange(group.entries);
            }

            foreach (var entry in entries)
            {
                if (entry == null) continue;
                string path = entry.AssetPath;
                if (!AddressableAutomatorFilter.IsValidAssetPath(path)) continue;

                bool managed = false;
                foreach (var rule in settings.autoImportRules)
                {
                    if (rule == null || !rule.enabled) continue;
                    if (!rule.addManagedLabel || string.IsNullOrEmpty(rule.managedLabel)) continue;
                    if (entry.labels.Contains(rule.managedLabel))
                    {
                        managed = true;
                        break;
                    }
                }
                if (!managed) continue;

                if (FindBestRule(settings, path) == null)
                {
                    if (entry.parentGroup != null)
                    {
                        entry.parentGroup.RemoveAssetEntry(entry, false);
                    }
                    else
                    {
                        addrSettings.RemoveAssetEntry(entry.guid, false);
                    }
                    removed++;
                }
            }

            if (removed > 0)
            {
                addrSettings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true);
                EditorUtility.SetDirty(addrSettings);
                AssetDatabase.SaveAssets();
            }
            return removed;
        }

        private static string BuildLabelString(AutoImportRule rule)
        {
            var list = new List<string>();
            if (rule != null && rule.labels != null)
                list.AddRange(rule.labels);
            if (rule != null && rule.addManagedLabel && !string.IsNullOrEmpty(rule.managedLabel))
                list.Add(rule.managedLabel);
            return string.Join(",", list);
        }

        private static string GetRuleFolderPath(AutoImportRule rule)
        {
            if (rule == null || rule.folder == null)
                return null;
            string path = AssetDatabase.GetAssetPath(rule.folder);
            return AddressableAutomatorFormat.NormalizePath(path);
        }
    }
}

