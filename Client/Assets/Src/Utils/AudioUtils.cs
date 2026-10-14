using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-11-20 16:46
/// </summary>
public class AudioUtils
{
    public static void Play(string url, AudioSource audioSource)
    {
        // NOTE:
        // 音频已迁移到 Addressables 后，不应再走 Resources.Load 同步加载。
        // 当前项目的播放入口已改为 SoundMgr.PlayUrlAsync（Addressables 异步加载后再播放）。
        // 这里保留方法仅为兼容历史调用（如果有外部脚本仍在调用，会提示并尝试走缓存）。

        // 检查空值，避免传入空url导致错误
        if (string.IsNullOrEmpty(url))
        {
            Debug.LogWarning($"AudioUtils.Play: 传入的url参数为空，无法播放音效");
            return;
        }

        if (audioSource == null)
        {
            Debug.LogWarning($"AudioUtils.Play: AudioSource为空，无法播放音效");
            return;
        }

        if (audioSource.clip && url.IndexOf(audioSource.clip.name) != -1)
        {
            if (!audioSource.isPlaying)
                audioSource.Play();
            return;
        }

        // 仅尝试从缓存取（不再触发 Resources.Load 同步加载）
        if (ResMgr.Instance != null && ResMgr.Instance.HasAssetCache(url))
        {
            audioSource.clip = ResMgr.Instance.GetAssetCache<AudioClip>(url);
            if (audioSource.clip != null)
            {
                audioSource.Play();
                return;
            }
        }

        Debug.LogWarning($"AudioUtils.Play: 音频未在缓存中，且已禁用 Resources 同步加载。请确保音频已迁移到 Addressables，并通过 SoundMgr 异步加载/或预热: {url}");
        // audioSource.name = url;
    }
}