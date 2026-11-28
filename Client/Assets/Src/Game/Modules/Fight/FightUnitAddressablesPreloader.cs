using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 战斗兵种资源预加载：
/// - 输入：EnemyData（包含玩家A/B的 typeAndLvDic、以及策略单位）
/// - 输出：将需要的兵种 prefab 写入 ResMgr 缓存（key=tb_unit_ref 中的 link/link01 等）
/// 约束：
/// - 禁止 WaitForCompletion（抖音/WebGL 会卡死）
/// </summary>
public static class FightUnitAddressablesPreloader
{
    private static readonly List<AsyncOperationHandle> s_loadedHandles = new List<AsyncOperationHandle>(128);
    // 已发起但尚未移交给 s_loadedHandles 的操作；取消匹配/隐藏加载页时必须显式释放。
    private static readonly List<AsyncOperationHandle> s_activeHandles = new List<AsyncOperationHandle>(16);
    private static readonly HashSet<string> s_cachedKeys = new HashSet<string>();
    private static bool s_preloading;
    private static int s_preloadGeneration;
    /// <summary>
    /// 上一次预加载是否成功完成（供外层决定是否允许进入战斗）。
    /// 注意：若同一时刻发生重入，后续调用会等待前一个完成并直接复用该结果。
    /// </summary>
    public static bool LastPreloadSucceeded { get; private set; } = true;
    /// <summary>
    /// 上一次预加载失败原因（仅用于日志/排查）。
    /// </summary>
    public static string LastPreloadError { get; private set; } = null;
    public static bool IsPreloading => s_preloading;

    // WebGL/小游戏：并发过高容易导致峰值内存与卡顿；这里做限流并发
#if WECHAT_MINIGAME
    private const int MAX_CONCURRENT_LOADS = 1;
    private const int MAX_BATCH_DOWNLOAD_ATTEMPTS = 1;
    private const int MAX_LOAD_START_ATTEMPTS = 1;
    private const bool ALLOW_PER_KEY_DOWNLOAD_FALLBACK = false;
#else
    private const int MAX_CONCURRENT_LOADS = 3;
    private const int MAX_BATCH_DOWNLOAD_ATTEMPTS = 2;
    private const int MAX_LOAD_START_ATTEMPTS = 2;
    private const bool ALLOW_PER_KEY_DOWNLOAD_FALLBACK = true;
#endif
    // 每个网络/资源操作均使用非阻塞超时，避免小游戏端 Addressables handle 永远不结束。
    private const float DOWNLOAD_OPERATION_TIMEOUT_SECONDS = 20f;
    private const float LOAD_OPERATION_TIMEOUT_SECONDS = 20f;
    private const float PRELOAD_TOTAL_TIMEOUT_SECONDS = 30f;

    // 派生缓存：避免每局战斗都全表扫描 tb_unit_ref / tb_skill_ref
    // - soliderType -> (link/link01/bulletLink/vfx)
    // - skill effect keys（para7 中以 "Effect/" 开头的项）
    private static bool s_keyCachesBuilt;
    private static readonly Dictionary<int, List<string>> s_soliderTypeToKeys = new Dictionary<int, List<string>>(256);
    private static readonly HashSet<string> s_skillEffectKeys = new HashSet<string>();

    /// <summary>
    /// 收集“战斗可能需要的 Addressables keys”（不触发下载/加载）：
    /// - 供匹配动画阶段做“提前预下载依赖包”
    /// - 也供真正进入战斗前做完整 Preload（下载+LoadAsset）
    /// </summary>
    public static void CollectPreloadKeysForEnemyData(EnemyData enemyData, ISet<string> keys)
    {
        if (keys == null) return;
        if (enemyData == null) return;

        EnsureKeyCachesBuilt();

        // 收集本局可能用到的兵种类型（按双方阵容）
        HashSet<int> types = new HashSet<int>();
        AddTypes(types, enemyData.playerDataA);
        AddTypes(types, enemyData.playerDataB);

        foreach (var t in types)
        {
            if (!s_soliderTypeToKeys.TryGetValue(t, out var list) || list == null) continue;
            for (int i = 0; i < list.Count; i++)
            {
                var k = list[i];
                if (!string.IsNullOrEmpty(k)) keys.Add(k);
            }
        }

        // 技能表特效（Effect/xxx）
        foreach (var k in s_skillEffectKeys) keys.Add(k);

        // 固定战斗特效
        keys.Add("Effect/Boom");

        // RoundSkill UI
        keys.Add(RoundSkillAddressables.UI_RoundSkill);
    }

