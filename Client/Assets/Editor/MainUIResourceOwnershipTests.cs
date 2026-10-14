using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class MainUIResourceOwnershipTests
{
    private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

    [Test]
    public void FightUnload_DoesNotReleaseCrossSceneSoliderInfoOverlayPrefab()
    {
        FieldInfo overlayKeyField = typeof(SoliderInfoOverlay).GetField("InfoPrefabUrl", StaticPrivate);
        FieldInfo releaseKeysField = typeof(MainUIResourceReleaser).GetField("s_mainUiKeys", StaticPrivate);

        Assert.That(overlayKeyField, Is.Not.Null);
        Assert.That(releaseKeysField, Is.Not.Null);

        string overlayKey = overlayKeyField.GetValue(null) as string;
        List<string> releaseKeys = releaseKeysField.GetValue(null) as List<string>;

        Assert.That(overlayKey, Is.Not.Null.And.Not.Empty);
        Assert.That(releaseKeys, Is.Not.Null);
        Assert.That(
            releaseKeys,
            Does.Not.Contain(overlayKey),
            "SoliderInfoOverlay is shared by Main and Fight; MainUIResourceReleaser must not release its Addressables owner.");
    }
}

public abstract class MainUIResourceAddressablesRuntimeTestBase
{
    private const string SoliderInfoPrefabKey = "Prefab/Main/Unit/MainSoliderInfoUI";
    private const int ExpectedNonNullImageSpriteCount = 26;
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly string[] ReleasableMainSoliderSiblingKeys =
    {
        "Prefab/Main/Unit/MainSoliderUI",
        "Prefab/Main/Unit/MainSoliderItemUI",
        "Prefab/Main/Unit/MainUnlockSoliderUI",
    };

    private sealed class ImageSpriteSnapshot
    {
        public Image Image;
        public Sprite Sprite;
        public Texture2D Texture;
        public string HierarchyPath;
    }

    [UnityTearDown]
    public IEnumerator ExitPlayModeAndRestoreEditorState()
    {
        if (EditorApplication.isPlaying)
        {
            ResMgr resMgr = ResMgr.Instance;
            if (resMgr.HasAssetCache(SoliderInfoPrefabKey))
            {
                resMgr.ReleaseAssetCache(SoliderInfoPrefabKey, unloadUnusedAssets: false);
            }
            ReleaseSiblingCaches(resMgr);

            MainUIResourceReleaser.OnMainShown();
            yield return Resources.UnloadUnusedAssets();
            yield return new ExitPlayMode();
        }

        MainUIResourceAddressablesTestState.RestoreIfPending();
    }

