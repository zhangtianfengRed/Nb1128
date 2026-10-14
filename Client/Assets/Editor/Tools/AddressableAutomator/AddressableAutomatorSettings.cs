using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace AddressableAutomator
{
    [CreateAssetMenu(fileName = "AddressableAutomatorSettings", menuName = "Tools/Addressables/Addressable Automator Settings", order = 2100)]
    public class AddressableAutomatorSettings : ScriptableObject
    {
        [Header("Auto-Importer")]
        public bool enableAutoImporter = true;
        public bool applyOnImport = true;
        public bool applyOnMove = true;

        public List<AutoImportRule> autoImportRules = new List<AutoImportRule>();

        [Header("Group Configs")]
        public List<GroupConfig> groupConfigs = new List<GroupConfig>();

        [Header("Auto-Label")]
        public List<AutoLabelRule> autoLabelRules = new List<AutoLabelRule>();

        [Header("Reports")]
        public string reportOutputFolder = "Assets/Editor/Tools/AddressableAutomator/Reports";

        [Header("Bundle Size Check")]
        public long smallBundleThresholdBytes = 50 * 1024;
        public long largeBundleThresholdBytes = 20 * 1024 * 1024;

        [HideInInspector]
        public string lastReportPath;
    }

    [Serializable]
    public class AutoImportRule
    {
        public bool enabled = true;
        public string ruleName = "AutoImportRule";
        public int priority = 0;
        public DefaultAsset folder;
        public bool includeSubfolders = true;

        public string groupName = "Default Local Group";
        public bool createGroupIfMissing = true;
        public bool generateGroupPerAsset = false;
        public string groupNameFormat = "{folderName}_{fileName}";
        public string groupTemplateName = "Default Local Group";

        public string addressFormat = "{relPath}";
        public AddressConflictStrategy addressConflictStrategy = AddressConflictStrategy.Skip;
        public bool overrideExistingAddress = true;
        public bool overrideExistingGroup = true;

        public List<string> labels = new List<string>();
        public bool addManagedLabel = true;
        public string managedLabel = "aa_autoimport";
        public List<string> includeExtensions = new List<string>();
        public List<string> excludeExtensions = new List<string>();
        public string assetPathRegex = "";
        public List<string> includePathGlobs = new List<string>();
        public List<string> excludePathGlobs = new List<string>();
        public List<string> includeTypeNames = new List<string>();
        public List<string> excludeTypeNames = new List<string>();
        public long minFileSizeBytes = 0;
        public long maxFileSizeBytes = 0;
    }

    public enum GroupMatchMode
    {
        Exact = 0,
        Contains = 1,
        StartsWith = 2,
        EndsWith = 3,
        Regex = 4
    }

    public enum AddressConflictStrategy
    {
        Skip = 0,
        AppendIndex = 1,
        AppendGuid = 2
    }

    [Serializable]
    public class GroupConfig
    {
        public bool enabled = true;
        public string groupName = "";
        public GroupMatchMode matchMode = GroupMatchMode.Exact;

        public bool applyCompression = true;
        public BundledAssetGroupSchema.BundleCompressionMode compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;

        public bool applyBundleMode = false;
        public BundledAssetGroupSchema.BundlePackingMode bundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;

        public bool applyRetryCount = true;
        public int retryCount = 3;

        public bool applyTimeout = true;
        public int timeoutSeconds = 15;
    }

    [Serializable]
    public class AutoLabelRule
    {
        public bool enabled = true;
        public string ruleName = "LabelRule";

        public string addressRegex = "";
        public string assetPathRegex = "";

        public List<DefaultAsset> folders = new List<DefaultAsset>();
        public bool includeSubfolders = true;
        public List<UnityEngine.Object> explicitAssets = new List<UnityEngine.Object>();

        public List<string> labels = new List<string>();
        public bool addManagedLabel = true;
        public string managedLabel = "aa_autolabel";
        public bool removeEntryWhenNoLabels = false;

        public string groupName = "Default Local Group";
        public bool createGroupIfMissing = true;
        public string addressFormat = "{relPath}";
        public DefaultAsset addressRootFolder;
        public AddressConflictStrategy addressConflictStrategy = AddressConflictStrategy.Skip;
        public bool overrideExistingAddress = false;
        public bool overrideExistingGroup = false;

        public bool propagateToDependencies = false;
        public string dependencyGroupName = "";
        public string dependencyAddressFormat = "";
        public int dependencyDepth = 1;
        public List<DefaultAsset> dependencySkipFolders = new List<DefaultAsset>();
        public List<string> dependencySkipExtensions = new List<string>();
        public List<string> dependencyIncludePathGlobs = new List<string>();
        public List<string> dependencyExcludePathGlobs = new List<string>();
        public List<string> dependencyIncludeTypeNames = new List<string>();
        public List<string> dependencyExcludeTypeNames = new List<string>();

        public List<string> includeExtensions = new List<string>();
        public List<string> excludeExtensions = new List<string>();
        public List<string> includePathGlobs = new List<string>();
        public List<string> excludePathGlobs = new List<string>();
        public List<string> includeTypeNames = new List<string>();
        public List<string> excludeTypeNames = new List<string>();
        public long minFileSizeBytes = 0;
        public long maxFileSizeBytes = 0;
    }
}

