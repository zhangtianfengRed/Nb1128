using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public sealed class RecoveredRoleImage : MonoBehaviour
{
    private AsyncOperationHandle handle;
    private Sprite ownedCrop;

    public static async Task<GameObject> CreateAsync(Transform parent, int roleType, int level,
        Vector2 size, Vector2 offset, bool inheritScale, Func<bool> isCurrent)
    {
        string address = RecoveredRoleCatalog.GetCardAddress(roleType, level);
        if (string.IsNullOrEmpty(address))
        {
            Debug.LogError($"Missing recovered card for role {roleType}, level {level}");
            return null;
        }

        return await CreateImageAsync<Sprite>(parent, address, size, offset, inheritScale, isCurrent, sprite => sprite);
    }

    public static Task<GameObject> CreateSkillCardAsync(Transform parent, int roleType, int level,
        Vector2 size, Func<bool> isCurrent)
    {
        return CreateFramedCardAsync(parent, roleType, level, size, isCurrent, inheritScale: true);
    }

    public static Task<GameObject> CreateFramedCardAsync(Transform parent, int roleType, int level,
        Vector2 size, Func<bool> isCurrent, bool inheritScale)
    {
        string address = RecoveredRoleCatalog.GetCardAddress(roleType, level);
        return string.IsNullOrEmpty(address)
            ? Task.FromResult<GameObject>(null)
            : CreateImageAsync<Sprite>(parent, address, size, Vector2.zero, inheritScale, isCurrent,
                sprite => sprite, trimSkillCard: true);
    }

    // Trim the transparent padding shared by the recovered cards.
    private static Sprite TrimSkillCard(Sprite source)
    {
        Rect rect = source.rect;
        var visibleCard = new Rect(rect.x + rect.width * (64f / 512f),
            rect.y + rect.height * (224f / 1024f), rect.width * (384f / 512f),
            rect.height * (576f / 1024f));
        return Sprite.Create(source.texture, visibleCard, new Vector2(.5f, .5f),
            source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    public static Task<GameObject> CreateDetailFrameAsync(Transform parent, int roleType,
        Vector2 size, Vector2 offset, bool inheritScale, Func<bool> isCurrent)
    {
        string address = RecoveredRoleCatalog.GetDetailPrefabAddress(roleType);
        return string.IsNullOrEmpty(address) ? Task.FromResult<GameObject>(null)
            : CreateImageAsync<GameObject>(parent, address, size, offset, inheritScale, isCurrent, SelectIdleFrame, GetDetailFrameBounds(roleType));
    }

    // Normalized alpha bounds of the exact imported idle PNGs.
    private static Rect GetDetailFrameBounds(int roleType)
    {
        switch (roleType)
        {
            case 1001: return new Rect(0.385826772f, 0.315789474f, 0.228346457f, 0.442105263f);
            case 1002: return new Rect(0.397959184f, 0.203007519f, 0.418367347f, 0.338345865f);
            case 1003: return new Rect(0.304347826f, 0.302083333f, 0.391304348f, 0.458333333f);
            case 1004: return new Rect(0.243243243f, 0.095890411f, 0.441441441f, 0.547945205f);
            case 1005: return new Rect(0.709677419f, 0.322916667f, 0.188940092f, 0.531250000f);
            case 1006: return new Rect(0.330827068f, 0.360000000f, 0.278195489f, 0.336000000f);
            case 1007: return new Rect(0.240837696f, 0.164179104f, 0.513089005f, 0.671641791f);
            case 1008: return new Rect(0.478991597f, 0.204301075f, 0.336134454f, 0.537634409f);
            case 1009: return new Rect(0.311688312f, 0.296296296f, 0.344155844f, 0.358024691f);
            case 1010: return new Rect(0.534313725f, 0.363636364f, 0.196078431f, 0.330578512f);
            case 1011: return new Rect(0.317647059f, 0.061538462f, 0.447058824f, 0.892307692f);
            case 1012: return new Rect(0.418181818f, 0.291044776f, 0.260606061f, 0.388059701f);
            case 1013: return new Rect(0.349514563f, 0.113207547f, 0.388349515f, 0.811320755f);
            case 1014: return new Rect(0.314960630f, 0.300000000f, 0.377952756f, 0.460000000f);
            case 1015: return new Rect(0.526717557f, 0.033898305f, 0.381679389f, 0.661016949f);
            case 1016: return new Rect(0.153846154f, 0.297029703f, 0.560439560f, 0.415841584f);
            case 1017: return new Rect(0.351351351f, 0.343195266f, 0.210810811f, 0.284023669f);
            case 1018: return new Rect(0.175675676f, 0.045454545f, 0.675675676f, 0.666666667f);
            case 1019: return new Rect(0.251461988f, 0.236363636f, 0.450292398f, 0.345454545f);
            case 1020: return new Rect(0.123456790f, 0.362637363f, 0.580246914f, 0.516483516f);
            case 1021: return new Rect(0.240000000f, 0.149253731f, 0.480000000f, 0.716417910f);
            case 1022: return new Rect(0.417322835f, 0.329545455f, 0.236220472f, 0.602272727f);
            case 1023: return new Rect(0.425925926f, 0.103896104f, 0.527777778f, 0.675324675f);
            case 1024: return new Rect(0.342657343f, 0.356589147f, 0.258741259f, 0.333333333f);
            case 1025: return new Rect(0.277027027f, 0.300000000f, 0.459459459f, 0.427272727f);
            case 1026: return new Rect(0.247787611f, 0.073529412f, 0.486725664f, 0.735294118f);
            default: return new Rect(0f, 0f, 1f, 1f);
        }
    }

    private static Sprite SelectIdleFrame(GameObject prefab)
    {
        if (prefab == null) return null;
        var player = prefab.GetComponentInChildren<RecoveredSpritePlayer>(true);
        if (player == null || player.clips == null) return null;
        foreach (string pose in new[] { "Battle Idle", "Idle" })
            foreach (var clip in player.clips)
                if (clip != null && clip.name == pose && clip.frames != null)
                    foreach (var frame in clip.frames)
                        if (frame != null && frame.sprite != null) return frame.sprite;
        return null;
    }

    private static async Task<GameObject> CreateImageAsync<T>(Transform parent, string address, Vector2 size,
        Vector2 offset, bool inheritScale, Func<bool> isCurrent, Func<T, Sprite> selectSprite, Rect? visibleBounds = null,
        bool trimSkillCard = false)
        where T : UnityEngine.Object
    {
        AsyncOperationHandle<T> pending = default;
        GameObject result = null;
        try
        {
            pending = Addressables.LoadAssetAsync<T>(address);
            T loadedAsset = await pending.Task;
            if (parent == null || !isCurrent() || pending.Status != AsyncOperationStatus.Succeeded) return null;
            Sprite sprite = selectSprite(loadedAsset);
            if (sprite == null)
            {
                Debug.LogWarning($"No recovered sprite found at {address}");
                return null;
            }

            result = new GameObject("RecoveredRoleImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            result.layer = parent.gameObject.layer;
            RectTransform rect = (RectTransform)result.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            if (!inheritScale)
            {
                Canvas canvas = parent.GetComponentInParent<Canvas>();
                Vector3 canvasScale = canvas != null ? canvas.transform.lossyScale : Vector3.one;
                Vector3 parentScale = parent.lossyScale;
                rect.localScale = new Vector3(canvasScale.x / Mathf.Max(.00001f, Mathf.Abs(parentScale.x)),
                    canvasScale.y / Mathf.Max(.00001f, Mathf.Abs(parentScale.y)), 1f);
                rect.anchoredPosition = Vector2.Scale(offset, new Vector2(rect.localScale.x, rect.localScale.y));
            }

            if (visibleBounds.HasValue)
            {
                Rect bounds = visibleBounds.Value;
                Vector2 spriteSize = sprite.rect.size;
                Vector2 visibleSize = Vector2.Scale(bounds.size, spriteSize);
                const float maxVisibleWidth = 184f;
                const float visibleHeight = 148f;
                float fit = Mathf.Min(maxVisibleWidth / visibleSize.x, visibleHeight / visibleSize.y);
                rect.sizeDelta = spriteSize * fit;
                Vector2 imageOffset = Vector2.Scale(bounds.center - new Vector2(.5f, .5f), rect.sizeDelta);
                rect.anchoredPosition -= Vector2.Scale(imageOffset, new Vector2(rect.localScale.x, rect.localScale.y));
            }

            Image image = result.GetComponent<Image>();
            var owner = result.AddComponent<RecoveredRoleImage>();
            if (trimSkillCard)
            {
                owner.ownedCrop = TrimSkillCard(sprite);
                sprite = owner.ownedCrop;
            }
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            owner.handle = pending;
            pending = default;
            return result;
        }
        catch (Exception ex)
        {
            if (result != null) Destroy(result);
            Debug.LogError($"Unable to display recovered sprite {address}: {ex}");
            return null;
        }
        finally
        {
            if (pending.IsValid()) Addressables.Release(pending);
        }
    }

    private void OnDestroy()
    {
        Image image = GetComponent<Image>();
        if (image != null) image.sprite = null;
        if (ownedCrop != null) Destroy(ownedCrop);
        if (handle.IsValid()) Addressables.Release(handle);
        handle = default;
    }
}
