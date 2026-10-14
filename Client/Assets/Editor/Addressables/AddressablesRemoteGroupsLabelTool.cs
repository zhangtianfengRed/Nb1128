using System;
using System.Collections.Generic;
using UnityEditor.AddressableAssets.Build.AnalyzeRules;
using UnityEditor.AddressableAssets.Build;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

/// <summary>
/// Addressables 自动化设置工具：
/// 0. 自动跑并修复重复依赖（Addressables Analyze: Check Duplicate Bundle Dependencies）
/// 1. 给 Remote（CDN）组批量打 Label（用于 Loading 阶段“全量预下载但不加载”）
/// 2. 将目标组设置为 Remote（BuildPath/LoadPath 指向 Remote.* Profile 变量）
/// 3. 设置 BundledAssetGroupSchema 的重试次数（RetryCount）
/// </summary>
public sealed class AddressablesRemoteGroupsLabelTool : EditorWindow
{
    private const string DuplicateAssetIsolationGroupName = "Duplicate Asset Isolation";
    private const string DefaultLabel = "cdn_all";
    private const string LabelPrefKey = "AddressablesRemoteGroupsLabelTool.Label";
    private const string LabelSubAssetsPrefKey = "AddressablesRemoteGroupsLabelTool.LabelSubAssets";
    private const string AlsoMatchHttpLoadPathPrefKey = "AddressablesRemoteGroupsLabelTool.AlsoMatchHttpLoadPath";
    private const string FixDupesPrefKey = "AddressablesRemoteGroupsLabelTool.FixDupes";
    private const string SetGroupsRemotePrefKey = "AddressablesRemoteGroupsLabelTool.SetGroupsRemote";
    private const string TargetGroupsPrefKey = "AddressablesRemoteGroupsLabelTool.TargetGroups";
    private const string SetRetryPrefKey = "AddressablesRemoteGroupsLabelTool.SetRetry";
    private const string RetryCountPrefKey = "AddressablesRemoteGroupsLabelTool.RetryCount";
    private const string SetTimeoutPrefKey = "AddressablesRemoteGroupsLabelTool.SetTimeout";
    private const string TimeoutSecondsPrefKey = "AddressablesRemoteGroupsLabelTool.TimeoutSeconds";

    private const int DefaultRetryCount = 5;
    private const int DefaultTimeoutSeconds = 15;

    [SerializeField] private string _label = DefaultLabel;
    [SerializeField] private bool _labelSubAssets = true;
    [SerializeField] private bool _alsoMatchHttpLoadPath = true;

    [SerializeField] private bool _fixDuplicateBundleDependencies = true;
    [SerializeField] private bool _setTargetGroupsToRemote = true;
    [SerializeField] private string _targetGroupNameContains = ""; // empty = all bundled groups
    [SerializeField] private bool _setRetryCount = true;
    [SerializeField] private int _retryCount = DefaultRetryCount;
    [SerializeField] private bool _setTimeoutSeconds = true;
    [SerializeField] private int _timeoutSeconds = DefaultTimeoutSeconds;

    [MenuItem("Tools/Addressables/Auto Setup (FixDupes+Remote+Label+Retry)...")]
    public static void Open()
    {
        var w = GetWindow<AddressablesRemoteGroupsLabelTool>(true, "Addressables Auto Setup Tool");
        w.minSize = new Vector2(560, 420);
        w.Show();
    }

    private void OnEnable()
    {
        _label = EditorPrefs.GetString(LabelPrefKey, DefaultLabel);
        _labelSubAssets = EditorPrefs.GetBool(LabelSubAssetsPrefKey, true);
        _alsoMatchHttpLoadPath = EditorPrefs.GetBool(AlsoMatchHttpLoadPathPrefKey, true);
        _fixDuplicateBundleDependencies = EditorPrefs.GetBool(FixDupesPrefKey, true);
        _setTargetGroupsToRemote = EditorPrefs.GetBool(SetGroupsRemotePrefKey, true);
        _targetGroupNameContains = EditorPrefs.GetString(TargetGroupsPrefKey, "");
        _setRetryCount = EditorPrefs.GetBool(SetRetryPrefKey, true);
        _retryCount = EditorPrefs.GetInt(RetryCountPrefKey, DefaultRetryCount);
        _setTimeoutSeconds = EditorPrefs.GetBool(SetTimeoutPrefKey, true);
        _timeoutSeconds = EditorPrefs.GetInt(TimeoutSecondsPrefKey, DefaultTimeoutSeconds);
    }