    [UnityTest]
    [Timeout(60000)]
    public IEnumerator UnloadForFightPreservesPrefabAndAll26ImageSprites()
    {
        Assert.That(EditorApplication.isPlaying, Is.True);

        ResMgr resMgr = ResMgr.Instance;
        GameObject inactiveRoot = null;
        GameObject instance = null;
        var failures = new List<string>();
        var snapshots = new List<ImageSpriteSnapshot>(ExpectedNonNullImageSpriteCount);

        MainUIResourceReleaser.OnMainShown();

        if (resMgr.HasAssetCache(SoliderInfoPrefabKey))
        {
            resMgr.ReleaseAssetCache(SoliderInfoPrefabKey, unloadUnusedAssets: false);
            yield return Resources.UnloadUnusedAssets();
        }
        ReleaseSiblingCaches(resMgr);

        try
        {
            var preloadKeys =
                new string[ReleasableMainSoliderSiblingKeys.Length + 1];
            preloadKeys[0] = SoliderInfoPrefabKey;
            Array.Copy(
                ReleasableMainSoliderSiblingKeys,
                0,
                preloadKeys,
                1,
                ReleasableMainSoliderSiblingKeys.Length);
            yield return resMgr.PrewarmAddressables(
                preloadKeys,
                downloadDependencies: false,
                loadAssets: true,
                fatalOnFailure: false);

            GameObject prefab = null;
            if (!resMgr.HasAssetCache(SoliderInfoPrefabKey))
            {
                failures.Add("ResMgr Addressables prewarm did not cache the soldier info prefab.");
            }
            else
            {
                prefab = resMgr.GetAssetCache<GameObject>(SoliderInfoPrefabKey);
                if (prefab == null)
                {
                    failures.Add("ResMgr Addressables prewarm cached a null/destroyed prefab.");
                }
            }

            if (prefab != null)
            {
                VerifyAddressablesCacheSource(resMgr, SoliderInfoPrefabKey, failures);
                VerifySiblingCachesBeforeUnload(resMgr, failures);
                Debug.Log(
                    $"[{GetType().Name}] Exercising "
                    + $"{ReleasableMainSoliderSiblingKeys.Length} releasable PackTogether sibling handles.");

                inactiveRoot = new GameObject($"{GetType().Name}_Root");
                inactiveRoot.hideFlags = HideFlags.HideAndDontSave;
                inactiveRoot.SetActive(false);
                instance = UnityEngine.Object.Instantiate(prefab, inactiveRoot.transform, false);

                Image[] images = instance.GetComponentsInChildren<Image>(includeInactive: true);
                foreach (Image image in images)
                {
                    Sprite sprite = image != null ? image.sprite : null;
                    if (sprite == null)
                    {
                        continue;
                    }

                    Texture2D texture = sprite.texture;
                    if (texture == null)
                    {
                        failures.Add($"Sprite texture was null before unload: {GetHierarchyPath(image.transform)}");
                        continue;
                    }

                    snapshots.Add(new ImageSpriteSnapshot
                    {
                        Image = image,
                        Sprite = sprite,
                        Texture = texture,
                        HierarchyPath = GetHierarchyPath(image.transform),
                    });
                }

                Debug.Log(
                    $"[{GetType().Name}] Recorded {snapshots.Count} non-null UI Image sprites from {SoliderInfoPrefabKey}.");
                if (snapshots.Count != ExpectedNonNullImageSpriteCount)
                {
                    failures.Add(
                        $"Expected exactly {ExpectedNonNullImageSpriteCount} non-null UI Image sprites, recorded {snapshots.Count}.");
                }

                MainUIResourceReleaser.OnMainShown();
                MainUIResourceReleaser.UnloadForFight(unloadUnusedAssets: false);
                yield return Resources.UnloadUnusedAssets();

                VerifySiblingCachesReleased(resMgr, failures);
                Debug.Log(
                    $"[{GetType().Name}] Checked sibling release while retaining the soldier info handle.");
                if (!resMgr.HasAssetCache(SoliderInfoPrefabKey))
                {
                    failures.Add("UnloadForFight removed the shared soldier info prefab from ResMgr cache.");
                }
                else
                {
                    GameObject cachedPrefab = resMgr.GetAssetCache<GameObject>(SoliderInfoPrefabKey);
                    if (cachedPrefab == null)
                    {
                        failures.Add("The shared soldier info prefab cache entry became a destroyed/null Unity object.");
                    }
                    else if (!ReferenceEquals(cachedPrefab, prefab))
                    {
                        failures.Add("The shared soldier info prefab cache entry changed after UnloadForFight.");
                    }
                }

                VerifySnapshotsAfterUnload(snapshots, failures);
            }
        }
        finally
        {
            if (inactiveRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(inactiveRoot);
            }
            else if (instance != null)
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            if (resMgr.HasAssetCache(SoliderInfoPrefabKey))
            {
                resMgr.ReleaseAssetCache(SoliderInfoPrefabKey, unloadUnusedAssets: false);
            }
            ReleaseSiblingCaches(resMgr);

            MainUIResourceReleaser.OnMainShown();
        }

        yield return Resources.UnloadUnusedAssets();

        Assert.That(
            failures,
            Is.Empty,
            $"The {GetType().Name} ResMgr/Addressables unload lifecycle invalidated shared soldier info UI resources:\n"
            + string.Join("\n", failures));
    }

