using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 横向 ScrollRect 的“<=N 不滚动且居中 / >N 可滚动且保持间隔”自动处理器。
/// 典型搭配：
/// - Content 上有 HorizontalLayoutGroup（负责 spacing）
/// - Content 上有 ContentSizeFitter（Horizontal=PreferredSize，用于 >N 时扩展宽度）
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class HorizontalScrollAutoCenter : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private HorizontalLayoutGroup layoutGroup;
    [SerializeField] private ContentSizeFitter sizeFitter;

    [Header("Behavior")]
    [SerializeField] private int maxVisibleWithoutScroll = 3;
    [SerializeField] private bool countOnlyActiveChildren = true;

    private int _lastCount = -1;
    private float _lastViewportWidth = -1f;

    private void Reset()
    {
        scrollRect = GetComponent<ScrollRect>();
        if (scrollRect != null)
        {
            viewport = scrollRect.viewport;
            content = scrollRect.content;
        }
        if (content != null)
        {
            layoutGroup = content.GetComponent<HorizontalLayoutGroup>();
            sizeFitter = content.GetComponent<ContentSizeFitter>();
        }
    }

    private void OnEnable()
    {
        Apply();
    }

    private void OnValidate()
    {
        // Editor 里改参数/拖引用后立即生效
        Apply();
    }

    private void OnTransformChildrenChanged()
    {
        // Editor 里增删 item 后立即生效
        Apply();
    }

    private void OnRectTransformDimensionsChange()
    {
        // Viewport/Content 尺寸变化（改分辨率/锚点/布局）后刷新
        Apply();
    }

#if UNITY_EDITOR
    private void Update()
    {
        // Editor 模式下做一个轻量轮询，避免你调整 UI 时需要手动点一下
        if (Application.isPlaying) return;

        if (scrollRect == null || viewport == null || content == null) return;

        int count = GetChildCount(content);
        float w = viewport.rect.width;
        if (count != _lastCount || !Mathf.Approximately(w, _lastViewportWidth))
        {
            _lastCount = count;
            _lastViewportWidth = w;
            Apply();
        }
    }
#endif

    /// <summary>
    /// 当你动态增删 item 后，手动调用一次即可刷新状态。
    /// </summary>
    public void Apply()
    {
        if (scrollRect == null || viewport == null || content == null || layoutGroup == null)
        {
            return;
        }

        int count = GetChildCount(content);
        bool enableScroll = count > Mathf.Max(1, maxVisibleWithoutScroll);

        // Scroll 设置
        scrollRect.horizontal = enableScroll;
        scrollRect.vertical = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        // Content 宽度策略：
        // - <=N：强制 Content 宽度=Viewport 宽度，让 HorizontalLayoutGroup 可以居中 1/2/3 个
        // - >N：让 ContentSizeFitter 接管，Content 宽度随子物体扩展，允许滚动
        if (sizeFitter != null) sizeFitter.enabled = enableScroll;

        if (!enableScroll)
        {
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            // 关键：不要用 sizeDelta=viewport.rect.width（在 content 有缩放时会出现“2倍宽”）。
            // 改为让 Content 横向 stretch 填满 Viewport，从而给居中留出空间。
            content.anchorMin = new Vector2(0f, content.anchorMin.y);
            content.anchorMax = new Vector2(1f, content.anchorMax.y);
            content.pivot = new Vector2(0.5f, content.pivot.y);

            // 让 width 由 stretch 决定：sizeDelta.x = 0
            Vector2 size = content.sizeDelta;
            size.x = 0f;
            content.sizeDelta = size;

            // 回到左端（避免上一次滚动残留）
            Vector2 pos = content.anchoredPosition;
            pos.x = 0f;
            content.anchoredPosition = pos;
        }
        else
        {
            layoutGroup.childAlignment = TextAnchor.MiddleLeft;
            // >N 时，Content 应该从左侧起始并向右扩展（配合 ContentSizeFitter PreferredSize）
            content.anchorMin = new Vector2(0f, content.anchorMin.y);
            content.anchorMax = new Vector2(0f, content.anchorMax.y);
            content.pivot = new Vector2(0f, content.pivot.y);
        }

        // 强制刷新 Layout（编辑器里尤其有用）
        Canvas.ForceUpdateCanvases();
    }

    private int GetChildCount(Transform root)
    {
        if (!countOnlyActiveChildren) return root.childCount;

        int n = 0;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform t = root.GetChild(i);
            if (t != null && t.gameObject.activeSelf) n++;
        }
        return n;
    }
}