    private void OnGUI()
    {
        GUILayout.Space(8);
        EditorGUILayout.HelpBox(
            "一键自动化：先用 Addressables Analyze 修复重复依赖，再按规则批量设置 Remote/Label/RetryCount/Timeout。\n\n" +
            "注意：Analyze 的“Duplicate Bundle Dependencies”修复会创建一个新组并搬运隐式依赖；" +
            "对某些多对象资源（例如同一个 FBX 被不同组引用不同子对象）可能并不适用，请自行评估。",
            MessageType.Info);

        GUILayout.Space(6);
        EditorGUILayout.LabelField("0) Analyze (Unity 自带)", EditorStyles.boldLabel);
        _fixDuplicateBundleDependencies = EditorGUILayout.ToggleLeft("自动跑并修复：Check Duplicate Bundle Dependencies", _fixDuplicateBundleDependencies);
        GUILayout.Space(6);

        EditorGUILayout.LabelField("2) Groups -> Remote（CDN）", EditorStyles.boldLabel);
        _setTargetGroupsToRemote = EditorGUILayout.ToggleLeft("将目标 Bundled 组的 BuildPath/LoadPath 切到 Remote.*", _setTargetGroupsToRemote);
        using (new EditorGUI.DisabledScope(!_setTargetGroupsToRemote))
        {
            _targetGroupNameContains = EditorGUILayout.TextField(
                new GUIContent("仅处理组名包含（可空）", "留空表示处理所有包含 BundledAssetGroupSchema 的组；填写后仅匹配包含该字符串的组名。"),
                _targetGroupNameContains ?? string.Empty);
        }
        GUILayout.Space(6);

        EditorGUILayout.LabelField("3) Retry/Timeout", EditorStyles.boldLabel);
        _setRetryCount = EditorGUILayout.ToggleLeft("设置所有 BundledAssetGroupSchema 的 RetryCount", _setRetryCount);
        using (new EditorGUI.DisabledScope(!_setRetryCount))
        {
            _retryCount = EditorGUILayout.IntField(new GUIContent("RetryCount", "建议 2~5。过大可能导致长时间卡在失败重试中。"), _retryCount);
        }
        _setTimeoutSeconds = EditorGUILayout.ToggleLeft("设置所有 BundledAssetGroupSchema 的 Request Timeout", _setTimeoutSeconds);
        using (new EditorGUI.DisabledScope(!_setTimeoutSeconds))
        {
            _timeoutSeconds = EditorGUILayout.IntField(new GUIContent("Timeout (s)", "建议 10~30。0 表示不设置超时。"), _timeoutSeconds);
        }
        GUILayout.Space(6);

        EditorGUILayout.LabelField("1) Label（用于全量预下载）", EditorStyles.boldLabel);
        _label = EditorGUILayout.TextField(new GUIContent("Label", "建议用一个全量 label，例如 cdn_all"), _label);
        _labelSubAssets = EditorGUILayout.ToggleLeft("同时给 Folder Entry 的 SubAssets 打标（更稳）", _labelSubAssets);
        _alsoMatchHttpLoadPath = EditorGUILayout.ToggleLeft("额外把 LoadPath 解析为 http/https 的组也视为 Remote（兼容自定义 Profile 变量）", _alsoMatchHttpLoadPath);

        GUILayout.FlexibleSpace();

        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Run Addressables Auto Setup", GUILayout.Width(240), GUILayout.Height(36)))
            {
                Apply();
            }
        }

