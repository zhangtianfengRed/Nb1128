using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class ResMgr : BaseMgr<ResMgr>, IMgr
{
    public enum ResAssetSource
    {
        Unknown = 0,
        Resources = 1,
        Addressables = 2,
    }

    private Dictionary<string, object> assetDic; // 缓存：Resources/Addressables 预热写入
    private Dictionary<string, ResAssetSource> assetSourceDic; // 资源来源：Resources/Addressables
    private readonly Dictionary<string, AsyncOperationHandle> ownedAssetHandles = new Dictionary<string, AsyncOperationHandle>();
    private static bool s_addressablesInitialized;

    // CDN 预下载（label）状态：用于做“后台静默下载”，并确保同一个 label 不会重复发起请求。
    private class CdnPredownloadTask
    {
        public int state; // 0=none, 1=running, 2=succeeded
        public bool lastAttemptFailed;
        public string error;
        public float retryDelay;
        public MonoBehaviour owner;
        public int generation;
        public AsyncOperationHandle<long> sizeHandle;
        public AsyncOperationHandle downloadHandle;
    }
    private static readonly Dictionary<string, CdnPredownloadTask> s_cdnPredownloadTasks =
        new Dictionary<string, CdnPredownloadTask>(StringComparer.OrdinalIgnoreCase);

    public override void Init()
    {
        base.Init();
        // Loading/ExecuteAlways UI can warm resources before manager initialization.
        // Keep those entries and their ownership instead of abandoning loaded handles.
        this.assetDic ??= new Dictionary<string, object>();
        this.assetSourceDic ??= new Dictionary<string, ResAssetSource>();
    }

    public override void InitData()
    {
        base.InitData();
    }

    public bool IsCdnPredownloadRunning(string label) => GetCdnTask(label, createIfMissing: false)?.state == 1;
    public bool IsCdnPredownloadSucceeded(string label) => GetCdnTask(label, createIfMissing: false)?.state == 2;
    /// <summary>
    /// 最近一次尝试是否失败（即使失败，这个后台任务也会继续重试，不应影响流程）。
    /// </summary>
    public bool IsCdnPredownloadFailed(string label) => GetCdnTask(label, createIfMissing: false)?.lastAttemptFailed == true;
    public string GetCdnPredownloadError(string label) => GetCdnTask(label, createIfMissing: false)?.error;

    private static CdnPredownloadTask GetCdnTask(string label, bool createIfMissing)
    {
        if (string.IsNullOrEmpty(label)) return null;
        if (s_cdnPredownloadTasks.TryGetValue(label, out var t) && t != null)
            return t;
        if (!createIfMissing) return null;
        t = new CdnPredownloadTask { state = 0, lastAttemptFailed = false, error = null, retryDelay = 2f };
        s_cdnPredownloadTasks[label] = t;
        return t;
    }

    /// <summary>
    /// 启动 Addressables label 的依赖预下载（只下载，不 LoadAsset），全局只会执行一次（同 label）。
    /// 用途：后台静默下载，让后续战斗/预热流程命中缓存（GetDownloadSizeAsync=0）从而跳过下载。
    /// </summary>
    public IEnumerator StartCdnPredownloadLabelOnce(string label, Action<float> onProgress = null, bool fatalOnFailure = false, MonoBehaviour owner = null)
    {
        if (string.IsNullOrEmpty(label))
            yield break;

        var task = GetCdnTask(label, createIfMissing: true);
        if (task == null) yield break;

        // 若已对同一 label 执行过（成功/进行中），直接复用（不再重复发起请求）
        if (task.state == 1 || task.state == 2)
            yield break;

        task.state = 1;
        task.owner = owner;
        int generation = ++task.generation;
        task.error = null;
        task.lastAttemptFailed = false;
        if (task.retryDelay <= 0.01f) task.retryDelay = 2f;

        // 静默下载要求：
        // - 背景模式下失败不应触发致命弹窗，而是退避重试，直到成功（不会阻断游戏流程）
        // - 只有在“关键路径”调用并且 fatalOnFailure=true 时，才允许失败后要求重启
        const float RETRY_DELAY_MAX = 60f;
        const float OPERATION_TIMEOUT = 60f;
        try
        {
        while (true)
        {
            task.lastAttemptFailed = false;
            task.error = null;

            // 先算大小，若为 0 直接成功
            long bytes = -1;
            try { task.sizeHandle = QueryCdnDownloadSize(label); }
            catch (Exception e) { task.error = e.Message; }
            if (task.sizeHandle.IsValid())
            {
                float started = Time.realtimeSinceStartup;
                while (!task.sizeHandle.IsDone && Time.realtimeSinceStartup - started < OPERATION_TIMEOUT)
                {
                    yield return null;
                    if (task.generation != generation) yield break;
                }
                if (task.sizeHandle.IsDone && task.sizeHandle.Status == AsyncOperationStatus.Succeeded)
                    bytes = task.sizeHandle.Result;
                else
                    task.error = task.sizeHandle.IsDone ? task.sizeHandle.OperationException?.Message ?? "Size query failed" : "Size query timed out";
                Addressables.Release(task.sizeHandle);
                task.sizeHandle = default;
            }
            else task.error ??= "GetDownloadSizeAsync(label) invalid handle";

            if (bytes == 0)
            {
                task.state = 2;
                onProgress?.Invoke(1f);
                yield break;
            }

            AsyncOperationHandle dl = default;
            if (bytes > 0)
            {
                try { dl = task.downloadHandle = DownloadCdnDependencies(label); }
                catch (Exception e) { task.error = e.Message; }
            }

            if (!dl.IsValid())
            {
                task.lastAttemptFailed = true;
                task.error ??= "DownloadDependenciesAsync(label) invalid handle";
            }
            else
            {
                float started = Time.realtimeSinceStartup;
                while (!dl.IsDone && Time.realtimeSinceStartup - started < OPERATION_TIMEOUT)
                {
                    float p = 0f;
                    try
                    {
                        var st = dl.GetDownloadStatus();
                        if (st.TotalBytes > 0) p = Mathf.Clamp01((float)st.DownloadedBytes / st.TotalBytes);
                        else p = Mathf.Clamp01(dl.PercentComplete);
                    }
                    catch
                    {
                        p = Mathf.Clamp01(dl.PercentComplete);
                    }
                    onProgress?.Invoke(p);
                    yield return null;
                    if (task.generation != generation) yield break;
                }

                if (dl.IsDone && dl.Status == AsyncOperationStatus.Succeeded)
                {
                    if (dl.IsValid()) Addressables.Release(dl);
                    task.downloadHandle = default;
                    task.state = 2;
                    onProgress?.Invoke(1f);
                    yield break;
                }

                task.lastAttemptFailed = true;
                task.error = !dl.IsDone ? "Download timed out" : dl.OperationException != null ? dl.OperationException.Message : "Download failed";
            }

            if (dl.IsValid()) Addressables.Release(dl);
            task.downloadHandle = default;
            Debug.LogWarning($"[ResMgr] CDN predownload attempt failed label={label}, err={task.error}; retry={task.retryDelay}s");

            // 关键路径才致命：否则永远重试（后台静默下载）
            if (fatalOnFailure)
            {
                // 允许外部决定“失败是否必须重启”；这里按要求仅在 fatal=true 时触发
                PlatformMgr.Instance.RequireRestartForAddressablesFailure($"CDN 预下载失败 label={label}, err={task.error}");
                task.state = 0;
                yield break;
            }

            // 退避等待，避免在网络异常/平台限制时疯狂重试
            float wait = Mathf.Clamp(task.retryDelay, 1f, RETRY_DELAY_MAX);
            task.retryDelay = Mathf.Min(RETRY_DELAY_MAX, task.retryDelay * 2f);
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < wait)
            {
                yield return null;
                if (task.generation != generation) yield break;
            }
        }
        }
        finally
        {
            if (task.generation == generation)
            {
                ReleaseCdnTaskHandles(task);
                if (task.state == 1) task.state = 0;
                task.owner = null;
            }
        }
    }

    private static void ReleaseCdnTaskHandles(CdnPredownloadTask task)
    {
        if (task.sizeHandle.IsValid()) Addressables.Release(task.sizeHandle);
        if (task.downloadHandle.IsValid()) Addressables.Release(task.downloadHandle);
        task.sizeHandle = default;
        task.downloadHandle = default;
    }

    // Narrow overridable boundaries let regression tests supply completed handles,
    // without accessing the network or touching the user's Addressables cache.
    protected virtual AsyncOperationHandle<long> QueryCdnDownloadSize(string label)
        => Addressables.GetDownloadSizeAsync((object)label);

    protected virtual AsyncOperationHandle DownloadCdnDependencies(string label)
        => Addressables.DownloadDependenciesAsync((object)label, false);

    public void CancelCdnPredownloads(MonoBehaviour owner)
    {
        if (ReferenceEquals(owner, null)) return;
        foreach (var task in s_cdnPredownloadTasks.Values)
        {
            if (task.state != 1 || !ReferenceEquals(task.owner, owner)) continue;
            ++task.generation;
            ReleaseCdnTaskHandles(task);
            task.state = 0;
            task.owner = null;
            task.error = "Cancelled by loading owner";
        }
    }

    /// <summary>
    /// 仅写入缓存，不触发加载。
    /// Addressables/预加载流程应把资源写入缓存，业务层通过 GetAssetCache 同步取缓存。
    /// </summary>
    public void SetAssetCache(string key, UnityEngine.Object asset, ResAssetSource source = ResAssetSource.Unknown)
    {
        if (string.IsNullOrEmpty(key) || asset == null)
        {
            return;
        }
        // 允许在 MgrCenter.Init 前调用（如 Loading 阶段的预热）
        if (this.assetDic == null)
        {
            this.assetDic = new Dictionary<string, object>();
        }
        if (this.assetSourceDic == null)
        {
            this.assetSourceDic = new Dictionary<string, ResAssetSource>();
        }
        if (this.ownedAssetHandles.ContainsKey(key) &&
            this.assetDic.TryGetValue(key, out object cached) && ReferenceEquals(cached, asset))
        {
            return;
        }

        this.ReleaseOwnedAssetHandle(key);
        this.assetDic[key] = asset;
        this.assetSourceDic[key] = source;
    }

    // Transfers this load's reference to the cache or releases it if another load already populated the key.
    private T CacheLoadedAddressable<T>(string key, AsyncOperationHandle<T> handle) where T : UnityEngine.Object
    {
        if (this.assetDic != null && this.assetDic.TryGetValue(key, out object cached) &&
            cached is T existing && existing != null)
        {
            Addressables.Release(handle);
            return existing;
        }

        T asset = handle.Result;
        this.SetAssetCache(key, asset, ResAssetSource.Addressables);
        this.ownedAssetHandles[key] = handle;
        return asset;
    }

    private void ReleaseOwnedAssetHandle(string key)
    {
        if (!this.ownedAssetHandles.TryGetValue(key, out AsyncOperationHandle handle)) return;
        this.ownedAssetHandles.Remove(key);
        if (handle.IsValid()) Addressables.Release(handle);
    }

    // The fight preloader retains and releases the handle for these borrowed cache entries.
    internal void RemoveBorrowedAddressableCache(string key)
    {
        if (this.ownedAssetHandles.ContainsKey(key) || this.assetSourceDic == null ||
            !this.assetSourceDic.TryGetValue(key, out ResAssetSource source) ||
            source != ResAssetSource.Addressables) return;
        this.RemoveAssetCache(key);
    }

    public bool HasAssetCache(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        if (this.assetDic == null) return false;
        return this.assetDic != null && this.assetDic.ContainsKey(key);
    }

    public void RemoveAssetCache(string key)
    {
        if (string.IsNullOrEmpty(key) || this.assetDic == null)
        {
            return;
        }
        this.assetDic.Remove(key);
        this.assetSourceDic?.Remove(key);
        this.ReleaseOwnedAssetHandle(key);
    }

    /// <summary>
    /// 释放缓存中的单个资源：
    /// - Resources 资源：Resources.UnloadAsset
    /// - Addressables 资源：只释放 ResMgr 持有的加载句柄
    /// </summary>
    public void ReleaseAssetCache(string key, bool unloadUnusedAssets = false)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (this.assetDic == null) return;

        bool hadAsset = this.assetDic.TryGetValue(key, out object obj);
        bool fromResources = this.assetSourceDic != null &&
                             this.assetSourceDic.TryGetValue(key, out ResAssetSource source) &&
                             source == ResAssetSource.Resources;
        this.RemoveAssetCache(key);
        if (!hadAsset) return;

        try
        {
            var uObj = obj as UnityEngine.Object;
            if (uObj != null)
            {
                if (fromResources)
                {
                    try
                    {
                        // 注意：Resources.UnloadAsset 只能用于“单个资源资产”(Texture/AudioClip/Material/AnimationClip 等)，
                        // 不能用于 GameObject/Component（包括 prefab）/AssetBundle/引擎 GameManager 类对象。
                        // 这些对象的释放应通过 Destroy/AssetBundle.Unload，或移除引用后再 UnloadUnusedAssets。
                        if (!(uObj is GameObject) && !(uObj is Component) && !(uObj is AssetBundle))
                        {
                            Resources.UnloadAsset(uObj);
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }

        if (unloadUnusedAssets)
        {
            Resources.UnloadUnusedAssets();
        }
    }

    /// <summary>
    /// 批量释放缓存资源。
    /// </summary>
    public void ReleaseAssetCaches(IEnumerable<string> keys, bool unloadUnusedAssets = true)
    {
        if (keys == null) return;
        foreach (var k in keys)
        {
            ReleaseAssetCache(k, unloadUnusedAssets: false);
        }
        if (unloadUnusedAssets)
        {
            Resources.UnloadUnusedAssets();
        }
    }

    public T GetAssetCache<T>(string name, string suffix = "") where T : UnityEngine.Object
    {
        // 检查空值，避免传入空字符串导致InvalidKeyException
        if (string.IsNullOrEmpty(name))
        {
            Debug.LogWarning($"ResMgr.GetAssetCache: 传入的name参数为空，返回null");
            return null;
        }

        if (this.assetDic != null && this.assetDic.ContainsKey(name))
        {
            return this.assetDic[name] as T;
        }

        // 使用Resources加载资源
        string resourcePath = name;
        if (!string.IsNullOrEmpty(suffix) && !resourcePath.EndsWith(suffix))
        {
            resourcePath = name + suffix;
        }

        T asset = null;
        
        try
        {
            asset = Resources.Load<T>(resourcePath);
            if (asset != null)
            {
                this.SetAssetCache(name, asset, ResAssetSource.Resources);
            }
            else
            {
                Debug.LogWarning($"无法加载Resources资源: {resourcePath}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"加载Resources资源时发生错误: {resourcePath}, 错误: {e.Message}");
        }

        return asset;
    }

    /// <summary>
    /// 预热 Addressables 资源：
    /// - downloadDependencies=true：先把依赖包下载到本地缓存（适合抖音/WebGL）
    /// - loadAssets=true：再把资源加载并写入 ResMgr 缓存（保证后续同步 GetAssetCache 命中）
    /// </summary>
    public IEnumerator PrewarmAddressables(
        IEnumerable<string> keys,
        Action<float> onProgress = null,
        bool downloadDependencies = true,
        bool loadAssets = true,
        bool fatalOnFailure = true)
    {
        // 允许在 MgrCenter.Init 前调用：懒初始化缓存
        if (this.assetDic == null)
        {
            this.assetDic = new Dictionary<string, object>();
        }

        if (keys == null)
        {
            yield break;
        }

        // 去重+过滤空 key
        HashSet<string> unique = new HashSet<string>();
        foreach (var k in keys)
        {
            if (!string.IsNullOrEmpty(k)) unique.Add(k);
        }
        if (unique.Count == 0)
        {
            onProgress?.Invoke(1f);
            yield break;
        }

        // 1) 不显式 Initialize：
        // 在部分启动时序/平台上，InitializeAsync 可能返回 invalid handle；
        // 让 Addressables 在第一次 DownloadDependencies/LoadAsset 时自动初始化更稳。

        // 2) DownloadDependencies（0%~50%）
        if (downloadDependencies)
        {
            // 使用 string 列表 + IEnumerable 重载，避免 IList<object> obsolete
            List<string> downloadKeys = new List<string>(unique.Count);
            foreach (var k in unique) downloadKeys.Add(k);

            // 先判断是否需要下载：如果下载大小为 0，说明依赖已在缓存中，跳过下载步骤
            long downloadBytes = 0;
            AsyncOperationHandle<long> sizeHandle = default;
            try
            {
#pragma warning disable CS0618 // 兜底：避免不同分析器对 Addressables obsolete 的误报
                sizeHandle = Addressables.GetDownloadSizeAsync((System.Collections.IEnumerable)downloadKeys);
#pragma warning restore CS0618
            }
            catch
            {
                sizeHandle = default;
            }
            if (sizeHandle.IsValid())
            {
                yield return sizeHandle;
                if (sizeHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    downloadBytes = sizeHandle.Result;
                }
                Addressables.Release(sizeHandle);
            }

            // NOTE: IList<object> + MergeMode 的重载在部分 Addressables 版本会被标记 obsolete；
            // 这里改为逐个 key 下载依赖（与 Loading.cs 一致），避免 obsolete 警告，同时依赖仍会进入缓存。
            if (downloadBytes > 0)
            {
                int dlTotal = downloadKeys.Count;
                int dlDone = 0;
                foreach (var k in downloadKeys)
                {
                    AsyncOperationHandle h = default;
                    // 兜底：若平台偶发返回 invalid handle，等待一帧后重试一次
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        try
                        {
#pragma warning disable CS0618 // 某些 Addressables 版本会将部分重载标记 obsolete；这里按 key 逐个下载，保留兼容
                            h = Addressables.DownloadDependenciesAsync(k, false);
#pragma warning restore CS0618
                        }
                        catch
                        {
                            h = default;
                        }
                        if (h.IsValid()) break;
                        yield return null;
                    }

                    if (!h.IsValid())
                    {
                        Debug.LogError("[ResMgr.PrewarmAddressables] DownloadDependenciesAsync(key) 返回无效 handle（invalid operation handle）");
                        if (fatalOnFailure)
                            PlatformMgr.Instance.RequireRestartForAddressablesFailure("PrewarmAddressables 下载句柄无效");
                        yield break;
                    }

                    while (!h.IsDone)
                    {
                        float p = (dlTotal > 0) ? ((dlDone + h.PercentComplete) / dlTotal) : 1f;
                        onProgress?.Invoke(p * 0.5f);
                        yield return null;
                    }

                    if (h.Status != AsyncOperationStatus.Succeeded)
                    {
                        Debug.LogError($"[ResMgr.PrewarmAddressables] DownloadDependenciesAsync(key) 失败: key={k}, status={h.Status}, err={(h.IsValid() ? h.OperationException : null)}");
                        if (h.IsValid()) Addressables.Release(h);
                        // 预热阶段依赖包下载失败：
                        // - 启动/战斗前的关键路径：通常意味着后续资源无法正常运行，要求重启（原生弹窗）
                        // - 匹配动画等“提前预下载”阶段：允许失败仅打日志，不阻断流程
                        if (fatalOnFailure)
                        PlatformMgr.Instance.RequireRestartForAddressablesFailure($"PrewarmAddressables 下载失败 key={k}");
                        yield break;
                    }

                    Addressables.Release(h);
                    dlDone++;
                    onProgress?.Invoke(((float)dlDone / dlTotal) * 0.5f);
                }
            }
            s_addressablesInitialized = true; // 走到这里说明 Addressables 已经可用
        }

        // 3) LoadAssetAsync + 写缓存（50%~100%）
        if (loadAssets)
        {
            int total = unique.Count;
            int done = 0;
            foreach (var key in unique)
            {
                if (!this.HasAssetCache(key))
                {
                    AsyncOperationHandle<UnityEngine.Object> h = default;
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        h = Addressables.LoadAssetAsync<UnityEngine.Object>(key);
                        if (h.IsValid())
                        {
                            break;
                        }
                        yield return null;
                    }
                    if (!h.IsValid())
                    {
                        Debug.LogError($"[ResMgr.PrewarmAddressables] LoadAssetAsync 返回无效 handle: key={key}");
                        if (fatalOnFailure)
                            PlatformMgr.Instance.RequireRestartForAddressablesFailure($"PrewarmAddressables 加载句柄无效 key={key}");
                        yield break;
                    }
                    yield return h;
                    if (h.IsValid() && h.Status == AsyncOperationStatus.Succeeded && h.Result != null)
                    {
                        this.CacheLoadedAddressable(key, h);
                    }
                    else
                    {
                        Debug.LogError($"[ResMgr.PrewarmAddressables] LoadAssetAsync 失败: key={key}, status={h.Status}, err={(h.IsValid() ? h.OperationException : null)}");
                        if (h.IsValid()) Addressables.Release(h);
                        if (fatalOnFailure)
                        PlatformMgr.Instance.RequireRestartForAddressablesFailure($"PrewarmAddressables 加载失败 key={key}");
                        yield break;
                    }
                }

                done++;
                onProgress?.Invoke(0.5f + ((float)done / total) * 0.5f);
            }
        }

        onProgress?.Invoke(1f);
    }

    /// <summary>
    /// Addressables 异步加载（禁止 WaitForCompletion），加载成功后写入缓存，供业务层继续用 GetAssetCache 同步取。
    /// 展示型 UI 可直接 await 这个方法。
    /// </summary>
    public async Task<T> GetOrLoadAddressableAsync<T>(string key) where T : UnityEngine.Object
    {
        if (string.IsNullOrEmpty(key))
        {
            Debug.LogWarning("ResMgr.GetOrLoadAddressableAsync: key 为空");
            return null;
        }

        // Initialize（只用状态位，不依赖旧 handle）
        if (!s_addressablesInitialized)
        {
            try
            {
                var init = Addressables.InitializeAsync();
                await init.Task;
                if (init.IsValid() && init.Status == AsyncOperationStatus.Succeeded)
                {
                    s_addressablesInitialized = true;
                }
            }
            catch
            {
                // ignore：后续 LoadAssetAsync 也会报错并输出日志
            }
        }

        if (this.assetDic != null && this.assetDic.TryGetValue(key, out object cached))
        {
            T cachedT = cached as T;
            if (cachedT != null)
            {
                return cachedT;
            }
        }

        // 兼容：编辑器/未迁移资源仍在 Resources 的场景，优先走 Resources（更快，且不依赖 Addressables 初始化）
        T res = null;
        try
        {
            res = Resources.Load<T>(key);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"ResMgr.GetOrLoadAddressableAsync: Resources.Load 异常 key={key}, err={e.Message}");
        }
        if (res != null)
        {
            this.SetAssetCache(key, res, ResAssetSource.Resources);
            return res;
        }

        AsyncOperationHandle<T> handle = default;
        try
        {
            handle = Addressables.LoadAssetAsync<T>(key);
            T asset = await handle.Task;
            if (handle.Status == AsyncOperationStatus.Succeeded && asset != null)
            {
                T result = this.CacheLoadedAddressable(key, handle);
                handle = default;
                return result;
            }

            Debug.LogError($"ResMgr.GetOrLoadAddressableAsync: Addressables 加载失败 key={key}, status={handle.Status}, err={handle.OperationException}");
            return null;
        }
        catch (Exception e)
        {
            Debug.LogError($"ResMgr.GetOrLoadAddressableAsync: Addressables 加载异常 key={key}, err={e}");
            return null;
        }
        finally
        {
            // 未移交缓存的操作仍由本方法释放，包括成功但没有返回资源的操作。
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
        }
    }
}
