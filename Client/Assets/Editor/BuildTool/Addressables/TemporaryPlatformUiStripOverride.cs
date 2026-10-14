using System;
using System.Collections.Generic;
using System.IO;
using BuildTool.Core;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BuildTool.Addressables
{
    /// <summary>
    /// 构建期临时剥离多平台 UI 节点（PlatformUINodeVisibility），以减少“隐藏节点”仍被打包导致的资源冗余：
    /// - 为含 PlatformUINodeVisibility 的 Addressables Prefab 生成“平台专用变体”Prefab（删除非当前平台节点）
    /// - 临时把 Addressables 条目指向变体（保持 address/label 不变）
    /// - 对 Build Settings 场景、非 Addressables 的 Resources Prefab 做临时原地裁剪，保证首包内容也按目标平台/AppId 切分
    /// - 构建结束（成功或失败）自动恢复 Addressables 条目，并删除临时 Prefab/还原原地修改
    /// </summary>
    internal sealed class TemporaryPlatformUiStripOverride
    {
        internal enum UiPlatform
        {
            Douyin = 0,
            Wechat = 1,
            Other = 2,
        }

        private readonly BuildContext _context;
        private readonly AddressableAssetSettings _settings;
        private readonly UiPlatform _platform;
        private readonly string _tempRoot;
        private readonly MonoScript _markerScript;
        private static readonly char[] s_appIdSeparators = { ',', ';', '|', ' ', '\t', '\r', '\n' };

        private readonly List<SwapRecord> _swaps = new List<SwapRecord>(128);
        private readonly List<InPlaceBackup> _inPlaceBackups = new List<InPlaceBackup>(16);
        private int _prefabScanned;
        private int _prefabStripped;
        private int _entriesSwapped;
        private int _nodesRemoved;
        private int _sceneScanned;
        private int _sceneStripped;
        private int _resourcePrefabScanned;
        private int _resourcePrefabStripped;
        private SceneSetup[] _sceneSetupBeforeApply;

        private struct SwapRecord
        {
            public string groupName;
            public string originalGuid;
            public string newGuid;
            public string address;
            public List<string> labels;
        }

        private struct InPlaceBackup
        {
            public string assetPath;
            public byte[] bytes;
        }

        private TemporaryPlatformUiStripOverride(BuildContext context, AddressableAssetSettings settings, UiPlatform platform, string tempRoot, MonoScript markerScript)
        {
            _context = context;
            _settings = settings;
            _platform = platform;
            _tempRoot = tempRoot;
            _markerScript = markerScript;
        }

        internal static void Apply(BuildContext context, AddressableAssetSettings settings, UiPlatform platform)
        {
            if (context == null || settings == null) return;

            // Keep temp assets under Assets/ so Addressables can resolve them.
            var tempRoot = "Assets/Temp/BuildTool/PlatformUiStrip";
            var markerScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Src/Game/Modules/Com/Platform/PlatformUINodeVisibility.cs");
            if (markerScript == null)
            {
                context.Meta["uiStrip.enabled"] = "false";
                context.Meta["uiStrip.skipReason"] = "PlatformUINodeVisibility.cs not found (script missing).";
                return;
            }

            var impl = new TemporaryPlatformUiStripOverride(context, settings, platform, tempRoot, markerScript);
            impl.ApplyInternal();

            // Always restore & cleanup at the end of pipeline (success or failure).
            context.Finalizers.Add(ctx => impl.RestoreInternal(ctx));
        }

        private void ApplyInternal()
        {
            EnsureFolder(_tempRoot);
            EnsureFolder($"{_tempRoot}/{_platform}");

            bool assetEditingStarted = false;
            try
            {
                AssetDatabase.StartAssetEditing();
                assetEditingStarted = true;

                foreach (var group in _settings.groups)
                {
                    if (group == null) continue;

                    // NOTE: AddressableAssetGroup.entries can be ICollection in some Addressables versions.
                    var entries = group.entries;
                    if (entries == null || entries.Count == 0) continue;

                    // Copy first because we may remove entries from settings/group.
                    var snapshot = new List<AddressableAssetEntry>(entries);
                    foreach (var entry in snapshot)
                    {
                        if (entry == null) continue;

                        var assetPath = AssetDatabase.GUIDToAssetPath(entry.guid);
                        if (string.IsNullOrEmpty(assetPath)) continue;

                        // Only operate on prefabs (main use-case: UI prefabs).
                        if (!assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                            continue;

                        _prefabScanned++;

                        // Quick detect: only handle prefabs that contain PlatformUINodeVisibility (by MonoScript match).
                        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                        if (prefab == null) continue;

                        if (!ContainsMarker(prefab, _markerScript))
                            continue;

                        // Generate stripped variant prefab.
                        var strippedPath = CreateStrippedPrefabVariant(assetPath);
                        if (string.IsNullOrEmpty(strippedPath))
                            continue;

                        var newGuid = AssetDatabase.AssetPathToGUID(strippedPath);
                        if (string.IsNullOrEmpty(newGuid))
                            continue;

                        // Swap Addressables entry: keep address + labels; point to stripped prefab guid.
                        var record = new SwapRecord
                        {
                            groupName = group.Name,
                            originalGuid = entry.guid,
                            newGuid = newGuid,
                            address = entry.address,
                            labels = new List<string>(entry.labels)
                        };

                        // Remove old entry and create new entry in same group.
                        try
                        {
                            _settings.RemoveAssetEntry(entry.guid);
                        }
                        catch
                        {
                            // Some Addressables versions don't expose RemoveAssetEntry(string) publicly; fallback to group removal.
                            try { group.RemoveAssetEntry(entry); } catch { /* ignore */ }
                        }

                        var newEntry = _settings.CreateOrMoveEntry(newGuid, group, false, false);
                        if (newEntry == null)
                            continue;

                        newEntry.address = record.address;
                        if (record.labels != null)
                        {
                            for (int l = 0; l < record.labels.Count; l++)
                                newEntry.SetLabel(record.labels[l], true, true);
                        }

                        _swaps.Add(record);
                        _entriesSwapped++;
                    }
                }

                AssetDatabase.StopAssetEditing();
                assetEditingStarted = false;
                ApplyInPlaceStripForScenesAndResources();
            }
            finally
            {
                if (assetEditingStarted)
                    AssetDatabase.StopAssetEditing();
                EditorUtility.SetDirty(_settings);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                _context.Meta["uiStrip.enabled"] = "true";
                _context.Meta["uiStrip.platform"] = _platform.ToString();
                _context.Meta["uiStrip.prefabScanned"] = _prefabScanned.ToString();
                _context.Meta["uiStrip.prefabStripped"] = _prefabStripped.ToString();
                _context.Meta["uiStrip.entriesSwapped"] = _entriesSwapped.ToString();
                _context.Meta["uiStrip.nodesRemoved"] = _nodesRemoved.ToString();
                _context.Meta["uiStrip.sceneScanned"] = _sceneScanned.ToString();
                _context.Meta["uiStrip.sceneStripped"] = _sceneStripped.ToString();
                _context.Meta["uiStrip.resourcePrefabScanned"] = _resourcePrefabScanned.ToString();
                _context.Meta["uiStrip.resourcePrefabStripped"] = _resourcePrefabStripped.ToString();
                _context.Meta["uiStrip.tempRoot"] = _tempRoot;
            }
        }

        private void ApplyInPlaceStripForScenesAndResources()
        {
            ApplyBuildScenesInPlace();
            ApplyResourcesPrefabsInPlace();
        }

        private void ApplyBuildScenesInPlace()
        {
            var buildScenes = EditorBuildSettings.scenes;
            if (buildScenes == null || buildScenes.Length == 0)
                return;

            var buildAppId = ResolveBuildAppId();
            _sceneSetupBeforeApply = EditorSceneManager.GetSceneManagerSetup();

            for (int i = 0; i < buildScenes.Length; i++)
            {
                var buildScene = buildScenes[i];
                if (buildScene == null || !buildScene.enabled)
                    continue;

                var scenePath = buildScene.path;
                if (string.IsNullOrEmpty(scenePath) || !File.Exists(ToFullPath(scenePath)))
                    continue;

                _sceneScanned++;

                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!ContainsMarker(scene, _markerScript))
                    continue;

                BackupAsset(scenePath);
                int removed = StripNodesInScene(scene, _markerScript, _platform, buildAppId);
                if (removed <= 0)
                    continue;

                if (EditorSceneManager.SaveScene(scene, scenePath))
                {
                    _sceneStripped++;
                    _nodesRemoved += removed;
                }
            }
        }

        private void ApplyResourcesPrefabsInPlace()
        {
            var prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Resources" });
            if (prefabGuids == null || prefabGuids.Length == 0)
                return;

            var buildAppId = ResolveBuildAppId();
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                var guid = prefabGuids[i];
                if (string.IsNullOrEmpty(guid))
                    continue;

                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (_settings != null && _settings.FindAssetEntry(guid) != null)
                    continue;

                _resourcePrefabScanned++;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab == null || !ContainsMarker(prefab, _markerScript))
                    continue;

                BackupAsset(assetPath);

                var root = PrefabUtility.LoadPrefabContents(assetPath);
                if (root == null)
                    continue;

                try
                {
                    int removed = StripNodesInHierarchy(root, _markerScript, _platform, buildAppId);
                    if (removed <= 0)
                        continue;

                    PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                    _resourcePrefabStripped++;
                    _nodesRemoved += removed;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private string CreateStrippedPrefabVariant(string originalPrefabPath)
        {
            try
            {
                var name = Path.GetFileNameWithoutExtension(originalPrefabPath) ?? "Prefab";
                var dir = $"{_tempRoot}/{_platform}";
                var outPath = $"{dir}/{name}__strip_{_platform}.prefab";

                // Load prefab contents for safe edit.
                var root = PrefabUtility.LoadPrefabContents(originalPrefabPath);
                if (root == null)
                    return null;

                int removed = 0;
                try
                {
                    removed = StripNodesInHierarchy(root, _markerScript, _platform, ResolveBuildAppId());

                    // If nothing removed, still create a copy? no, avoid churn.
                    if (removed <= 0)
                        return null;

                    PrefabUtility.SaveAsPrefabAsset(root, outPath);
                    _prefabStripped++;
                    _nodesRemoved += removed;
                    return outPath;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            catch (Exception ex)
            {
                _context.Meta["uiStrip.error"] = ex.Message;
                return null;
            }
        }

        private string ResolveBuildAppId()
        {
            if (_context == null || _context.Config == null) return string.Empty;

            switch (_platform)
            {
                case UiPlatform.Douyin:
                    return NormalizeAppId(_context.Config.appId);
                case UiPlatform.Wechat:
                    var wechatAppId = NormalizeAppId(_context.Config.wechatAppId);
                    if (!string.IsNullOrEmpty(wechatAppId))
                        return wechatAppId;
                    return NormalizeAppId(_context.Config.appId);
                case UiPlatform.Other:
                default:
                    return string.Empty;
            }
        }

        private static int StripNodesInHierarchy(GameObject root, MonoScript markerScript, UiPlatform platform, string appId)
        {
            if (root == null) return 0;
            if (markerScript == null) return 0;

            int removed = 0;
            var toDestroy = new HashSet<GameObject>();

            // Find marker components by matching MonoScript reference (avoids direct compile-time dependency).
            var monos = root.GetComponentsInChildren<MonoBehaviour>(true);
            if (monos == null || monos.Length == 0) return 0;

            var markerBehaviours = new List<MonoBehaviour>(16);
            for (int i = 0; i < monos.Length; i++)
            {
                var mb = monos[i];
                if (mb == null) continue;
                if (IsMarkerComponent(mb, markerScript))
                    markerBehaviours.Add(mb);
            }
            if (markerBehaviours.Count == 0) return 0;

            // Collect nodes that should be removed on this platform, by reading serialized entries list.
            for (int i = 0; i < markerBehaviours.Count; i++)
            {
                var mb = markerBehaviours[i];
                var so = new SerializedObject(mb);
                var entriesProp = so.FindProperty("entries");
                if (entriesProp == null || !entriesProp.isArray) continue;

                for (int e = 0; e < entriesProp.arraySize; e++)
                {
                    var ent = entriesProp.GetArrayElementAtIndex(e);
                    if (ent == null) continue;

                    var nodeProp = ent.FindPropertyRelative("node");
                    if (nodeProp == null) continue;
                    var nodeObj = nodeProp.objectReferenceValue as GameObject;
                    if (nodeObj == null) continue;

                    var active = ReadActiveFlag(ent, platform, appId);
                    if (!active)
                        toDestroy.Add(nodeObj);
                }
            }

            // Destroy collected nodes (avoid double-destroy).
            foreach (var go in toDestroy)
            {
                if (go == null) continue;
                // Only destroy objects that are part of this prefab contents.
                if (go.scene != root.scene) continue;
                UnityEngine.Object.DestroyImmediate(go);
                removed++;
            }

            // Optional: remove the marker components themselves to avoid runtime work in stripped variant.
            for (int i = 0; i < markerBehaviours.Count; i++)
                if (markerBehaviours[i] != null)
                    UnityEngine.Object.DestroyImmediate(markerBehaviours[i]);

            return removed;
        }

        private static bool ContainsMarker(GameObject prefabAsset, MonoScript markerScript)
        {
            if (prefabAsset == null || markerScript == null) return false;
            var monos = prefabAsset.GetComponentsInChildren<MonoBehaviour>(true);
            if (monos == null || monos.Length == 0) return false;
            for (int i = 0; i < monos.Length; i++)
            {
                var mb = monos[i];
                if (mb == null) continue;
                if (IsMarkerComponent(mb, markerScript))
                    return true;
            }
            return false;
        }

        private static bool ContainsMarker(UnityEngine.SceneManagement.Scene scene, MonoScript markerScript)
        {
            if (!scene.IsValid() || markerScript == null)
                return false;

            var roots = scene.GetRootGameObjects();
            if (roots == null || roots.Length == 0)
                return false;

            for (int i = 0; i < roots.Length; i++)
            {
                if (ContainsMarker(roots[i], markerScript))
                    return true;
            }

            return false;
        }

        private static int StripNodesInScene(UnityEngine.SceneManagement.Scene scene, MonoScript markerScript, UiPlatform platform, string appId)
        {
            if (!scene.IsValid() || markerScript == null)
                return 0;

            int removed = 0;
            var roots = scene.GetRootGameObjects();
            if (roots == null || roots.Length == 0)
                return 0;

            for (int i = 0; i < roots.Length; i++)
                removed += StripNodesInHierarchy(roots[i], markerScript, platform, appId);

            return removed;
        }

        private static bool IsMarkerComponent(MonoBehaviour mb, MonoScript markerScript)
        {
            try
            {
                var so = new SerializedObject(mb);
                var sp = so.FindProperty("m_Script");
                return sp != null && sp.objectReferenceValue == markerScript;
            }
            catch
            {
                return false;
            }
        }

        private static bool ReadActiveFlag(SerializedProperty entryProp, UiPlatform platform, string appId)
        {
            // 统一规则模型：
            // 1) 优先读取单条规则（平台 + 可选 AppId）
            // 2) 若未启用单条规则，则兼容旧版多规则列表
            // 3) 最后回退 defaultActive（旧模型回退 activeOn*）
            bool defaultActive = ReadEntryDefaultActive(entryProp, platform);

            var normalizedAppId = NormalizeAppId(appId);
            if (TryReadRule(entryProp, platform, normalizedAppId, out var hasPlatformRule, out var activeByRule))
                return activeByRule;

            // 构建参数缺失 AppId 时，若该平台配置了 AppId 细分规则，则保守保留节点避免误剥离。
            if (hasPlatformRule && string.IsNullOrEmpty(normalizedAppId))
                return true;

            return defaultActive;
        }

        private static bool ReadEntryDefaultActive(SerializedProperty entryProp, UiPlatform platform)
        {
            // 新模型：defaultActive
            var defaultActiveProp = entryProp.FindPropertyRelative("defaultActive");
            if (defaultActiveProp != null && defaultActiveProp.propertyType == SerializedPropertyType.Boolean)
                return defaultActiveProp.boolValue;

            // 兼容旧模型：legacyActiveOn*（重命名后）/ activeOn*（重命名前）
            string[] legacyFields;
            switch (platform)
            {
                case UiPlatform.Douyin:
                    legacyFields = new[] { "legacyActiveOnDouyin", "activeOnDouyin" };
                    break;
                case UiPlatform.Wechat:
                    legacyFields = new[] { "legacyActiveOnWechat", "activeOnWechat" };
                    break;
                case UiPlatform.Other:
                default:
                    legacyFields = new[] { "legacyActiveOnOther", "activeOnOther" };
                    break;
            }

            for (int i = 0; i < legacyFields.Length; i++)
            {
                var legacyProp = entryProp.FindPropertyRelative(legacyFields[i]);
                if (legacyProp != null && legacyProp.propertyType == SerializedPropertyType.Boolean)
                    return legacyProp.boolValue;
            }

            return true;
        }

        private static bool TryReadRule(
            SerializedProperty entryProp,
            UiPlatform platform,
            string normalizedAppId,
            out bool hasPlatformRule,
            out bool active)
        {
            hasPlatformRule = false;
            active = false;

            bool singleMatched = TryReadSingleRule(
                entryProp, platform, normalizedAppId,
                out var hasSinglePlatformRule, out var activeBySingleRule);
            hasPlatformRule = hasSinglePlatformRule;
            if (singleMatched)
            {
                active = activeBySingleRule;
                return true;
            }

            // 显式启用单条规则后，不再回退旧版多规则列表。
            var enableRuleProp = entryProp.FindPropertyRelative("enableRule");
            if (enableRuleProp != null &&
                enableRuleProp.propertyType == SerializedPropertyType.Boolean &&
                enableRuleProp.boolValue)
            {
                return false;
            }

            bool legacyMatched = TryReadLegacyRules(
                entryProp, platform, normalizedAppId,
                out var hasLegacyPlatformRule, out var activeByLegacyRule);
            hasPlatformRule = hasPlatformRule || hasLegacyPlatformRule;
            if (legacyMatched)
            {
                active = activeByLegacyRule;
                return true;
            }

            return false;
        }

        private static bool TryReadSingleRule(
            SerializedProperty entryProp,
            UiPlatform platform,
            string normalizedAppId,
            out bool hasPlatformRule,
            out bool active)
        {
            hasPlatformRule = false;
            active = false;

            var enableRuleProp = entryProp.FindPropertyRelative("enableRule");
            if (enableRuleProp == null ||
                enableRuleProp.propertyType != SerializedPropertyType.Boolean ||
                !enableRuleProp.boolValue)
            {
                return false;
            }

            var ruleProp = entryProp.FindPropertyRelative("rule");
            if (ruleProp == null) return false;

            var platformProp = ruleProp.FindPropertyRelative("platform");
            if (platformProp == null) return false;
            int rulePlatform = platformProp.propertyType == SerializedPropertyType.Enum
                ? platformProp.enumValueIndex
                : platformProp.intValue;
            if (rulePlatform != (int)platform) return false;

            hasPlatformRule = true;
            var appIdsProp = ruleProp.FindPropertyRelative("appIds");
            string ruleAppIds = NormalizeAppId(appIdsProp == null ? string.Empty : appIdsProp.stringValue);
            if (string.IsNullOrEmpty(ruleAppIds))
            {
                active = ReadRuleActive(ruleProp);
                return true;
            }

            if (string.IsNullOrEmpty(normalizedAppId)) return false;
            if (!ContainsAppId(ruleAppIds, normalizedAppId)) return false;

            active = ReadRuleActive(ruleProp);
            return true;
        }

        private static bool TryReadLegacyRules(
            SerializedProperty entryProp,
            UiPlatform platform,
            string normalizedAppId,
            out bool hasPlatformRule,
            out bool active)
        {
            hasPlatformRule = false;
            active = false;

            // 兼容旧模型字段名：legacyRules / rules / appIdRules
            var rulesProp = entryProp.FindPropertyRelative("legacyRules");
            if (rulesProp == null)
                rulesProp = entryProp.FindPropertyRelative("rules");
            if (rulesProp == null)
                rulesProp = entryProp.FindPropertyRelative("appIdRules");
            if (rulesProp == null || !rulesProp.isArray || rulesProp.arraySize <= 0)
                return false;

            bool hasPlatformOnlyRule = false;
            bool platformOnlyActive = false;
            bool hasAppId = !string.IsNullOrEmpty(normalizedAppId);

            for (int i = 0; i < rulesProp.arraySize; i++)
            {
                var ruleProp = rulesProp.GetArrayElementAtIndex(i);
                if (ruleProp == null) continue;

                var platformProp = ruleProp.FindPropertyRelative("platform");
                if (platformProp == null) continue;
                int rulePlatform = platformProp.propertyType == SerializedPropertyType.Enum
                    ? platformProp.enumValueIndex
                    : platformProp.intValue;
                if (rulePlatform != (int)platform) continue;

                hasPlatformRule = true;
                var appIdsProp = ruleProp.FindPropertyRelative("appIds");
                string ruleAppIds = NormalizeAppId(appIdsProp == null ? string.Empty : appIdsProp.stringValue);
                if (string.IsNullOrEmpty(ruleAppIds))
                {
                    if (!hasPlatformOnlyRule)
                    {
                        hasPlatformOnlyRule = true;
                        platformOnlyActive = ReadRuleActive(ruleProp);
                    }
                    continue;
                }

                if (!hasAppId) continue;
                if (!ContainsAppId(ruleAppIds, normalizedAppId)) continue;

                active = ReadRuleActive(ruleProp);
                return true;
            }

            if (hasPlatformOnlyRule)
            {
                active = platformOnlyActive;
                return true;
            }

            return false;
        }

        private static bool ReadRuleActive(SerializedProperty ruleProp)
        {
            var activeProp = ruleProp.FindPropertyRelative("active");
            if (activeProp == null || activeProp.propertyType != SerializedPropertyType.Boolean)
                return true;
            return activeProp.boolValue;
        }

        private static bool ContainsAppId(string ruleAppIds, string appId)
        {
            if (string.IsNullOrEmpty(ruleAppIds) || string.IsNullOrEmpty(appId)) return false;

            var tokens = ruleAppIds.Split(s_appIdSeparators, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (string.Equals(NormalizeAppId(tokens[i]), appId, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static string NormalizeAppId(string appId)
        {
            if (string.IsNullOrEmpty(appId)) return string.Empty;
            return appId.Trim().Trim('"', '\'');
        }

        private void RestoreInternal(BuildContext ctx)
        {
            bool assetEditingStarted = false;
            try
            {
                if (_settings == null)
                    return;

                if (_swaps.Count == 0)
                    return;

                AssetDatabase.StartAssetEditing();
                assetEditingStarted = true;

                // Restore in reverse order.
                for (int i = _swaps.Count - 1; i >= 0; i--)
                {
                    var r = _swaps[i];
                    var group = _settings.FindGroup(r.groupName);
                    if (group == null) continue;

                    // Remove stripped entry (best-effort).
                    try
                    {
                        _settings.RemoveAssetEntry(r.newGuid);
                    }
                    catch
                    {
                        // ignore
                    }

                    var oldEntry = _settings.CreateOrMoveEntry(r.originalGuid, group, false, false);
                    if (oldEntry == null) continue;
                    oldEntry.address = r.address;
                    if (r.labels != null)
                    {
                        for (int l = 0; l < r.labels.Count; l++)
                            oldEntry.SetLabel(r.labels[l], true, true);
                    }
                }
            }
            catch (Exception ex)
            {
                if (ctx != null)
                    ctx.Meta["uiStrip.restoreError"] = ex.Message;
            }
            finally
            {
                if (assetEditingStarted)
                    AssetDatabase.StopAssetEditing();
                try
                {
                    EditorUtility.SetDirty(_settings);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                }
                catch
                {
                    // ignore
                }

                TryDeleteTempAssets(ctx);
                RestoreInPlaceAssets(ctx);
                if (ctx != null)
                    ctx.Meta["uiStrip.restored"] = _swaps.Count.ToString();
            }
        }

        private void RestoreInPlaceAssets(BuildContext ctx)
        {
            if (_inPlaceBackups.Count == 0)
                return;

            try
            {
                for (int i = _inPlaceBackups.Count - 1; i >= 0; i--)
                {
                    var backup = _inPlaceBackups[i];
                    var fullPath = ToFullPath(backup.assetPath);
                    if (string.IsNullOrEmpty(fullPath))
                        continue;

                    Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? _context.ProjectPath);
                    File.WriteAllBytes(fullPath, backup.bytes);
                }

                AssetDatabase.Refresh();

                if (_sceneSetupBeforeApply != null && _sceneSetupBeforeApply.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(_sceneSetupBeforeApply);

                if (ctx != null)
                {
                    ctx.Meta["uiStrip.inPlaceRestored"] = _inPlaceBackups.Count.ToString();
                    ctx.Meta["uiStrip.sceneSetupRestored"] = (_sceneSetupBeforeApply != null && _sceneSetupBeforeApply.Length > 0) ? "true" : "false";
                }
            }
            catch (Exception ex)
            {
                if (ctx != null)
                    ctx.Meta["uiStrip.inPlaceRestoreError"] = ex.Message;
            }
        }

        private void TryDeleteTempAssets(BuildContext ctx)
        {
            try
            {
                // Delete whole temp root (created under Assets/).
                if (AssetDatabase.IsValidFolder(_tempRoot))
                {
                    AssetDatabase.DeleteAsset(_tempRoot);
                    AssetDatabase.Refresh();
                }
                if (ctx != null)
                    ctx.Meta["uiStrip.tempCleanup"] = "ok";
            }
            catch (Exception ex)
            {
                if (ctx != null)
                {
                    ctx.Meta["uiStrip.tempCleanup"] = "failed";
                    ctx.Meta["uiStrip.tempCleanupError"] = ex.Message;
                }
            }
        }

        private void BackupAsset(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            for (int i = 0; i < _inPlaceBackups.Count; i++)
            {
                if (string.Equals(_inPlaceBackups[i].assetPath, assetPath, StringComparison.OrdinalIgnoreCase))
                    return;
            }

            var fullPath = ToFullPath(assetPath);
            if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                return;

            _inPlaceBackups.Add(new InPlaceBackup
            {
                assetPath = assetPath,
                bytes = File.ReadAllBytes(fullPath)
            });
        }

        private string ToFullPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || _context == null || string.IsNullOrEmpty(_context.ProjectPath))
                return string.Empty;

            var relativePath = assetPath.Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(_context.ProjectPath, relativePath);
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (string.IsNullOrEmpty(assetFolder)) return;
            assetFolder = assetFolder.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(assetFolder)) return;

            var parts = assetFolder.Split('/');
            if (parts.Length == 0 || parts[0] != "Assets") return;

            var cur = "Assets";
            for (int i = 1; i < parts.Length; i++)
            {
                var next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}