    public static IEnumerator PreloadForEnemyData(EnemyData enemyData, System.Action<float> onProgress = null)
    {
        // 默认先置为失败，只有跑到最后才置为成功
        LastPreloadSucceeded = false;
        LastPreloadError = null;

        // 防重入：同一帧/同一段流程里重复触发预热时，后续调用等待前一个完成即可
        if (s_preloading)
        {
            // WebGL/小游戏环境下不使用 WaitUntil，避免条件异常时造成“永远等待”的软死锁
            float start = Time.realtimeSinceStartup;
            while (s_preloading)
            {
                // 超时兜底：避免异常情况下卡死（按需可调大）
                if (Time.realtimeSinceStartup - start > 10f)
                {
                    Debug.LogWarning("[FightUnitPreload] 等待前一次预热超时，已跳过本次预热请求。");
                    LastPreloadSucceeded = false;
                    LastPreloadError = "等待前一次预热超时";
                    yield break;
                }
                yield return null;
            }
            // 复用上一轮预加载结果
            yield break;
        }
        s_preloading = true;
        int generation = ++s_preloadGeneration;
        float preloadStartedAt = Time.realtimeSinceStartup;
        LogDiagnostic($"start generation={generation}");

        if (enemyData == null)
        {
            s_preloading = false;
            LastPreloadSucceeded = true; // 无数据视为无需预加载
            yield break;
        }

        // 0) 收集 key（不触发下载/加载）
        HashSet<string> keys = new HashSet<string>();
        CollectPreloadKeysForEnemyData(enemyData, keys);

        if (keys.Count == 0)
        {
            s_preloading = false;
            LastPreloadSucceeded = true; // 无 key 视为无需预加载
            yield break;
        }

        // 3) 不显式 Initialize：在某些启动/切 UI 的时序下 InitializeAsync 可能返回 invalid handle。
        // 让 Addressables 在第一次 DownloadDependencies/LoadAsset 时自动初始化更稳（与 ResMgr.PrewarmAddressables 保持一致）。

        // 4) 预热：先把依赖包下载到本地缓存（抖音/WebGL 禁止 WaitForCompletion）
        //    这样后续 LoadAssetAsync 基本会命中本地缓存，避免边用边下。
        List<string> downloadKeys = new List<string>(keys.Count);
        foreach (var k in keys) downloadKeys.Add(k);

        // 4.0) 先判断是否真的需要下载：WebGL 下每次都调用 DownloadDependencies 会导致看起来“每次都在下载”
        // 使用 IEnumerable 重载（避免 IList<object> obsolete）
        long downloadBytes = 0;
        AsyncOperationHandle<long> sizeHandle = default;
        try
        {
            // 某些 Addressables 版本会把 IList<object> 重载标记 obsolete；
            // 这里显式走 IEnumerable 重载，并额外加 pragma 兜底，避免在不同分析器/编译器下出现误报。
#pragma warning disable CS0618
            // 使用 IEnumerable 重载，避免 IList<object> obsolete
            sizeHandle = Addressables.GetDownloadSizeAsync((System.Collections.IEnumerable)downloadKeys);
#pragma warning restore CS0618
        }
        catch
        {
            sizeHandle = default;
        }
        TrackActiveHandle(sizeHandle);
        if (sizeHandle.IsValid())
        {
            float sizeStart = Time.realtimeSinceStartup;
            while (!sizeHandle.IsDone && Time.realtimeSinceStartup - sizeStart <= DOWNLOAD_OPERATION_TIMEOUT_SECONDS)
            {
                if (Time.realtimeSinceStartup - preloadStartedAt > PRELOAD_TOTAL_TIMEOUT_SECONDS)
                {
                    ReleaseActiveHandle(sizeHandle);
                    FailPreload("Preload", "<batch>", "TotalTimeout", null);
                    yield break;
                }
                yield return null;
                if (generation != s_preloadGeneration) yield break;
            }
            if (sizeHandle.Status == AsyncOperationStatus.Succeeded)
            {
                downloadBytes = sizeHandle.Result;
            }
            else
            {
                Debug.LogWarning($"[FightUnitPreload] stage=GetDownloadSize key=<batch> status={sizeHandle.Status} exception={sizeHandle.OperationException}");
            }
            ReleaseActiveHandle(sizeHandle);
        }

        // 4.1) 下载依赖：优先批量下载（非 obsolete：IEnumerable keys + MergeMode）
        // 若平台偶发返回 invalid handle，再回退到逐 key 下载（与你们之前的策略一致）。
        if (downloadBytes > 0)
        {
            bool ok = false;
            AsyncOperationHandle downloadHandle = default;
            for (int attempt = 0; attempt < MAX_BATCH_DOWNLOAD_ATTEMPTS && !ok; attempt++)
            {
                try
                {
                    // 同上：显式 IEnumerable + pragma 兜底，避免误报 obsolete
#pragma warning disable CS0618
                    // 使用 IEnumerable 重载，避免 IList<object> obsolete
                    downloadHandle = Addressables.DownloadDependenciesAsync((System.Collections.IEnumerable)downloadKeys, Addressables.MergeMode.Union, false);
#pragma warning restore CS0618
                }
                catch
                {
                    downloadHandle = default;
                }
                TrackActiveHandle(downloadHandle);

                if (!downloadHandle.IsValid())
                {
                    yield return null;
                    if (generation != s_preloadGeneration) yield break;
                    continue;
                }

                float downloadStart = Time.realtimeSinceStartup;
                while (!downloadHandle.IsDone)
                {
                    if (Time.realtimeSinceStartup - preloadStartedAt > PRELOAD_TOTAL_TIMEOUT_SECONDS)
                    {
                        ReleaseActiveHandle(downloadHandle);
                        FailPreload("Preload", "<batch>", "TotalTimeout", null);
                        yield break;
                    }
                    if (Time.realtimeSinceStartup - downloadStart > DOWNLOAD_OPERATION_TIMEOUT_SECONDS)
                    {
                        Debug.LogWarning($"[FightUnitPreload] stage=DownloadDependenciesAsync(batch) key=<batch> status={downloadHandle.Status} exception={downloadHandle.OperationException} timeout={DOWNLOAD_OPERATION_TIMEOUT_SECONDS}s");
                        break;
                    }
                    float d = 0f;
                    try
                    {
                        var st = downloadHandle.GetDownloadStatus();
                        if (st.TotalBytes > 0) d = Mathf.Clamp01((float)st.DownloadedBytes / st.TotalBytes);
                        else d = Mathf.Clamp01(downloadHandle.PercentComplete);
                    }
                    catch
                    {
                        d = Mathf.Clamp01(downloadHandle.PercentComplete);
                    }

                    onProgress?.Invoke(d * 0.5f);
                    yield return null;
                    if (generation != s_preloadGeneration) yield break;
                }

                if (downloadHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    ok = true;
                }
                else
                {
                    Debug.LogError($"[FightUnitPreload] DownloadDependenciesAsync(batch) 失败: status={downloadHandle.Status}, err={(downloadHandle.IsValid() ? downloadHandle.OperationException : null)}");
                }

                ReleaseActiveHandle(downloadHandle);
                downloadHandle = default;
            }

            // WebGL/小游戏超时后底层请求未必真正停止；本轮直接失败，禁止立即 batch 重试或逐 key 叠加请求。
            if (!ok && !ALLOW_PER_KEY_DOWNLOAD_FALLBACK)
            {
                FailPreload("DownloadDependenciesAsync", "<batch>", "BatchFailedNoOverlapRetry", null);
                yield break;
            }

            if (!ok)
            {
                int dlTotal = downloadKeys.Count;
                int dlDone = 0;
                for (int i = 0; i < downloadKeys.Count; i++)
                {
                    string k = downloadKeys[i];
                    AsyncOperationHandle h = default;
                    Exception downloadStartException = null;
                    for (int attempt = 0; attempt < MAX_LOAD_START_ATTEMPTS; attempt++)
                    {
                        try { h = Addressables.DownloadDependenciesAsync(k, false); }
                        catch (Exception e) { h = default; downloadStartException = e; }
                        if (h.IsValid()) break;
                        yield return null;
                        if (generation != s_preloadGeneration) yield break;
                    }
                    TrackActiveHandle(h);

                    if (!h.IsValid())
                    {
                        FailPreload("DownloadDependenciesAsync", k, "InvalidHandle", downloadStartException);
                        yield break;
                    }

                    float keyDownloadStart = Time.realtimeSinceStartup;
                    while (!h.IsDone)
                    {
                        if (Time.realtimeSinceStartup - preloadStartedAt > PRELOAD_TOTAL_TIMEOUT_SECONDS)
                        {
                            ReleaseActiveHandle(h);
                            FailPreload("Preload", k, "TotalTimeout", null);
                            yield break;
                        }
                        if (Time.realtimeSinceStartup - keyDownloadStart > DOWNLOAD_OPERATION_TIMEOUT_SECONDS)
                        {
                            ReleaseActiveHandle(h);
                            FailPreload("DownloadDependenciesAsync", k, "Timeout", null);
                            yield break;
                        }
                        float p = (dlTotal > 0) ? ((dlDone + h.PercentComplete) / dlTotal) : 1f;
                        onProgress?.Invoke(p * 0.5f);
                        yield return null;
                        if (generation != s_preloadGeneration) yield break;
                    }

                    if (h.Status != AsyncOperationStatus.Succeeded)
                    {
                        Exception operationException = h.IsValid() ? h.OperationException : null;
                        string status = h.Status.ToString();
                        ReleaseActiveHandle(h);
                        FailPreload("DownloadDependenciesAsync", k, status, operationException);
                        yield break;
                    }

                    ReleaseActiveHandle(h);
                    dlDone++;
                    onProgress?.Invoke(((float)dlDone / dlTotal) * 0.5f);
                }
            }
            else
            {
                onProgress?.Invoke(0.5f);
            }
        }

        // 5) 限流并发加载 prefab 并写入缓存（提升加载速度，同时控制内存峰值）
        yield return null;
        if (generation != s_preloadGeneration) yield break;
        int total = keys.Count;
        int done = 0;

        Queue<string> toLoad = new Queue<string>(keys.Count);
        foreach (var key in keys)
        {
            if (ResMgr.Instance.HasAssetCache(key) && ResMgr.Instance.GetAssetCache<GameObject>(key) != null)
            {
                done++;
            }
            else
            {
                toLoad.Enqueue(key);
            }
        }
        // 先推一次进度（避免外部进度条停在 0）
        onProgress?.Invoke(0.5f + ((total > 0 ? (float)done / total : 1f) * 0.5f));

        List<AsyncOperationHandle<GameObject>> inflightHandles = new List<AsyncOperationHandle<GameObject>>(MAX_CONCURRENT_LOADS);
        List<string> inflightKeys = new List<string>(MAX_CONCURRENT_LOADS);
        List<float> inflightStartedAt = new List<float>(MAX_CONCURRENT_LOADS);
        bool fatalStartMore = false;
        string fatalStartKey = null;
        Exception fatalStartException = null;

        void TryStartMore()
        {
            while (inflightHandles.Count < MAX_CONCURRENT_LOADS && toLoad.Count > 0)
            {
                string key = toLoad.Dequeue();
                AsyncOperationHandle<GameObject> h = default;
                Exception loadStartException = null;
                // 非小游戏保留一次 invalid handle 启动重试；小游戏避免同帧重复发起。
                for (int attempt = 0; attempt < MAX_LOAD_START_ATTEMPTS; attempt++)
                {
                    try { h = Addressables.LoadAssetAsync<GameObject>(key); }
                    catch (Exception e) { h = default; loadStartException = e; }
                    if (h.IsValid()) break;
                }
                if (!h.IsValid())
                {
                    // 失败则直接中止：避免缺资源进入战斗造成更多异常
                    fatalStartMore = true;
                    fatalStartKey = key;
                    fatalStartException = loadStartException;
                    toLoad.Clear();
                    return;
                }
                inflightHandles.Add(h);
                inflightKeys.Add(key);
                inflightStartedAt.Add(Time.realtimeSinceStartup);
                TrackActiveHandle(h);
            }
        }

        TryStartMore();
        if (fatalStartMore)
        {
            ReleaseInflightHandles(inflightHandles);
            inflightKeys.Clear();
            inflightStartedAt.Clear();
            toLoad.Clear();
            FailPreload("LoadAssetAsync", fatalStartKey, "InvalidHandle", fatalStartException);
            yield break;
        }
        while (inflightHandles.Count > 0)
        {
            if (Time.realtimeSinceStartup - preloadStartedAt > PRELOAD_TOTAL_TIMEOUT_SECONDS)
            {
                string timeoutKeys = inflightKeys.Count > 0 ? string.Join(",", inflightKeys) : "<batch>";
                ReleaseInflightHandles(inflightHandles);
                inflightKeys.Clear();
                inflightStartedAt.Clear();
                toLoad.Clear();
                FailPreload("Preload", timeoutKeys, "TotalTimeout", null);
                yield break;
            }
            // 按完成情况回收
            for (int i = inflightHandles.Count - 1; i >= 0; i--)
            {
                var h = inflightHandles[i];
                string key = inflightKeys[i];
                if (!h.IsDone)
                {
                    if (Time.realtimeSinceStartup - inflightStartedAt[i] <= LOAD_OPERATION_TIMEOUT_SECONDS)
                        continue;

                    ReleaseInflightHandles(inflightHandles);
                    inflightKeys.Clear();
                    inflightStartedAt.Clear();
                    toLoad.Clear();
                    FailPreload("LoadAssetAsync", key, "Timeout", null);
                    yield break;
                }

                if (h.IsValid() && h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                {
                    if (ResMgr.Instance.HasAssetCache(key) && ResMgr.Instance.GetAssetCache<GameObject>(key) != null)
                    {
                        ReleaseActiveHandle(h);
                    }
                    else
                    {
                        ResMgr.Instance.SetAssetCache(key, h.Result, ResMgr.ResAssetSource.Addressables);
                        UntrackActiveHandle(h);
                        s_loadedHandles.Add(h);
                        s_cachedKeys.Add(key);
                    }
                }
                else
                {
                    Exception operationException = h.IsValid() ? h.OperationException : null;
                    string status = h.Status.ToString();
                    ReleaseInflightHandles(inflightHandles);
                    // 失败则直接中止：避免缺资源进入战斗
                    inflightKeys.Clear();
                    inflightStartedAt.Clear();
                    toLoad.Clear();
                    FailPreload("LoadAssetAsync", key, status, operationException);
                    yield break;
                }

                inflightHandles.RemoveAt(i);
                inflightKeys.RemoveAt(i);
                inflightStartedAt.RemoveAt(i);

                done++;
            }

            // 进度：done + inflight 平均 percent
            float inflightP = 0f;
            for (int i = 0; i < inflightHandles.Count; i++)
            {
                inflightP += Mathf.Clamp01(inflightHandles[i].PercentComplete);
            }
            if (inflightHandles.Count > 0) inflightP /= inflightHandles.Count;
            float pAll = (total > 0) ? Mathf.Clamp01(((float)done + inflightP) / total) : 1f;
            onProgress?.Invoke(0.5f + pAll * 0.5f);

            // 已完成资源先稳定一帧，再启动下一批；小游戏并发为 1，避免完成/解压峰值与下一次 Load 同帧叠加。
            yield return null;
            if (generation != s_preloadGeneration) yield break;
            TryStartMore();
            if (fatalStartMore)
            {
                ReleaseInflightHandles(inflightHandles);
                inflightKeys.Clear();
                inflightStartedAt.Clear();
                toLoad.Clear();
                FailPreload("LoadAssetAsync", fatalStartKey, "InvalidHandle", fatalStartException);
                yield break;
            }
        }

        // 若队列里还有（理论不会有），直接补齐 done
        while (toLoad.Count > 0)
        {
            toLoad.Dequeue();
            done++;
        }

        onProgress?.Invoke(1f);
        if (generation == s_preloadGeneration)
        {
            s_preloading = false;
            LastPreloadSucceeded = true;
            LogDiagnostic($"success generation={generation} elapsedMs={(Time.realtimeSinceStartup - preloadStartedAt) * 1000f:F0} keys={total}");
        }
    }

    /// <summary>
    /// 退出战斗时释放本次预加载的资源（清缓存 + Release handle），保证可卸载。
    /// 注意：仅释放本预加载器写入的 key；其他模块常驻资源不受影响。
    /// </summary>
    public static void ReleaseFightPreloadedAssets(bool unloadUnusedAssets = true)
    {
        // 极关键：先销毁/清空战斗对象池内的实例（包含 inactive 的缓存对象），再释放 Addressables handle 并触发 UnloadUnusedAssets。
        // 否则“池内实例仍存在，但其依赖资源（AnimatorController/AnimationClip/材质等）被卸载”会导致真机出现
        // Animator.runtimeAnimatorController == null、白图、特效丢失等问题。
        if (FightPoolMgr.Instance != null)
        {
            FightPoolMgr.Instance.ClearAll(true);
        }

        ReleaseTrackedPreloadedAssets(unloadUnusedAssets);
    }

    /// <summary>
    /// 加载页被取消、隐藏或替换时调用。不会影响已成功进入战斗后移交的资源。
    /// </summary>
    public static void CancelPreload(string reason)
    {
        if (!s_preloading && s_activeHandles.Count == 0) return;
        s_preloadGeneration++;
        Debug.LogWarning($"[FightUnitPreload] stage=Cancel key=<batch> status=Cancelled exception={reason}");
        ReleaseActiveHandles();
        ReleaseTrackedPreloadedAssets(false);
        LastPreloadSucceeded = false;
        LastPreloadError = $"stage=Cancel; key=<batch>; status=Cancelled; exception={reason}";
        s_preloading = false;
    }

    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    private static void LogDiagnostic(string message)
    {
        Debug.Log("[FightUnitPreload][Diag] " + message);
    }

    private static void FailPreload(string stage, string key, string status, Exception operationException)
    {
        LastPreloadSucceeded = false;
        LastPreloadError = $"stage={stage}; key={key ?? "<batch>"}; status={status}; exception={operationException}";
        Debug.LogError("[FightUnitPreload] " + LastPreloadError);
        // 已成功写入的缓存也属于本轮失败预热，必须释放，不能遗留到下次重试。
        ReleaseActiveHandles();
        ReleaseTrackedPreloadedAssets(false);
        s_preloading = false;
    }

    private static void ReleaseInflightHandles(List<AsyncOperationHandle<GameObject>> handles)
    {
        for (int i = 0; i < handles.Count; i++)
        {
            ReleaseActiveHandle(handles[i]);
        }
        handles.Clear();
    }

    private static void TrackActiveHandle(AsyncOperationHandle handle)
    {
        if (handle.IsValid()) s_activeHandles.Add(handle);
    }

    private static void UntrackActiveHandle(AsyncOperationHandle handle)
    {
        for (int i = s_activeHandles.Count - 1; i >= 0; i--)
        {
            if (s_activeHandles[i].Equals(handle))
            {
                s_activeHandles.RemoveAt(i);
                return;
            }
        }
    }

    private static void ReleaseActiveHandle(AsyncOperationHandle handle)
    {
        if (!handle.IsValid()) return;
        UntrackActiveHandle(handle);
        Addressables.Release(handle);
    }

    private static void ReleaseActiveHandles()
    {
        for (int i = 0; i < s_activeHandles.Count; i++)
        {
            if (s_activeHandles[i].IsValid()) Addressables.Release(s_activeHandles[i]);
        }
        s_activeHandles.Clear();
    }

    private static void ReleaseTrackedPreloadedAssets(bool unloadUnusedAssets)
    {
        // 1) 清理 ResMgr 缓存（避免业务层继续持有强引用）
        foreach (var key in s_cachedKeys)
        {
            if (ResMgr.Instance != null) ResMgr.Instance.RemoveBorrowedAddressableCache(key);
        }
        s_cachedKeys.Clear();

        // 2) Release Addressables handles（减少 bundle 引用计数，允许卸载）
        for (int i = 0; i < s_loadedHandles.Count; i++)
        {
            var h = s_loadedHandles[i];
            if (h.IsValid())
            {
                Addressables.Release(h);
            }
        }
        s_loadedHandles.Clear();

        // 3) 触发一次卸载（异步进行，不阻塞主线程）
        if (unloadUnusedAssets)
        {
            Resources.UnloadUnusedAssets();
        }
    }

    private static void AddTypes(HashSet<int> set, FightPlayerData playerData)
    {
        if (set == null || playerData == null || playerData.typeAndLvDic == null) return;
        foreach (var kv in playerData.typeAndLvDic)
        {
            set.Add(kv.Key);
        }
    }

    /// <summary>
    /// 构建派生缓存：避免每局都扫全表 + 分配大量临时对象。
    /// RefMgr 内部本身会缓存 tb_xxx_ref，因此这里也用“进程级别一次性缓存”即可。
    /// </summary>
    private static void EnsureKeyCachesBuilt()
    {
        if (s_keyCachesBuilt) return;
        s_keyCachesBuilt = true;

        s_soliderTypeToKeys.Clear();
        s_skillEffectKeys.Clear();

        // 1) tb_unit_ref: soliderType -> keys（link/link01/bulletLink/vfx）
        Dictionary<int, SoliderRef> soliderRefs = null;
        try { soliderRefs = RefMgr.Instance.GetSoliderRefs(); } catch { soliderRefs = null; }
        if (soliderRefs != null)
        {
            foreach (var r in soliderRefs.Values)
            {
                if (r == null) continue;
                int t = r.soliderType;
                if (!s_soliderTypeToKeys.TryGetValue(t, out var list) || list == null)
                {
                    list = new List<string>(8);
                    s_soliderTypeToKeys[t] = list;
                }

                // 兵种 prefab
                if (!string.IsNullOrEmpty(r.link)) list.Add(r.link);
                if (!string.IsNullOrEmpty(r.link01)) list.Add(r.link01);
                // 子弹（FlyOrb）
                if (!string.IsNullOrEmpty(r.bulletLink)) list.Add(r.bulletLink);
                // 受击/命中特效（已迁移到 Addressables，必须预热进 ResMgr 缓存）
                if (!string.IsNullOrEmpty(r.vfx)) list.Add(r.vfx);
            }
        }

        // 2) tb_skill_ref: para7 中的 Effect/xxx
        Dictionary<int, SkillRef> skillRefs = null;
        try { skillRefs = RefMgr.Instance.GetSkillRefs(); } catch { skillRefs = null; }
        if (skillRefs != null)
        {
            foreach (var s in skillRefs.Values)
            {
                if (s == null) continue;
                if (string.IsNullOrEmpty(s.para7)) continue;
                if (!s.para7.StartsWith("Effect/")) continue;
                s_skillEffectKeys.Add(s.para7);
            }
        }
    }
}
