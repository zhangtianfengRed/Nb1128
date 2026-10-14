using System.Collections;
using System.Collections.Generic;
using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
/// <summary>
/// 音效
/// 长工
/// 2023-06-06 10:17
/// </summary>
public class SoundMgr : BaseMgr<SoundMgr>, IMgr
{
    //
    public GameSoundData data;

    /// <summary>
    /// 记录最近一次请求的背景音乐类型：
    /// true = 主界面BGM；false = 战斗BGM。
    /// 用于解决 SoundCenter 尚未订阅事件时错过首次切歌的问题。
    /// </summary>
    private bool lastBgMusicFlag = true;

    public bool LastBgMusicFlag => this.lastBgMusicFlag;

    //
    private Dictionary<int, SoundRef> soundDic;
    private Dictionary<int, List<SoundRef>> soundDicByType;
    private bool hasLoggedSoundDicNull = false;
    private readonly HashSet<int> missingSoundIdLog = new HashSet<int>();
    // private List<SoundRef> excavateList;
    public event System.Action<SoundRef> PlayAudio;//
    public event System.Action ChangeBgMusicClose;//
    public event System.Action<bool> ChangeBgMusic;//

    // ===== AudioSource 创建/管理（Pool + GameObject）=====
    private GameObject audioRoot;
    private MonoBehaviour coroutineHost;
    private AudioSource bgAudio;
    private bool bgmInitialized = false;
    private bool currentBgmFlag = true;

    private readonly Queue<AudioSource> sfxFree = new Queue<AudioSource>();
    private readonly HashSet<AudioSource> sfxInUse = new HashSet<AudioSource>();
    private readonly Dictionary<AudioSource, string> sfxUrlBySource = new Dictionary<AudioSource, string>();
    private readonly Dictionary<string, AudioSource> sfxSourceByUrl = new Dictionary<string, AudioSource>();
    // 每次占用同一个 AudioSource 播放时递增，用于避免“旧协程”把新一轮播放的通道误回收/重复回收
    private readonly Dictionary<AudioSource, int> sfxPlayTokenBySource = new Dictionary<AudioSource, int>();
    private int sfxCreatedCount = 0;

    // ===== Addressables 异步音频加载（完全迁移后不再走 Resources.Load）=====
    private readonly Dictionary<string, AsyncOperationHandle<AudioClip>> clipHandleByKey = new Dictionary<string, AsyncOperationHandle<AudioClip>>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<Action<AudioClip>>> clipCallbacksByKey = new Dictionary<string, List<Action<AudioClip>>>(StringComparer.OrdinalIgnoreCase);
    // SFX 加载中计数（按 key 计数，避免“旧回调提前 return 导致 key 永久卡在 loading”）
    // - PlaySfx 每发起一次播放请求就 +1
    // - 对应的 RequestClipAsync 回调无论是否因 token/url 不匹配而被忽略，都必须 -1
    // - 当计数归零时，才认为 key 不再处于“加载中”
    private readonly Dictionary<string, int> sfxLoadingCountByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    private int bgmPlayToken = 0;
    private string bgmKey = string.Empty;

    public override void Init()
    {
        base.Init();
        this.data = new GameSoundData();

        Dictionary<int, SoundRef> Refs = RefMgr.Instance.GetSoundRefs();
        this.soundDicByType = new Dictionary<int, List<SoundRef>>();
        foreach (var item in Refs.Values)
        {
            if (!this.soundDicByType.ContainsKey(item.type))
            {
                this.soundDicByType[item.type] = new List<SoundRef>();
            }
            this.soundDicByType[item.type].Add(item);
        }
        this.soundDic = Refs;
    }
    public override void InitData()
    {
        base.InitData();

        // Unity 约定 AudioListener.volume 范围为 [0,1]（全局音量倍率）
        // 这里设为 1，具体音量交由 SoundRef.volume 控制
        AudioListener.volume = 1f;

        this.EnsureAudioRoot();
    }

    private void EnsureAudioRoot()
    {
        if (this.audioRoot != null) return;

        this.audioRoot = new GameObject("SoundMgr_AudioRoot");
        UnityEngine.Object.DontDestroyOnLoad(this.audioRoot);

        // BGM 独立通道
        GameObject bgObj = new GameObject("BGM");
        bgObj.transform.SetParent(this.audioRoot.transform, false);
        this.bgAudio = bgObj.AddComponent<AudioSource>();
        this.bgAudio.loop = true;
        this.bgAudio.playOnAwake = false;
    }