        GUILayout.Space(8);
    }

    private void Apply()
    {
        _label = (_label ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(_label))
        {
            EditorUtility.DisplayDialog("Addressables", "Label 不能为空。", "OK");
            return;
        }
        if (_setRetryCount && _retryCount < 0)
        {
            EditorUtility.DisplayDialog("Addressables", "RetryCount 不能小于 0。", "OK");
            return;
        }
        if (_setTimeoutSeconds && _timeoutSeconds < 0)
        {
            EditorUtility.DisplayDialog("Addressables", "Timeout 不能小于 0。", "OK");
            return;
        }

        EditorPrefs.SetString(LabelPrefKey, _label);
        EditorPrefs.SetBool(LabelSubAssetsPrefKey, _labelSubAssets);
        EditorPrefs.SetBool(AlsoMatchHttpLoadPathPrefKey, _alsoMatchHttpLoadPath);
        EditorPrefs.SetBool(FixDupesPrefKey, _fixDuplicateBundleDependencies);
        EditorPrefs.SetBool(SetGroupsRemotePrefKey, _setTargetGroupsToRemote);
        EditorPrefs.SetString(TargetGroupsPrefKey, _targetGroupNameContains ?? string.Empty);
        EditorPrefs.SetBool(SetRetryPrefKey, _setRetryCount);
        EditorPrefs.SetInt(RetryCountPrefKey, _retryCount);
        EditorPrefs.SetBool(SetTimeoutPrefKey, _setTimeoutSeconds);
        EditorPrefs.SetInt(TimeoutSecondsPrefKey, _timeoutSeconds);

        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
        {
            EditorUtility.DisplayDialog("Addressables", "未找到 AddressableAssetSettings（AddressableAssetSettingsDefaultObject.Settings 为 null）。", "OK");
            return;
        }

        try
        {
            EditorUtility.DisplayProgressBar("Addressables", "Preparing...", 0f);

            // 0) Fix duplicates (Unity built-in Analyze rule)
            if (_fixDuplicateBundleDependencies)
            {
                if (EditorUtility.DisplayDialog(
                        "Addressables",
                        "将执行 Analyze: Check Duplicate Bundle Dependencies 的 Fix。\n\n" +
                        "它会创建一个新组并搬运部分隐式依赖以消除重复打包。\n" +
                        "如果项目有“同一 FBX 不同组引用不同子对象”的情况，Fix 可能并不合适。\n\n" +
                        "是否继续？",
                        "Continue",
                        "Skip"))
                {
                    // 清理上一次 Analyze 自动生成的组，避免重复堆积
                    RemovePreviousDuplicateIsolationGroup(settings);
                    EditorUtility.DisplayProgressBar("Addressables", "Analyze: Checking duplicate bundle dependencies...", 0.05f);
                    var rule = new CheckBundleDupeDependencies();
                    rule.RefreshAnalysis(settings);
                    EditorUtility.DisplayProgressBar("Addressables", "Analyze: Fixing duplicate bundle dependencies...", 0.15f);
                    rule.FixIssues(settings);
                }
            }

            // 2) Set groups remote (before labeling, so newly created groups can be considered)
            if (_setTargetGroupsToRemote)
            {
                EditorUtility.DisplayProgressBar("Addressables", "Setting target groups to Remote.* ...", 0.25f);
                SetTargetBundledGroupsToRemote(settings, _targetGroupNameContains);
            }

            // 3) Retry count
            if (_setRetryCount)
            {
                EditorUtility.DisplayProgressBar("Addressables", $"Setting RetryCount = {_retryCount} ...", 0.55f);
                SetAllBundledSchemasRetryCount(settings, _retryCount);
            }
            if (_setTimeoutSeconds)
            {
                EditorUtility.DisplayProgressBar("Addressables", $"Setting Timeout = {_timeoutSeconds}s ...", 0.62f);
                SetAllBundledSchemasTimeout(settings, _timeoutSeconds);
            }

            // 1) Label remote groups
            EditorUtility.DisplayProgressBar("Addressables", $"Applying label '{_label}' ...", 0.75f);
            EnsureLabel(settings, _label);

            // Remote 变量 id（用于精准判断 Remote 组）
            // 注意：Addressables 某些版本里 GetVariableId 是 internal，这里用公开 API GetProfileDataByName。
            var remoteBuildProfile = settings.profileSettings.GetProfileDataByName(AddressableAssetSettings.kRemoteBuildPath);
            var remoteLoadProfile = settings.profileSettings.GetProfileDataByName(AddressableAssetSettings.kRemoteLoadPath);
            string remoteBuildId = remoteBuildProfile != null ? remoteBuildProfile.Id : null;
            string remoteLoadId = remoteLoadProfile != null ? remoteLoadProfile.Id : null;

            int remoteGroups = 0;
            int entriesVisited = 0;
            int entriesChanged = 0;

            foreach (var group in settings.groups)
            {
                if (group == null) continue;

                var schema = group.GetSchema<BundledAssetGroupSchema>();
                if (schema == null) continue; // 非 bundle 组（例如 player data）不处理

                bool matchesRemoteVar =
                    (!string.IsNullOrEmpty(remoteBuildId) && schema.BuildPath != null && schema.BuildPath.GetValue(settings) != null && schema.BuildPath.Id == remoteBuildId) ||
                    (!string.IsNullOrEmpty(remoteLoadId) && schema.LoadPath != null && schema.LoadPath.GetValue(settings) != null && schema.LoadPath.Id == remoteLoadId);

                bool matchesHttp =
                    _alsoMatchHttpLoadPath &&
                    schema.LoadPath != null &&
                    IsHttpUrl(schema.LoadPath.GetValue(settings));

                if (!matchesRemoteVar && !matchesHttp)
                    continue;

                remoteGroups++;

                bool groupChanged = false;
                foreach (var entry in group.entries)
                {
                    if (entry == null) continue;

                    entriesVisited++;
                    if (entry.SetLabel(_label, true, true))
                    {
                        entriesChanged++;
                        groupChanged = true;
                    }

                    if (_labelSubAssets && entry.SubAssets != null && entry.SubAssets.Count > 0)
                    {
                        foreach (var sub in entry.SubAssets)
                        {
                            if (sub == null) continue;
                            entriesVisited++;
                            if (sub.SetLabel(_label, true, true))
                            {
                                entriesChanged++;
                                groupChanged = true;
                            }
                        }
                    }
                }

                if (groupChanged)
                {
                    settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryModified, group, true);
                }
            }

            EditorUtility.DisplayProgressBar("Addressables", "Saving assets...", 0.95f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[AddressablesRemoteGroupsLabelTool] Done. label='{_label}'");
            EditorUtility.DisplayDialog("Addressables",
                $"完成。\n\n" +
                $"Fix Dupes: {_fixDuplicateBundleDependencies}\n" +
                $"Set Groups Remote: {_setTargetGroupsToRemote} (filter='{_targetGroupNameContains}')\n" +
                $"Set RetryCount: {_setRetryCount} (value={_retryCount})\n" +
                $"Set Timeout: {_setTimeoutSeconds} (value={_timeoutSeconds}s)\n\n" +
                $"Label: {_label}",
                "OK");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorUtility.DisplayDialog("Addressables", "执行失败，详情请看 Console。", "OK");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    private static void EnsureLabel(AddressableAssetSettings settings, string label)
    {
        if (!settings.GetLabels().Contains(label))
            settings.AddLabel(label);
    }

    private static void RemovePreviousDuplicateIsolationGroup(AddressableAssetSettings settings)
    {
        if (settings == null) return;

        AddressableAssetGroup target = settings.FindGroup(DuplicateAssetIsolationGroupName);
        if (target == null)
        {
            foreach (var g in settings.groups)
            {
                if (g == null || string.IsNullOrEmpty(g.Name)) continue;
                if (g.Name.IndexOf(DuplicateAssetIsolationGroupName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    target = g;
                    break;
                }
            }
        }

        if (target == null) return;

        var schemaPaths = new List<string>();
        foreach (var schema in target.Schemas)
        {
            if (schema == null) continue;
            string path = AssetDatabase.GetAssetPath(schema);
            if (!string.IsNullOrEmpty(path)) schemaPaths.Add(path);
        }

        string groupPath = AssetDatabase.GetAssetPath(target);

        settings.RemoveGroup(target);
        EditorUtility.SetDirty(settings);

        if (!string.IsNullOrEmpty(groupPath))
        {
            AssetDatabase.DeleteAsset(groupPath);
        }
        for (int i = 0; i < schemaPaths.Count; i++)
        {
            AssetDatabase.DeleteAsset(schemaPaths[i]);
        }

        Debug.Log($"[Addressables] Removed previous analyze group: {DuplicateAssetIsolationGroupName}");
    }

    private static void SetTargetBundledGroupsToRemote(AddressableAssetSettings settings, string groupNameContains)
    {
        if (settings == null) return;
        string filter = (groupNameContains ?? string.Empty).Trim();
        bool useFilter = !string.IsNullOrEmpty(filter);

        int visited = 0;
        int changed = 0;

        foreach (var group in settings.groups)
        {
            if (group == null) continue;
            if (useFilter && (group.Name == null || group.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0))
                continue;

            var bundled = group.GetSchema<BundledAssetGroupSchema>();
            if (bundled == null) continue;

            visited++;
            bool dirty = false;

            if (bundled.BuildPath != null && bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath))
                dirty = true;
            if (bundled.LoadPath != null && bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath))
                dirty = true;

            if (dirty)
            {
                changed++;
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupSchemaModified, group, true);
            }
        }

        Debug.Log($"[AddressablesRemoteGroupsLabelTool] SetGroupsRemote done. visited={visited}, changed={changed}, filter='{filter}'");
    }

    private static void SetAllBundledSchemasRetryCount(AddressableAssetSettings settings, int retryCount)
    {
        // 这里沿用 AddressablesRetryCountTool 的思路：扫描所有 schema 资产（包含模板 sub-assets）并修改。
        int visited = 0;
        int changed = 0;
        int unsupported = 0;

        string[] schemaGuids = AssetDatabase.FindAssets("t:BundledAssetGroupSchema");
        foreach (var guid in schemaGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var schema = AssetDatabase.LoadAssetAtPath<BundledAssetGroupSchema>(path);
            if (schema == null) continue;

            visited++;
            if (TrySetRetryCount(schema, retryCount, out bool didChange, out bool isUnsupported))
            {
                if (didChange)
                {
                    changed++;
                    EditorUtility.SetDirty(schema);
                }
            }
            else if (isUnsupported)
            {
                unsupported++;
            }
        }

        // Templates may contain schemas as sub-assets.
        const string templatesRoot = "Assets/AddressableAssetsData/AssetGroupTemplates";
        if (AssetDatabase.IsValidFolder(templatesRoot))
        {
            string[] templateRootGuids = AssetDatabase.FindAssets("t:Object", new[] { templatesRoot });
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

                    visited++;
                    if (TrySetRetryCount(schema, retryCount, out bool didChange, out bool isUnsupported))
                    {
                        if (didChange)
                        {
                            changed++;
                            EditorUtility.SetDirty(schema);
                        }
                    }
                    else if (isUnsupported)
                    {
                        unsupported++;
                    }
                }
            }
        }

        if (settings != null)
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);

        Debug.Log($"[AddressablesRemoteGroupsLabelTool] SetRetryCount done. target={retryCount}, visited={visited}, changed={changed}, unsupported={unsupported}");
    }

    private static void SetAllBundledSchemasTimeout(AddressableAssetSettings settings, int timeoutSeconds)
    {
        int visited = 0;
        int changed = 0;
        int unsupported = 0;

        string[] schemaGuids = AssetDatabase.FindAssets("t:BundledAssetGroupSchema");
        foreach (var guid in schemaGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var schema = AssetDatabase.LoadAssetAtPath<BundledAssetGroupSchema>(path);
            if (schema == null) continue;

            visited++;
            if (TrySetTimeout(schema, timeoutSeconds, out bool didChange, out bool isUnsupported))
            {
                if (didChange)
                {
                    changed++;
                    EditorUtility.SetDirty(schema);
                }
            }
            else if (isUnsupported)
            {
                unsupported++;
            }
        }

        const string templatesRoot = "Assets/AddressableAssetsData/AssetGroupTemplates";
        if (AssetDatabase.IsValidFolder(templatesRoot))
        {
            string[] templateRootGuids = AssetDatabase.FindAssets("t:Object", new[] { templatesRoot });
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

                    visited++;
                    if (TrySetTimeout(schema, timeoutSeconds, out bool didChange, out bool isUnsupported))
                    {
                        if (didChange)
                        {
                            changed++;
                            EditorUtility.SetDirty(schema);
                        }
                    }
                    else if (isUnsupported)
                    {
                        unsupported++;
                    }
                }
            }
        }

        if (settings != null)
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);

        Debug.Log($"[AddressablesRemoteGroupsLabelTool] SetTimeout done. target={timeoutSeconds}s, visited={visited}, changed={changed}, unsupported={unsupported}");
    }

    private static bool TrySetRetryCount(BundledAssetGroupSchema schema, int retryCount, out bool changed, out bool unsupported)
    {
        changed = false;
        unsupported = false;
        if (schema == null)
        {
            unsupported = true;
            return false;
        }

        var t = schema.GetType();

        // Newer/alternate versions may expose a property.
        var prop = t.GetProperty("RetryCount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(int))
        {
            int old = (int)prop.GetValue(schema, null);
            if (old != retryCount)
            {
                prop.SetValue(schema, retryCount, null);
                changed = true;
            }
            return true;
        }

        // Common serialized field name seen in schema YAML: m_RetryCount
        var field = t.GetField("m_RetryCount", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (field != null && field.FieldType == typeof(int))
        {
            int old = (int)field.GetValue(schema);
            if (old != retryCount)
            {
                field.SetValue(schema, retryCount);
                changed = true;
            }
            return true;
        }

        unsupported = true;
        Debug.LogWarning($"[AddressablesRemoteGroupsLabelTool] Unsupported BundledAssetGroupSchema RetryCount field/property. type={t.FullName}, asset='{AssetDatabase.GetAssetPath(schema)}'");
        return false;
    }

    private static bool TrySetTimeout(BundledAssetGroupSchema schema, int timeoutSeconds, out bool changed, out bool unsupported)
    {
        changed = false;
        unsupported = false;
        if (schema == null)
        {
            unsupported = true;
            return false;
        }

        var t = schema.GetType();

        var prop = t.GetProperty("Timeout", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(int))
        {
            int old = (int)prop.GetValue(schema, null);
            if (old != timeoutSeconds)
            {
                prop.SetValue(schema, timeoutSeconds, null);
                changed = true;
            }
            return true;
        }

        var field = t.GetField("m_Timeout", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                    ?? t.GetField("m_timeout", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        if (field != null && field.FieldType == typeof(int))
        {
            int old = (int)field.GetValue(schema);
            if (old != timeoutSeconds)
            {
                field.SetValue(schema, timeoutSeconds);
                changed = true;
            }
            return true;
        }

        unsupported = true;
        Debug.LogWarning($"[AddressablesRemoteGroupsLabelTool] Unsupported BundledAssetGroupSchema Timeout field/property. type={t.FullName}, asset='{AssetDatabase.GetAssetPath(schema)}'");
        return false;
    }

    private static bool IsHttpUrl(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        return s.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               s.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }
}

