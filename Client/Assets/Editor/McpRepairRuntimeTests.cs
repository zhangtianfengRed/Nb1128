#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using DG.Tweening;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class McpRepairRuntimeTests
{
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void PumpIsolatedManager(UnityEngine.ResourceManagement.ResourceManager manager)
    {
        // Addressables 1.22.3 ResourceManager.Update(float) is internal.
        // This is always our test-owned manager, never Addressables.ResourceManager.
        var update = typeof(UnityEngine.ResourceManagement.ResourceManager).GetMethod(
            "Update", Private, null, new[] { typeof(float) }, null);
        Assert.NotNull(update);
        update.Invoke(manager, new object[] { 0f });
    }

    private sealed class FakeDownloadMgr : ResMgr
    {
        public readonly UnityEngine.ResourceManagement.ResourceManager operations = new UnityEngine.ResourceManagement.ResourceManager();
        public AsyncOperationHandle<long> size;
        public int downloads;
        protected override AsyncOperationHandle<long> QueryCdnDownloadSize(string label) => size;
        protected override AsyncOperationHandle DownloadCdnDependencies(string label)
        {
            downloads++;
            return operations.CreateCompletedOperation<object>(null, null);
        }
    }

    private sealed class PendingSizeOperation : AsyncOperationBase<long>
    {
        private bool finished;
        protected override void Execute() { }
        public void Finish()
        {
            if (finished) return;
            finished = true;
            Complete(0L, true, (string)null);
        }
    }

    [Test]
    public void PendingCancellationThenNewOwnerSurvivesOldIteratorResume()
    {
        var firstGo = new GameObject("isolated-owner-a");
        var secondGo = new GameObject("isolated-owner-b");
        var mgr = new FakeDownloadMgr();
        var oldOperation = new PendingSizeOperation();
        var newOperation = new PendingSizeOperation();
        string label = "mcp-pending-" + Guid.NewGuid();
        System.Collections.IEnumerator oldRoutine = null;
        System.Collections.IEnumerator newRoutine = null;
        try
        {
            var first = firstGo.AddComponent<RoundSkillOptionItem>();
            var second = secondGo.AddComponent<RoundSkillOptionItem>();
            var oldHandle = mgr.operations.StartOperation(oldOperation, default(AsyncOperationHandle));
            mgr.size = oldHandle;
            oldRoutine = mgr.StartCdnPredownloadLabelOnce(label, owner: first);
            Assert.IsTrue(oldRoutine.MoveNext());
            mgr.CancelCdnPredownloads(second); // a different owner cannot cancel this task
            Assert.IsTrue(mgr.IsCdnPredownloadRunning(label));
            mgr.CancelCdnPredownloads(first);
            Assert.IsFalse(mgr.IsCdnPredownloadRunning(label));

            var newHandle = mgr.operations.StartOperation(newOperation, default(AsyncOperationHandle));
            mgr.size = newHandle;
            newRoutine = mgr.StartCdnPredownloadLabelOnce(label, owner: second);
            Assert.IsTrue(newRoutine.MoveNext());
            Assert.IsFalse(oldRoutine.MoveNext()); // stale finally must not release the new task's handle
            Assert.IsTrue(newHandle.IsValid());
            Assert.IsTrue(mgr.IsCdnPredownloadRunning(label));
            oldOperation.Finish(); // pending provider can finish after caller cancellation
            PumpIsolatedManager(mgr.operations);
            Assert.IsFalse(oldHandle.IsValid());
            Assert.IsTrue(newHandle.IsValid());
            newOperation.Finish();
            Assert.IsFalse(newRoutine.MoveNext());
            Assert.IsTrue(mgr.IsCdnPredownloadSucceeded(label));
            Assert.IsFalse(newHandle.IsValid());
        }
        finally
        {
            (oldRoutine as IDisposable)?.Dispose();
            (newRoutine as IDisposable)?.Dispose();
            oldOperation.Finish();
            newOperation.Finish();
            PumpIsolatedManager(mgr.operations);
            mgr.operations.Dispose();
            var tasks = (System.Collections.IDictionary)typeof(ResMgr).GetField("s_cdnPredownloadTasks", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            tasks.Remove(label);
            UnityEngine.Object.DestroyImmediate(firstGo);
            UnityEngine.Object.DestroyImmediate(secondGo);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FailedOrInvalidSizeQueryNeverReportsSuccess(bool invalid)
    {
        string label = "mcp-size-failure-" + Guid.NewGuid();
        var mgr = new FakeDownloadMgr();
        var routine = mgr.StartCdnPredownloadLabelOnce(label);
        var oldHandler = UnityEngine.ResourceManagement.ResourceManager.ExceptionHandler;
        Exception observed = null;
        try
        {
            // Capture only this synthetic failure; unexpected operation errors still use the original handler.
            UnityEngine.ResourceManagement.ResourceManager.ExceptionHandler = (handle, error) =>
            {
                if (error.Message == "isolated size query failure") observed = error;
                else oldHandler?.Invoke(handle, error);
            };
            if (!invalid) mgr.size = mgr.operations.CreateCompletedOperation<long>(0, "isolated size query failure");
            Assert.IsTrue(routine.MoveNext()); // enters the bounded retry delay
            Assert.IsTrue(mgr.IsCdnPredownloadFailed(label));
            Assert.IsFalse(mgr.IsCdnPredownloadSucceeded(label));
            Assert.AreEqual(0, mgr.downloads);
            // Failed completed operations retain the package's deferred-callback ref
            // until ResourceManager.Update. Pump only this isolated manager, never the live one.
            PumpIsolatedManager(mgr.operations);
            Assert.IsFalse(mgr.size.IsValid());
            if (!invalid) Assert.NotNull(observed);
        }
        finally
        {
            UnityEngine.ResourceManagement.ResourceManager.ExceptionHandler = oldHandler;
            (routine as IDisposable)?.Dispose();
            PumpIsolatedManager(mgr.operations);
            mgr.operations.Dispose();
            var tasks = (System.Collections.IDictionary)typeof(ResMgr).GetField("s_cdnPredownloadTasks", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            tasks.Remove(label);
        }
    }

    [TestCase(0L, 0)]
    [TestCase(10L, 1)]
    public void ValidDownloadSizeCompletesAndReleasesHandle(long bytes, int downloads)
    {
        string label = "mcp-size-success-" + Guid.NewGuid();
        var mgr = new FakeDownloadMgr();
        mgr.size = mgr.operations.CreateCompletedOperation<long>(bytes, null);
        var routine = mgr.StartCdnPredownloadLabelOnce(label);
        try
        {
            Assert.IsFalse(routine.MoveNext());
            Assert.IsTrue(mgr.IsCdnPredownloadSucceeded(label));
            Assert.AreEqual(downloads, mgr.downloads);
            Assert.IsFalse(mgr.size.IsValid());
        }
        finally
        {
            (routine as IDisposable)?.Dispose();
            PumpIsolatedManager(mgr.operations);
            mgr.operations.Dispose();
            var tasks = (System.Collections.IDictionary)typeof(ResMgr).GetField("s_cdnPredownloadTasks", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            tasks.Remove(label);
        }
    }

    [Test]
    public void CurrentSoldierPreviewPlaysSpineIdleWithoutActivatingLegacyModel()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AddressablesContent/Prefab/Fight/Unit/2/Blue_Spear01.prefab");
        Assert.NotNull(prefab);
        var role = UnityEngine.Object.Instantiate(prefab);
        var go = new GameObject("isolated-option");
        try
        {
            var item = go.AddComponent<RoundSkillOptionItem>();
            var legacy = role.GetComponentInChildren<Animator>(true);
            Assert.NotNull(legacy);
            Assert.IsFalse(legacy.gameObject.activeInHierarchy);
            typeof(RoundSkillOptionItem).GetMethod("TryPlayIdleAnim", Private).Invoke(item, new object[] { role });
            var skeleton = role.GetComponentInChildren<Spine.Unity.SkeletonAnimation>();
            Assert.NotNull(skeleton);
            Assert.AreEqual("idle", skeleton.AnimationState.GetCurrent(0).Animation.Name);
            Assert.IsTrue(skeleton.UnscaledTime);
            Assert.IsFalse(legacy.gameObject.activeInHierarchy);
        }
        finally { UnityEngine.Object.DestroyImmediate(role); UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void CancelPredownloadResetsOnlyMatchingOwnerAndCanRetry()
    {
        var go = new GameObject("isolated-loading-owner");
        string label = "mcp-repair-test-" + Guid.NewGuid();
        var tasks = (System.Collections.IDictionary)typeof(ResMgr).GetField("s_cdnPredownloadTasks", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        try
        {
            var owner = go.AddComponent<RoundSkillOptionItem>();
            var task = typeof(ResMgr).GetMethod("GetCdnTask", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { label, true });
            var type = task.GetType();
            type.GetField("state").SetValue(task, 1);
            type.GetField("owner").SetValue(task, owner);
            var mgr = new ResMgr();
            Assert.IsTrue(mgr.IsCdnPredownloadRunning(label));
            mgr.CancelCdnPredownloads(owner);
            Assert.IsFalse(mgr.IsCdnPredownloadRunning(label));
            Assert.IsFalse(mgr.IsCdnPredownloadSucceeded(label));
            Assert.AreEqual(0, type.GetField("state").GetValue(task));
            Assert.AreEqual(1, type.GetField("generation").GetValue(task));
            Assert.IsNull(type.GetField("owner").GetValue(task));
        }
        finally { tasks.Remove(label); UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void ResourceCacheCanLoadBeforeInitAndSurvivesInit()
    {
        var mgr = new ResMgr();
        var mat = mgr.GetAssetCache<Material>("Material/GreyMaterial");
        Assert.NotNull(mat);
        mgr.Init();
        Assert.AreSame(mat, mgr.GetAssetCache<Material>("Material/GreyMaterial"));
    }

    [Test]
    public void EveryIconRefreshAndDisableInvalidatePreviousLoad()
    {
        var go = new GameObject("isolated-option");
        try
        {
            var item = go.AddComponent<RoundSkillOptionItem>();
            var field = typeof(RoundSkillOptionItem).GetField("iconLoadToken", Private);
            var refresh = typeof(RoundSkillOptionItem).GetMethod("RefreshIcon", Private);
            var current = typeof(RoundSkillOptionItem).GetMethod("IsCurrentIconLoad", Private);
            refresh.Invoke(item, null); // null/non-summon transition must also invalidate.
            int first = (int)field.GetValue(item);
            refresh.Invoke(item, null);
            Assert.IsFalse((bool)current.Invoke(item, new object[] { first }));
            int second = (int)field.GetValue(item);
            go.SetActive(false);
            // Regular MonoBehaviours don't receive Unity lifecycle callbacks in EditMode.
            // Exercise the production hook explicitly; PlayMode integration is a separate gate.
            typeof(RoundSkillOptionItem).GetMethod("OnDisable", Private).Invoke(item, null);
            go.SetActive(true);
            Assert.IsFalse((bool)current.Invoke(item, new object[] { second }));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void InactiveAnimatorPreviewDoesNotQueryUninitializedState()
    {
        var go = new GameObject("isolated-option");
        var role = new GameObject("isolated-role");
        try
        {
            role.AddComponent<Animator>();
            role.SetActive(false);
            var item = go.AddComponent<RoundSkillOptionItem>();
            typeof(RoundSkillOptionItem).GetMethod("TryPlayIdleAnim", Private).Invoke(item, new object[] { role });
        }
        finally { UnityEngine.Object.DestroyImmediate(role); UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void RewardDisableKillsOwnedPunchAndRestoresScale()
    {
        var go = new GameObject("isolated-reward");
        var target = new GameObject("isolated-target", typeof(RectTransform));
        try
        {
            var view = go.AddComponent<MainRewardEffectView>();
            var baseline = new Vector3(2, 3, 1);
            target.transform.localScale = baseline;
            typeof(MainRewardEffectView).GetMethod("PunchTarget", Private).Invoke(view, new object[] { target.transform });
            string id = $"MainRewardEffectView_Punch_{target.transform.GetInstanceID()}";
            Assert.IsTrue(DOTween.IsTweening(id));
            go.SetActive(false);
            typeof(MainRewardEffectView).GetMethod("OnDisable", Private).Invoke(view, null);
            Assert.IsFalse(DOTween.IsTweening(id));
            Assert.AreEqual(baseline, target.transform.localScale);
        }
        finally { UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(go); }
    }

    // Read-only diagnostic: don't remove components, dirty/save assets or alter logging filters.
    [MenuItem("Tools/MCP Repair/Scan Addressable Missing Scripts")]
    public static void ScanAddressableMissingScripts()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        var roots = settings.groups.Where(g => g != null).SelectMany(g => g.entries)
            .Select(e => e.AssetPath).Where(p => !string.IsNullOrEmpty(p)).ToArray();
        var scanRoots = roots.Concat(new[] { AssetDatabase.GetAssetPath(settings) }).Distinct().ToArray();
        var paths = AssetDatabase.GetDependencies(scanRoots, true).OrderBy(p => p).ToArray();
        var lines = new List<string> { $"UTC={DateTime.UtcNow:O}; version=2-native-and-settings; roots={roots.Length}; dependencies={paths.Length}" };
        string current = null;
        Application.LogCallback capture = (message, stack, type) =>
        {
            if (message.IndexOf("referenced script", StringComparison.OrdinalIgnoreCase) >= 0)
                lines.Add($"LOAD_WARNING asset={current}: {message}");
        };
        Application.logMessageReceived += capture;
        try
        {
            // Match the exact native API used by AddressableAssetSettingsLocator:226.
            foreach (string path in scanRoots)
            {
                current = path;
                if (AssetDatabase.IsValidFolder(path) || path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) continue;
                UnityEditor.Build.Content.ContentBuildInterface.GetPlayerObjectIdentifiersInAsset(
                    new GUID(AssetDatabase.AssetPathToGUID(path)), EditorUserBuildSettings.activeBuildTarget);
            }
            foreach (string path in paths)
            {
                current = path;
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".psb", StringComparison.OrdinalIgnoreCase) &&
                    !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(asset is GameObject root)) continue;
                    foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                    {
                        int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tf.gameObject);
                        if (count > 0)
                            lines.Add($"MISSING asset={path}; object={AnimationUtility.CalculateTransformPath(tf, root.transform)}; count={count}");
                    }
                }
            }
        }
        finally { Application.logMessageReceived -= capture; }
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../production/reports/mcp-repair-20260920/addressable-missing-scripts.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        File.WriteAllLines(output, lines);
        Debug.Log($"[MCP Repair] Read-only dependency scan complete: {output}; findings={lines.Count - 1}");
    }
}
#endif