    /// <summary>
    /// 设置协程宿主（复用现有 MonoBehaviour，例如 SoundCenter/PublicScript）。
    /// </summary>
    public void SetCoroutineHost(MonoBehaviour host)
    {
        this.coroutineHost = host;
    }

    private MonoBehaviour GetCoroutineHost()
    {
        if (this.coroutineHost != null) return this.coroutineHost;
        // 兜底：尽量复用已有常驻脚本（避免新增 Runner 组件）
        if (PublicScript.Instance != null) return PublicScript.Instance;
        return null;
    }

    /// <summary>
    /// 外部兜底：确保 AudioRoot 存在，且 BGM 状态与设置一致
    /// </summary>
    public void EnsureAudioAlive()
    {
        this.EnsureAudioRoot();
        this.EnsureBgmState();
    }

    public void EnsureBgmState()
    {
        this.EnsureAudioRoot();
        if (!this.bgmInitialized || this.bgAudio == null || this.bgAudio.clip == null)
        {
            // 没有初始化过 BGM：用最近一次请求的 flag 补一次
            this.PlayBgmByFlag(this.lastBgMusicFlag);
            return;
        }
        this.ApplyBgmMuteBySetting();
    }

    /// <summary>
    /// 
    /// </summary>
    public SoundRef GetRefById(int id)
    {
        // HurtData/optional skill sounds use the default 0 to mean no sound.
        // It is not an asset lookup failure, including before manager initialization.
        if (id == 0) return null;

        if (this.soundDic == null)
        {
            if (!this.hasLoggedSoundDicNull)
            {
                Debug.LogError($"[SoundMgr] soundDic 为空，SoundMgr.Init 可能未调用或音频配置未加载。id={id}");
                this.hasLoggedSoundDicNull = true;
            }
            return null;
        }

        if (!this.soundDic.TryGetValue(id, out var soundRef) || soundRef == null)
        {
            if (this.missingSoundIdLog.Add(id))
            {
                bool isBgm = (id == SoundId.MainBg || id == SoundId.FightBg);
                Debug.LogWarning($"[SoundMgr] 未找到 SoundRef：id={id}{(isBgm ? " (BGM)" : "")}");
            }
            return null;
        }

        return soundRef;
    }
    /// <summary>
    /// 
    /// </summary>
    public int GetResourseId(EPlayerResourseType resType)
    {
        int id = 1015;
        // if (resType == EPlayerResourseType.Gold)
        // {
        // }
        // else if (resType == EPlayerResourseType.Coral)
        // {
        //     id = 1016;
        // }
        return id;
    }
    /// <summary>
    /// 获取挖掘
    /// </summary>
    // public SoundRef GetExcavateRef()
    // {
    //     int index = NumberUtils.GetRange(0, this.excavateList.Count);
    //     return this.excavateList[index];
    // }

