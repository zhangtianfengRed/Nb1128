using UnityEngine;

/// <summary>
/// 最小动态列表绑定器：读取 PsdDynamicListPlaceholder 并生成 item。
/// 真实业务中你们可以替换为循环列表/虚拟化/Addressables 等方案。
/// </summary>
[DisallowMultipleComponent]
public class PsdDynamicListBinder : MonoBehaviour
{
    [Tooltip("动态列表占位组件（转换流程自动挂载在容器上）。不填则从当前对象上自动查找。")]
    public PsdDynamicListPlaceholder placeholder;

    [Header("Editor preview (optional)")]
    public bool previewInEditor = false;
    [Min(0)] public int previewCount = 3;

    private void Reset()
    {
        placeholder = GetComponent<PsdDynamicListPlaceholder>();
    }

    private void OnEnable()
    {
#if UNITY_EDITOR
        if (!Application.isPlaying && previewInEditor)
        {
            Populate(previewCount);
        }
#endif
    }

    public void Clear()
    {
        var p = placeholder != null ? placeholder : GetComponent<PsdDynamicListPlaceholder>();
        if (p == null || p.content == null) return;

        for (int i = p.content.childCount - 1; i >= 0; i--)
        {
            var child = p.content.GetChild(i);
            if (child == null) continue;
            DestroyImmediate(child.gameObject);
        }
    }

    public void Populate(int count)
    {
        var p = placeholder != null ? placeholder : GetComponent<PsdDynamicListPlaceholder>();
        if (p == null || p.content == null || p.itemPrefab == null) return;

        Clear();
        for (int i = 0; i < count; i++)
        {
            var go = Instantiate(p.itemPrefab, p.content, worldPositionStays: false);
            go.name = $"{p.itemPrefab.name}_{i}";
        }
    }
}

