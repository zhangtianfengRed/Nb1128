using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 配置表路径驱动的 Sprite 异步加载（Addressables/Resources 兼容，经 <see cref="ResMgr.GetOrLoadAddressableAsync{T}"/>）。
/// </summary>
public static class SpriteLoader
{
    /// <summary>
    /// 异步加载并赋值到 <see cref="Image"/>。
    /// </summary>
    /// <param name="toggleEnabled">为 true 时，加载后执行 <c>image.enabled = (sprite != null)</c>；key 为空时置 sprite 为 null 并 disabled。</param>
    /// <param name="toggleActive">为 true 时，加载后执行 <c>gameObject.SetActive(sprite != null)</c>；key 为空时 inactive。</param>
    public static async void SetSpriteAsync(
        Image image,
        string key,
        bool toggleEnabled = false,
        bool toggleActive = false)
    {
        if (image == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(key))
        {
            image.sprite = null;
            if (toggleEnabled)
            {
                image.enabled = false;
            }

            if (toggleActive)
            {
                image.gameObject.SetActive(false);
            }

            return;
        }

        // 加载期间隐藏并去掉旧图，避免列表复用或慢网速下闪错图/白块
        image.sprite = null;
        if (toggleActive)
        {
            image.gameObject.SetActive(false);
        }
        else
        {
            image.enabled = false;
        }

        Sprite sp = await ResMgr.Instance.GetOrLoadAddressableAsync<Sprite>(key);
        if (image == null)
        {
            return;
        }

        image.sprite = sp;
        if (toggleActive)
        {
            image.gameObject.SetActive(sp != null);
        }
        else
        {
            // toggleEnabled 与默认路径一致：有图才显示（加载前已隐藏）
            image.enabled = sp != null;
        }
    }

    /// <summary>
    /// 异步加载并赋值到场景 <see cref="SpriteRenderer"/>。
    /// </summary>
    public static async void SetSpriteAsync(SpriteRenderer sr, string key)
    {
        if (sr == null || string.IsNullOrEmpty(key))
        {
            return;
        }

        sr.sprite = null;
        sr.enabled = false;

        Sprite sp = await ResMgr.Instance.GetOrLoadAddressableAsync<Sprite>(key);
        if (sr == null)
        {
            return;
        }

        sr.sprite = sp;
        sr.enabled = sp != null;
    }

    /// <summary>
    /// 仅加载 Sprite；调用方自行处理销毁与竞态。
    /// </summary>
    public static Task<Sprite> LoadSpriteAsync(string key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return Task.FromResult<Sprite>(null);
        }

        return ResMgr.Instance.GetOrLoadAddressableAsync<Sprite>(key);
    }
}