    /// <summary>
    /// 
    /// </summary>
    public void Play(string url, AudioSource audioSource, float speed, float volume)
    {
        if (audioSource == null) return;

        // 重要：pitch=0 会导致 Unity 音频“播放但时间不前进”，AudioSource.isPlaying 可能长期为 true，
        // 从而把 SoundCenter 的音效通道池占满，表现为“时间久了音效消失”。
        // 因此对 pitch 做最小值钳制，避免卡死。
        float safePitch = Mathf.Abs(speed) < 0.01f ? 0.01f : speed;
        audioSource.pitch = safePitch;

        // 音量钳制到 [0,1]，避免异常配置导致不可预期的混音/失真
        audioSource.volume = Mathf.Clamp01(volume);

        // 最后再触发播放（会异步加载 clip 并 Play）
        this.PlayUrlAsync(url, audioSource);
    }
    public void Play(int id, AudioSource audioSource, float speed = 1)
    {
        SoundRef Ref = this.GetRefById(id);
        if (Ref == null) return;
        this.Play(Ref.path, audioSource, speed * Ref.speed, Ref.volume);
    }
    public void Play(SoundRef Ref, AudioSource audioSource, float speed = 1)
    {
        this.Play(Ref.path, audioSource, speed * Ref.speed, Ref.volume);
    }
    /// <summary>
    /// 
    /// </summary>
    // public void Play(string val)
    // {
    //     this.PlayAudio(val);
    // }
    public void PlayByType(int type)
    {
        if (type == 0) return;
        if (!this.soundDicByType.ContainsKey(type))
        {
            return;
        }
        List<SoundRef> Refs = this.soundDicByType[type];
        SoundRef Ref = Refs[NumberUtils.GetRange(0, Refs.Count)];
        // Debug.Log(Ref.id);
        this.Play(Ref);
    }
    public void Play(int id)
    {
        SoundRef Ref = this.GetRefById(id);
        this.Play(Ref);
    }
    public void Play(SoundRef Ref)
    {
        if (Ref == null) return;
        this.PlayAudio?.Invoke(Ref);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeBgMusicClose(bool val)
    {
        // this.data.bgMusicClose = val;
        // this.data.seaSoundClose = val;
        this.ChangeBgMusicClose?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeBgMusic(bool flag)
    {
        this.lastBgMusicFlag = flag;
        this.ChangeBgMusic?.Invoke(flag);
    }

    /// <summary>
    /// 播放背景音乐（SoundCenter 切换时调用）
    /// </summary>
    public void PlayBgmByFlag(bool flag)
    {
        this.EnsureAudioRoot();
        this.bgmInitialized = true;
        this.currentBgmFlag = flag;

        if (this.bgAudio == null) return;
        if (flag)
        {
            this.Play(SoundId.MainBg, this.bgAudio);
        }
        else
        {
            this.Play(SoundId.FightBg, this.bgAudio);
        }
        this.ApplyBgmMuteBySetting();
    }

    /// <summary>
    /// 预热 BGM AudioClip（只加载到缓存/handle，不触发播放）。
    /// 用于把 Addressables 加载/解码的成本前移，降低“切歌瞬间卡顿”的概率。
    /// </summary>
    public void PrewarmBgmByFlag(bool flag)
    {
        int id = flag ? SoundId.MainBg : SoundId.FightBg;
        this.PrewarmSoundId(id);
    }

    /// <summary>
    /// 预热某个 soundId 对应的 AudioClip（只加载，不播放）。
    /// </summary>
    public void PrewarmSoundId(int id)
    {
        SoundRef Ref = this.GetRefById(id);
        if (Ref == null) return;
        string key = Ref.path ?? "";
        if (string.IsNullOrEmpty(key)) return;

        // 已在 ResMgr 缓存或已有成功 handle：直接跳过
        if (ResMgr.Instance != null && ResMgr.Instance.HasAssetCache(key)) return;
        if (this.clipHandleByKey.TryGetValue(key, out var existing) && existing.IsValid() && existing.Status == AsyncOperationStatus.Succeeded && existing.Result != null)
            return;

        // 触发一次异步加载（复用内部去重：同 key 多次调用只会挂回调，不会重复请求）
        this.RequestClipAsync(key, clip =>
        {
            // 不需要做任何事：WaitClipHandle 会把成功 clip 写入 ResMgr 缓存
        });
    }

    public void ApplyBgmMuteBySetting()
    {
        if (this.bgAudio == null) return;
        bool close = SetUpMgr.Instance != null && SetUpMgr.Instance.data != null && SetUpMgr.Instance.data.isSoundClose;
        if (close)
        {
            try { this.bgAudio.Pause(); } catch { }
        }
        else
        {
            if (this.bgAudio.clip != null && !this.bgAudio.isPlaying)
            {
                try { this.bgAudio.Play(); } catch { }
            }
        }
    }

    /// <summary>
    /// 播放音效（走 Pool + GameObject）
    /// </summary>
    public void PlaySfx(SoundRef Ref, float speed = 1f)
    {
        if (Ref == null) return;

        // 声音关闭：不播放音效
        if (SetUpMgr.Instance != null && SetUpMgr.Instance.data != null && SetUpMgr.Instance.data.isSoundClose)
        {
            return;
        }

        this.EnsureAudioRoot();

        string url = Ref.path ?? "";
        if (string.IsNullOrEmpty(url)) return;

        // 不允许叠加：同一音效正在播放则忽略
        if (!Ref.superposition)
        {
            if (this.sfxSourceByUrl.TryGetValue(url, out var playing) && playing != null && playing.isPlaying)
            {
                return;
            }
            // 也不允许“加载中”叠加（否则会创建多个通道并同时开始加载同一个音效）
            if (this.IsSfxLoading(url))
            {
                return;
            }
        }

        AudioSource src = this.AcquireSfxSource(url);
        if (src == null) return;

        // 标记为加载中（直到本次请求的回调返回；注意：按 key 计数避免泄漏）
        this.MarkSfxLoading(url);
        this.Play(url, src, speed * Ref.speed, Ref.volume);

        var host = this.GetCoroutineHost();
        if (host != null)
        {
            host.StartCoroutine(this.ReleaseWhenFinished(src));
        }
    }

    private AudioSource AcquireSfxSource(string url)
    {
        AudioSource src = null;
        while (this.sfxFree.Count > 0)
        {
            src = this.sfxFree.Dequeue();
            if (src != null) break;
        }

        if (src == null)
        {
            GameObject go = new GameObject($"SFX_{++this.sfxCreatedCount}");
            go.transform.SetParent(this.audioRoot.transform, false);
            src = go.AddComponent<AudioSource>();
            src.loop = false;
            src.playOnAwake = false;
        }
        else
        {
            // 复用时确保节点处于激活状态
            if (!src.gameObject.activeSelf)
            {
                src.gameObject.SetActive(true);
            }
            // 关键：复用通道时清空旧 clip，避免“url 已更新但 clip 还是上一次的”导致播错
            try { src.Stop(); } catch { }
            src.clip = null;
            src.time = 0f;
        }

        this.sfxInUse.Add(src);
        this.sfxUrlBySource[src] = url;
        this.sfxSourceByUrl[url] = src;

        // bump token：标记这是该 AudioSource 的“新一轮占用”
        if (!this.sfxPlayTokenBySource.TryGetValue(src, out var token))
        {
            token = 0;
        }
        this.sfxPlayTokenBySource[src] = token + 1;
        return src;
    }

    private IEnumerator ReleaseWhenFinished(AudioSource src)
    {
        if (src == null) yield break;
        if (!this.sfxPlayTokenBySource.TryGetValue(src, out var tokenAtStart))
        {
            tokenAtStart = 0;
        }

        // 关键修复：
        // 首次播放时通常会走 Addressables 异步加载，clip 还没回来前 AudioSource.isPlaying 为 false。
        // 旧逻辑会在这一帧直接把通道回收进池，导致异步回调到达时 token/url 已变，最终“第一次没声，第二次正常（缓存命中）”。
        // 因此这里在“同一轮占用”下，先等待该 url 的加载结束（或开始播放）再决定是否回收。
        if (this.sfxUrlBySource.TryGetValue(src, out var urlAtStart) && !string.IsNullOrEmpty(urlAtStart))
        {
            while (src != null && !src.isPlaying && this.IsSfxLoading(urlAtStart))
            {
                if (!this.sfxPlayTokenBySource.TryGetValue(src, out var tokenNow) || tokenNow != tokenAtStart)
                {
                    yield break;
                }
                yield return null;
            }
        }

        // 仅当“仍是同一轮占用”时才等待并回收；否则说明已被复用/手动回收，直接退出
        while (src != null && src.isPlaying)
        {
            if (!this.sfxPlayTokenBySource.TryGetValue(src, out var tokenNow) || tokenNow != tokenAtStart)
            {
                yield break;
            }
            yield return null;
        }

        if (src != null && this.sfxPlayTokenBySource.TryGetValue(src, out var tokenEnd) && tokenEnd == tokenAtStart)
        {
            this.ReleaseSfxSource(src);
        }
    }

    private void ReleaseSfxSource(AudioSource src)
    {
        if (src == null) return;

        // 失效当前 token（避免旧协程/旧回调重复回收）
        if (this.sfxPlayTokenBySource.TryGetValue(src, out var token))
        {
            this.sfxPlayTokenBySource[src] = token + 1;
        }

        if (this.sfxInUse.Contains(src))
        {
            this.sfxInUse.Remove(src);
        }

        if (this.sfxUrlBySource.TryGetValue(src, out var url) && !string.IsNullOrEmpty(url))
        {
            if (this.sfxSourceByUrl.TryGetValue(url, out var mapped) && mapped == src)
            {
                this.sfxSourceByUrl.Remove(url);
            }
        }
        this.sfxUrlBySource.Remove(src);

        try { src.Stop(); } catch { }
        // 关键：回收时清空 clip，避免下次复用时误触发“已有 clip 直接 Play”的路径
        src.clip = null;
        // 池化回收：节点设为不激活，避免层级里大量“空跑”对象
        try { src.gameObject.SetActive(false); } catch { }
        this.sfxFree.Enqueue(src);
    }

    public void StopAllSfx()
    {
        var list = new List<AudioSource>(this.sfxInUse);
        foreach (var src in list)
        {
            if (src == null) continue;
            try { src.Stop(); } catch { }
            this.ReleaseSfxSource(src);
        }
        // 兜底：清理“加载中”状态，避免 StopAllSfx 后旧回调提前 return 导致 key 永久卡死
        this.sfxLoadingCountByKey.Clear();
    }

    private bool IsSfxLoading(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;
        return this.sfxLoadingCountByKey.TryGetValue(key, out var c) && c > 0;
    }

    private void MarkSfxLoading(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (this.sfxLoadingCountByKey.TryGetValue(key, out var c))
        {
            this.sfxLoadingCountByKey[key] = c + 1;
        }
        else
        {
            this.sfxLoadingCountByKey[key] = 1;
        }
    }

    private void UnmarkSfxLoading(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        if (!this.sfxLoadingCountByKey.TryGetValue(key, out var c)) return;
        c -= 1;
        if (c <= 0)
        {
            this.sfxLoadingCountByKey.Remove(key);
        }
        else
        {
            this.sfxLoadingCountByKey[key] = c;
        }
    }

    // ==========================
    // Addressables async loading
    // ==========================

    private void PlayUrlAsync(string key, AudioSource audioSource)
    {
        if (string.IsNullOrEmpty(key) || audioSource == null)
            return;

        // BGM：用独立 token 防止“旧加载完成覆盖新切歌”
        if (audioSource == this.bgAudio)
        {
            this.bgmKey = key;
            this.bgmPlayToken++;
            int token = this.bgmPlayToken;

            // 已经是同一首且有 clip：确保播放即可
            if (audioSource.clip != null && string.Equals(this.bgmKey, key, StringComparison.OrdinalIgnoreCase))
            {
                if (!audioSource.isPlaying) audioSource.Play();
                return;
            }

            this.RequestClipAsync(key, clip =>
            {
                if (audioSource == null) return;
                if (token != this.bgmPlayToken) return; // 已切到别的BGM
                if (!string.Equals(this.bgmKey, key, StringComparison.OrdinalIgnoreCase)) return;
                if (clip == null)
                {
                    Debug.LogWarning($"[SoundMgr] BGM 加载失败：{key}");
                    return;
                }
                audioSource.clip = clip;
                if (!audioSource.isPlaying)
                    audioSource.Play();
                this.ApplyBgmMuteBySetting();
            });
            return;
        }

        // SFX：用 token 防止“通道复用后旧加载完成把新通道的 clip 覆盖”
        if (!this.sfxPlayTokenBySource.TryGetValue(audioSource, out var tokenAtStart))
            tokenAtStart = 0;

        // 快路径：如果缓存里已有该 key 的 clip，直接绑定并播放（不会触发异步）
        if (ResMgr.Instance != null && ResMgr.Instance.HasAssetCache(key))
        {
            var cached = ResMgr.Instance.GetAssetCache<AudioClip>(key);
            if (cached != null)
            {
                audioSource.clip = cached;
                audioSource.Play();
                this.UnmarkSfxLoading(key);
                return;
            }
        }
        if (this.clipHandleByKey.TryGetValue(key, out var existing) && existing.IsValid() && existing.Status == AsyncOperationStatus.Succeeded && existing.Result != null)
        {
            audioSource.clip = existing.Result;
            audioSource.Play();
            this.UnmarkSfxLoading(key);
            return;
        }

        this.RequestClipAsync(key, clip =>
        {
            if (audioSource == null) return;
            // 无论后续是否因 token/url 不匹配而被忽略，本次请求都算“结束”，必须减 loading 计数
            this.UnmarkSfxLoading(key);

            // token 变化说明该 AudioSource 已被复用/回收
            if (!this.sfxPlayTokenBySource.TryGetValue(audioSource, out var tokenNow) || tokenNow != tokenAtStart)
                return;

            // url 映射变化说明该通道已分配给别的音效
            if (!this.sfxUrlBySource.TryGetValue(audioSource, out var urlNow) || !string.Equals(urlNow, key, StringComparison.OrdinalIgnoreCase))
                return;

            if (clip == null)
            {
                Debug.LogWarning($"[SoundMgr] SFX 加载失败：{key}");
                this.ReleaseSfxSource(audioSource);
                return;
            }

            audioSource.clip = clip;
            audioSource.Play();
        });
    }

    private void RequestClipAsync(string key, Action<AudioClip> onDone)
    {
        if (string.IsNullOrEmpty(key))
        {
            onDone?.Invoke(null);
            return;
        }

        // 已有成功 handle：直接回调
        if (this.clipHandleByKey.TryGetValue(key, out var existing) && existing.IsValid() && existing.Status == AsyncOperationStatus.Succeeded)
        {
            onDone?.Invoke(existing.Result);
            return;
        }

        // 已在加载：挂回调
        if (this.clipCallbacksByKey.TryGetValue(key, out var list))
        {
            list.Add(onDone);
            return;
        }

        list = new List<Action<AudioClip>>(4) { onDone };
        this.clipCallbacksByKey[key] = list;

        AsyncOperationHandle<AudioClip> h;
        try
        {
            h = Addressables.LoadAssetAsync<AudioClip>(key);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[SoundMgr] Addressables.LoadAssetAsync<AudioClip> 异常：key={key}\n{ex}");
            this.clipCallbacksByKey.Remove(key);
            onDone?.Invoke(null);
            return;
        }

        this.clipHandleByKey[key] = h;

        var host = this.GetCoroutineHost();
        if (host != null)
        {
            host.StartCoroutine(this.WaitClipHandle(key, h));
        }
        else
        {
            // 没有协程宿主：无法异步等待，直接失败（这种情况一般不会发生）
            Debug.LogError("[SoundMgr] 没有协程宿主，无法异步加载音频。请确保 SoundCenter/PublicScript 已初始化并调用 SetCoroutineHost。");
            this.clipCallbacksByKey.Remove(key);
            onDone?.Invoke(null);
        }
    }

    private IEnumerator WaitClipHandle(string key, AsyncOperationHandle<AudioClip> h)
    {
        yield return h;

        AudioClip clip = null;
        if (h.IsValid() && h.Status == AsyncOperationStatus.Succeeded)
        {
            clip = h.Result;
            if (clip != null)
            {
                // 写入通用缓存（方便后续其它系统 GetAssetCache 命中）
                ResMgr.Instance.SetAssetCache(key, clip);
            }
        }
        else
        {
            // 加载失败：释放 handle（避免泄漏）
            if (h.IsValid()) Addressables.Release(h);
            this.clipHandleByKey.Remove(key);
        }

        if (this.clipCallbacksByKey.TryGetValue(key, out var cbs))
        {
            this.clipCallbacksByKey.Remove(key);
            for (int i = 0; i < cbs.Count; i++)
            {
                try { cbs[i]?.Invoke(clip); } catch { }
            }
        }
    }
}

public class SoundId
{
    public static int MainBg = 6001;//主界面背景音乐
    public static int FightBg = 6002;//战斗界面背景音乐

    public static int TouchBall = 1001;//
    public static int AddSolider = 1008;//
    public static int TouchBuildSuccess = 1009;//

    public static int ButFail = 10001;//点击失败
    // public static int RefreshSuccess = 1002;//刷新成功
    public static int TreasureSuccess = 10003;//战斗外宝箱按钮
    public static int Monster_Die = 10005;//士兵死亡短音效
    // public static int Monster_Move = 1006;//战斗外宝箱按钮
    public static int ThreeChoiceSuccess = 2001;//三选一
    public static int TouchBuildUpSuccess = 2002;//合成成功
    // tb_sound_ref.json: { "id":2002, "path":"Sound/update" }
    public static int Update = 2002;//更新/强化提示等通用“update”音效
    public static int SoliderUp = 2003;//兵种升级
    // public static int PickUp = 2003;//拾取
    // public static int CarHit = 2004;
    // public static int UpdataSuccess = 2005;//升级成功


    public static int TransportElevator = 2005;
    public static int Sight = 2005;


    // 结算/奖励音效（由 tb_sound_ref 配置）
    public static int FightWin = 3001;//战斗胜利
    public static int FightFail = 3002;//战斗失败
    public static int GainItem = 3003;//获得物品（通用奖励弹窗）


    public static int Type_Att = 1;//攻击命中音效
    
    public static int HitHome = 1001;//
    public static int DragEnd_Solider = 1009;//拖动部队放置时
    public static int NewSoliderMove = 2001;//出兵
    public static int FightSoliderUp = 2003;//战斗兵种升级

}