    private static void VerifyAddressablesCacheSource(
        ResMgr resMgr,
        string assetKey,
        List<string> failures)
    {
        FieldInfo sourceField = typeof(ResMgr).GetField("assetSourceDic", InstancePrivate);
        if (sourceField == null)
        {
            failures.Add("Could not inspect ResMgr asset source ownership.");
            return;
        }

        var sources =
            sourceField.GetValue(resMgr) as Dictionary<string, ResMgr.ResAssetSource>;
        if (sources == null
            || !sources.TryGetValue(assetKey, out ResMgr.ResAssetSource source))
        {
            failures.Add($"ResMgr did not record an asset source for {assetKey}.");
            return;
        }

        if (source != ResMgr.ResAssetSource.Addressables)
        {
            failures.Add($"{assetKey} was loaded from {source}, not Addressables.");
        }
    }

    private static void VerifySiblingCachesBeforeUnload(
        ResMgr resMgr,
        List<string> failures)
    {
        foreach (string key in ReleasableMainSoliderSiblingKeys)
        {
            if (!resMgr.HasAssetCache(key))
            {
                failures.Add($"PackTogether sibling was not cached before unload: {key}");
                continue;
            }

            GameObject prefab = resMgr.GetAssetCache<GameObject>(key);
            if (prefab == null)
            {
                failures.Add($"PackTogether sibling cache was null/destroyed before unload: {key}");
                continue;
            }

            VerifyAddressablesCacheSource(resMgr, key, failures);
        }
    }

    private static void VerifySiblingCachesReleased(
        ResMgr resMgr,
        List<string> failures)
    {
        foreach (string key in ReleasableMainSoliderSiblingKeys)
        {
            if (resMgr.HasAssetCache(key))
            {
                failures.Add($"UnloadForFight did not release the main-only sibling cache: {key}");
            }
        }
    }

    private static void ReleaseSiblingCaches(ResMgr resMgr)
    {
        foreach (string key in ReleasableMainSoliderSiblingKeys)
        {
            if (resMgr.HasAssetCache(key))
            {
                resMgr.ReleaseAssetCache(key, unloadUnusedAssets: false);
            }
        }
    }

    private static void VerifySnapshotsAfterUnload(
        List<ImageSpriteSnapshot> snapshots,
        List<string> failures)
    {
        foreach (ImageSpriteSnapshot snapshot in snapshots)
        {
            if (snapshot.Image == null)
            {
                failures.Add($"UI Image was destroyed after unload: {snapshot.HierarchyPath}");
                continue;
            }

            Sprite currentSprite = snapshot.Image.sprite;
            if (currentSprite == null)
            {
                failures.Add($"UI Image sprite became null/destroyed after unload: {snapshot.HierarchyPath}");
                continue;
            }

            if (!ReferenceEquals(currentSprite, snapshot.Sprite))
            {
                failures.Add($"UI Image sprite reference changed after unload: {snapshot.HierarchyPath}");
                continue;
            }

            Texture2D currentTexture = currentSprite.texture;
            if (currentTexture == null)
            {
                failures.Add($"UI Image texture became null/destroyed after unload: {snapshot.HierarchyPath}");
            }
            else if (!ReferenceEquals(currentTexture, snapshot.Texture))
            {
                failures.Add($"UI Image texture reference changed after unload: {snapshot.HierarchyPath}");
            }
        }
    }

    private static string GetHierarchyPath(Transform transform)
    {
        var names = new List<string>();
        while (transform != null)
        {
            names.Add(transform.name);
            transform = transform.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }
}

public sealed class MainUIResourceFastModeRuntimeTests
    : MainUIResourceAddressablesRuntimeTestBase
{
    [UnitySetUp]
    public IEnumerator EnterFastModePlayMode()
    {
        Assert.That(EditorApplication.isPlaying, Is.False, "Runtime fixture must start in EditMode.");

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.That(settings, Is.Not.Null);

        int fastModeIndex = settings.DataBuilders.FindIndex(
            builder => builder is BuildScriptFastMode);
        Assert.That(fastModeIndex, Is.GreaterThanOrEqualTo(0));

        MainUIResourceAddressablesTestState.Capture(settings);
        settings.ActivePlayModeDataBuilderIndex = fastModeIndex;
        Debug.Log(
            $"[MainUIResourceFastModeRuntimeTests] Entering PlayMode with FastMode builder index {fastModeIndex}.");

        yield return new EnterPlayMode();

        Assert.That(EditorApplication.isPlaying, Is.True);
        string runtimeDataPath =
            PlayerPrefs.GetString(Addressables.kAddressablesRuntimeDataPath, string.Empty);
        Assert.That(
            runtimeDataPath,
            Does.StartWith("GUID:"),
            "The official Addressables PlayMode hook did not configure FastMode runtime data.");
        Debug.Log(
            $"[MainUIResourceFastModeRuntimeTests] PlayMode FastMode runtime data: {runtimeDataPath}.");
    }
}

public sealed class MainUIResourcePackedModeRuntimeTests
    : MainUIResourceAddressablesRuntimeTestBase
{
    private const string MainSoliderGroupName = "MainSolider";

    [UnitySetUp]
    public IEnumerator BuildAndEnterPackedPlayMode()
    {
        if (EditorApplication.isPlaying)
        {
            AssertPackedPlayModeRuntimePaths();
            yield break;
        }

        Assert.That(EditorApplication.isPlaying, Is.False, "Runtime fixture must start in EditMode.");

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert.That(settings, Is.Not.Null);

        int packedModeIndex = settings.DataBuilders.FindIndex(
            builder => builder is BuildScriptPackedMode);
        int packedPlayModeIndex = settings.DataBuilders.FindIndex(
            builder => builder is BuildScriptPackedPlayMode);
        Assert.That(packedModeIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(packedPlayModeIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(
            settings.ActivePlayerDataBuilderIndex,
            Is.EqualTo(packedModeIndex),
            "Fresh Player Content must be built by BuildScriptPackedMode.");

        AddressableAssetGroup group = settings.FindGroup(MainSoliderGroupName);
        Assert.That(group, Is.Not.Null);
        BundledAssetGroupSchema schema = group.GetSchema<BundledAssetGroupSchema>();
        Assert.That(schema, Is.Not.Null);
        Assert.That(
            schema.BundleMode,
            Is.EqualTo(BundledAssetGroupSchema.BundlePackingMode.PackTogether),
            "The regression fixture must exercise the production MainSolider PackTogether boundary.");

        MainUIResourceAddressablesTestState.Capture(settings);

        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
        string workspaceRoot = Directory.GetParent(projectRoot ?? string.Empty)?.FullName;
        Assert.That(workspaceRoot, Is.Not.Null.And.Not.Empty);
        string contentStateDirectory = Path.Combine(
            workspaceRoot,
            "temp",
            "packed-playmode-main-ui-resource",
            "content-state");
        Directory.CreateDirectory(contentStateDirectory);

        DateTime buildStartedUtc = DateTime.UtcNow;
        try
        {
            settings.ContentStateBuildPath = contentStateDirectory;
            AddressableAssetSettings.CleanPlayerContent();
            AddressableAssetSettings.BuildPlayerContent(
                out AddressablesPlayerBuildResult buildResult);

            Assert.That(buildResult, Is.Not.Null);
            Assert.That(
                buildResult.Error,
                Is.Null.Or.Empty,
                "Fresh packed Addressables Player Content build failed.");

            string buildRoot = Path.GetFullPath(Addressables.BuildPath);
            string settingsPath = Path.Combine(buildRoot, "settings.json");
            string catalogPath = Path.Combine(buildRoot, "catalog.json");
            AssertFreshFile(settingsPath, buildStartedUtc, "packed runtime settings");
            AssertFreshFile(catalogPath, buildStartedUtc, "packed content catalog");

            string[] mainSoliderBundles = Directory.GetFiles(
                buildRoot,
                "*mainsolider*.bundle",
                SearchOption.AllDirectories);
            Assert.That(
                mainSoliderBundles,
                Has.Length.EqualTo(1),
                "PackTogether MainSolider must produce exactly one fresh bundle.");
            AssertExistingNonEmptyFile(
                mainSoliderBundles[0],
                "MainSolider PackTogether bundle");
            Assert.That(
                File.ReadAllText(catalogPath),
                Does.Contain(Path.GetFileName(mainSoliderBundles[0])),
                "The fresh catalog must reference the exact MainSolider PackTogether bundle.");

            string contentStatePath = Path.Combine(
                contentStateDirectory,
                "addressables_content_state.bin");
            AssertFreshFile(
                contentStatePath,
                buildStartedUtc,
                "isolated Addressables content state");

            Debug.Log(
                $"[MainUIResourcePackedModeRuntimeTests] Fresh packed content built. "
                + $"settings={settingsPath}, bundle={mainSoliderBundles[0]}, "
                + $"bytes={new FileInfo(mainSoliderBundles[0]).Length}, "
                + $"bundleUtc={File.GetLastWriteTimeUtc(mainSoliderBundles[0]):O}.");
        }
        finally
        {
            MainUIResourceAddressablesTestState.RestoreContentStateBuildPathFields(settings);
        }

        settings.ActivePlayModeDataBuilderIndex = packedPlayModeIndex;
        Debug.Log(
            $"[MainUIResourcePackedModeRuntimeTests] Entering PlayMode with PackedPlayMode builder index {packedPlayModeIndex}.");

        yield return new EnterPlayMode();

        Assert.That(EditorApplication.isPlaying, Is.True);
        AssertPackedPlayModeRuntimePaths();
    }

    private static void AssertPackedPlayModeRuntimePaths()
    {
        string runtimeDataPath =
            PlayerPrefs.GetString(Addressables.kAddressablesRuntimeDataPath, string.Empty);
        Assert.That(
            runtimeDataPath,
            Does.Contain("settings.json").And.Not.StartWith("GUID:"),
            "The official Addressables PlayMode hook did not configure Use Existing Build.");
        string runtimeBuildLogPath =
            PlayerPrefs.GetString(Addressables.kAddressablesRuntimeBuildLogPath, string.Empty);
        Assert.That(runtimeBuildLogPath, Is.Not.Null.And.Not.Empty);
        Debug.Log(
            $"[MainUIResourcePackedModeRuntimeTests] PackedPlayMode runtime data: {runtimeDataPath}; "
            + $"buildLog={runtimeBuildLogPath}.");
    }

    private static void AssertFreshFile(
        string path,
        DateTime buildStartedUtc,
        string description)
    {
        Assert.That(File.Exists(path), Is.True, $"{description} not found: {path}");
        Assert.That(
            File.GetLastWriteTimeUtc(path),
            Is.GreaterThanOrEqualTo(buildStartedUtc.AddSeconds(-2)),
            $"{description} was not produced by this fixture: {path}");
    }

    private static void AssertExistingNonEmptyFile(string path, string description)
    {
        Assert.That(File.Exists(path), Is.True, $"{description} not found: {path}");
        Assert.That(
            new FileInfo(path).Length,
            Is.GreaterThan(0),
            $"{description} is empty: {path}");
    }
}

[InitializeOnLoad]
internal static class MainUIResourceAddressablesTestState
{
    private const string KeyPrefix = "numberBattle.MainUIResourceAddressablesRuntimeTests.";
    private const string PendingKey = KeyPrefix + "RestorePending";
    private const string OriginalBuilderIndexKey = KeyPrefix + "OriginalBuilderIndex";
    private const string HadRuntimeDataPathKey = KeyPrefix + "HadRuntimeDataPath";
    private const string OriginalRuntimeDataPathKey = KeyPrefix + "OriginalRuntimeDataPath";
    private const string HadRuntimeBuildLogPathKey = KeyPrefix + "HadRuntimeBuildLogPath";
    private const string OriginalRuntimeBuildLogPathKey = KeyPrefix + "OriginalRuntimeBuildLogPath";
    private const string OriginalContentStateBuildPathProfileVariableNameKey =
        KeyPrefix + "OriginalContentStateBuildPathProfileVariableName";
    private const string OriginalCustomContentStateBuildPathKey =
        KeyPrefix + "OriginalCustomContentStateBuildPath";
    private const string OriginalContentStateBuildPathKey =
        KeyPrefix + "OriginalContentStateBuildPath";
    private const string ActiveSessionKey = KeyPrefix + "ActiveSession";
    private const BindingFlags InstanceFields =
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private const string ContentStateBuildPathProfileVariableNameField =
        "m_ContentStateBuildPathProfileVariableName";
    private const string CustomContentStateBuildPathField =
        "m_CustomContentStateBuildPath";
    private const string ContentStateBuildPathField =
        "m_ContentStateBuildPath";

    static MainUIResourceAddressablesTestState()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        if (!SessionState.GetBool(ActiveSessionKey, false)
            && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            RestoreIfPending();
        }
    }

    internal static void Capture(AddressableAssetSettings settings)
    {
        RestoreIfPending();

        EditorPrefs.SetInt(OriginalBuilderIndexKey, settings.ActivePlayModeDataBuilderIndex);
        bool hadRuntimeDataPath = PlayerPrefs.HasKey(Addressables.kAddressablesRuntimeDataPath);
        EditorPrefs.SetBool(HadRuntimeDataPathKey, hadRuntimeDataPath);
        EditorPrefs.SetString(
            OriginalRuntimeDataPathKey,
            PlayerPrefs.GetString(Addressables.kAddressablesRuntimeDataPath, string.Empty));
        bool hadRuntimeBuildLogPath =
            PlayerPrefs.HasKey(Addressables.kAddressablesRuntimeBuildLogPath);
        EditorPrefs.SetBool(HadRuntimeBuildLogPathKey, hadRuntimeBuildLogPath);
        EditorPrefs.SetString(
            OriginalRuntimeBuildLogPathKey,
            PlayerPrefs.GetString(Addressables.kAddressablesRuntimeBuildLogPath, string.Empty));
        CaptureContentStateBuildPathFields(settings);
        SessionState.SetBool(ActiveSessionKey, true);
        EditorPrefs.SetBool(PendingKey, true);
    }

    internal static void RestoreContentStateBuildPathFields(
        AddressableAssetSettings settings)
    {
        RestoreStringField(
            settings,
            ContentStateBuildPathProfileVariableNameField,
            OriginalContentStateBuildPathProfileVariableNameKey);
        RestoreStringField(
            settings,
            CustomContentStateBuildPathField,
            OriginalCustomContentStateBuildPathKey);
        RestoreStringField(
            settings,
            ContentStateBuildPathField,
            OriginalContentStateBuildPathKey);
    }

    internal static void RestoreIfPending()
    {
        if (!EditorPrefs.GetBool(PendingKey, false))
        {
            SessionState.EraseBool(ActiveSessionKey);
            return;
        }

        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings != null && EditorPrefs.HasKey(OriginalBuilderIndexKey))
        {
            settings.ActivePlayModeDataBuilderIndex =
                EditorPrefs.GetInt(OriginalBuilderIndexKey);
            RestoreContentStateBuildPathFields(settings);
        }

        if (EditorPrefs.GetBool(HadRuntimeDataPathKey, false))
        {
            PlayerPrefs.SetString(
                Addressables.kAddressablesRuntimeDataPath,
                EditorPrefs.GetString(OriginalRuntimeDataPathKey, string.Empty));
        }
        else
        {
            PlayerPrefs.DeleteKey(Addressables.kAddressablesRuntimeDataPath);
        }

        if (EditorPrefs.GetBool(HadRuntimeBuildLogPathKey, false))
        {
            PlayerPrefs.SetString(
                Addressables.kAddressablesRuntimeBuildLogPath,
                EditorPrefs.GetString(OriginalRuntimeBuildLogPathKey, string.Empty));
        }
        else
        {
            PlayerPrefs.DeleteKey(Addressables.kAddressablesRuntimeBuildLogPath);
        }
        PlayerPrefs.Save();

        EditorPrefs.DeleteKey(PendingKey);
        EditorPrefs.DeleteKey(OriginalBuilderIndexKey);
        EditorPrefs.DeleteKey(HadRuntimeDataPathKey);
        EditorPrefs.DeleteKey(OriginalRuntimeDataPathKey);
        EditorPrefs.DeleteKey(HadRuntimeBuildLogPathKey);
        EditorPrefs.DeleteKey(OriginalRuntimeBuildLogPathKey);
        EditorPrefs.DeleteKey(OriginalContentStateBuildPathProfileVariableNameKey);
        EditorPrefs.DeleteKey(OriginalCustomContentStateBuildPathKey);
        EditorPrefs.DeleteKey(OriginalContentStateBuildPathKey);
        SessionState.EraseBool(ActiveSessionKey);
        Debug.Log(
            "[MainUIResourceAddressablesRuntimeTests] Restored Addressables editor state, "
            + "including raw ContentStateBuildPath fields.");
    }

    private static void CaptureContentStateBuildPathFields(
        AddressableAssetSettings settings)
    {
        string profileVariableName =
            ReadStringField(settings, ContentStateBuildPathProfileVariableNameField);
        string customPath =
            ReadStringField(settings, CustomContentStateBuildPathField);
        string directPath =
            ReadStringField(settings, ContentStateBuildPathField);
        EditorPrefs.SetString(
            OriginalContentStateBuildPathProfileVariableNameKey,
            profileVariableName);
        EditorPrefs.SetString(
            OriginalCustomContentStateBuildPathKey,
            customPath);
        EditorPrefs.SetString(
            OriginalContentStateBuildPathKey,
            directPath);
        Debug.Log(
            "[MainUIResourceAddressablesRuntimeTests] Captured raw ContentStateBuildPath fields: "
            + $"profileVariableName={profileVariableName}, "
            + $"customPathLength={customPath.Length}, directPathLength={directPath.Length}.");
    }

    private static string ReadStringField(
        AddressableAssetSettings settings,
        string fieldName)
    {
        FieldInfo field = typeof(AddressableAssetSettings).GetField(fieldName, InstanceFields);
        if (field == null)
        {
            throw new MissingFieldException(typeof(AddressableAssetSettings).FullName, fieldName);
        }

        return field.GetValue(settings) as string ?? string.Empty;
    }

    private static void RestoreStringField(
        AddressableAssetSettings settings,
        string fieldName,
        string editorPrefsKey)
    {
        if (!EditorPrefs.HasKey(editorPrefsKey))
        {
            throw new InvalidOperationException(
                $"Missing captured Addressables setting for {fieldName}.");
        }

        FieldInfo field = typeof(AddressableAssetSettings).GetField(fieldName, InstanceFields);
        if (field == null)
        {
            throw new MissingFieldException(typeof(AddressableAssetSettings).FullName, fieldName);
        }

        string originalValue = EditorPrefs.GetString(editorPrefsKey, string.Empty);
        field.SetValue(settings, originalValue);
        if (!string.Equals(field.GetValue(settings) as string, originalValue, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Failed to restore Addressables setting field {fieldName}.");
        }
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            RestoreIfPending();
        }
    }
}
