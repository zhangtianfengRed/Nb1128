using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 全屏简易加载界面（Overlay）：
/// - 全屏 mask（阻挡点击）
/// - 可选文案
/// - 支持“场景预放”：你可以先把它放在 SceneCanvas 下；运行时 top 节点创建后，会在 Show 时自动挪到 GameUI.top
/// </summary>
public sealed class FullScreenLoadingOverlay : MonoBehaviour
{
    private static FullScreenLoadingOverlay s_instance;
    private static int s_refCount;
    public static bool IsVisible => s_refCount > 0;
    private static bool s_loggedMissingMessage;

    private CanvasGroup canvasGroup;
    private Text messageText;
    private TMP_Text tmpMessageText;

    [Header("Runtime")]
    [Tooltip("Show 时若检测到 GameUI.top 已创建，则自动把 Overlay 挪到 top 下，保证在所有 UI 之上。")]
    [SerializeField] private bool moveToTopOnShow = true;

    public static void Show(string message = "加载中...")
    {
        Show(message, blockRaycasts: true);
    }

    public static void Show(string message, bool blockRaycasts)
    {
        EnsureInstance();
        s_refCount++;
        s_instance.SetVisible(true, message, blockRaycasts);
    }

    public static void Hide()
    {
        if (s_instance == null)
            return;

        s_refCount = Mathf.Max(0, s_refCount - 1);
        if (s_refCount == 0)
        {
            s_instance.SetVisible(false, null, blockRaycasts: false);
        }
    }

    public static void ForceHideAll()
    {
        if (s_instance == null) return;
        s_refCount = 0;
        s_instance.SetVisible(false, null, blockRaycasts: false);
    }

    private static void EnsureInstance()
    {
        if (s_instance != null) return;

        // 1) 优先复用场景中预放的实例（包括 inactive）
        // 说明：你可以把 Overlay 先放在 SceneCanvas 下，运行时会在 Show 时挪到 top。
        try
        {
            var existing = Object.FindObjectOfType<FullScreenLoadingOverlay>(true);
            if (existing != null)
            {
                s_instance = existing;
                s_instance.EnsureWiredFromScene();
                return;
            }
        }
        catch
        {
            // ignore
        }

        Transform parent = null;
        try
        {
            if (GameUI.Instance != null && GameUI.Instance.top != null)
                parent = GameUI.Instance.top.transform;
        }
        catch
        {
            // ignore
        }

        if (parent == null)
        {
            try
            {
                if (UIMgr.Instance != null && UIMgr.Instance.canvas != null)
                    parent = UIMgr.Instance.canvas.transform;
            }
            catch
            {
                // ignore
            }
        }

        if (parent == null)
        {
            var canvasGo = GameObject.Find("Canvas");
            parent = canvasGo != null ? canvasGo.transform : null;
        }

        var root = new GameObject("FullScreenLoadingOverlay");
        if (parent != null)
            root.transform.SetParent(parent, false);

        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localPosition = Vector3.zero;

        var cg = root.AddComponent<CanvasGroup>();
        cg.alpha = 0;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        // mask
        var maskGo = new GameObject("Mask");
        maskGo.transform.SetParent(root.transform, false);
        var maskRt = maskGo.AddComponent<RectTransform>();
        maskRt.anchorMin = Vector2.zero;
        maskRt.anchorMax = Vector2.one;
        maskRt.offsetMin = Vector2.zero;
        maskRt.offsetMax = Vector2.zero;
        var img = maskGo.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.6f);
        img.raycastTarget = true;

        // message
        var textGo = new GameObject("Message");
        textGo.transform.SetParent(root.transform, false);
        var textRt = textGo.AddComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0.5f, 0.5f);
        textRt.anchorMax = new Vector2(0.5f, 0.5f);
        textRt.anchoredPosition = Vector2.zero;
        textRt.sizeDelta = new Vector2(800, 120);
        var txt = textGo.AddComponent<Text>();
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.fontSize = 40;
        txt.raycastTarget = false;
        try { txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { /* ignore */ }
        txt.text = "加载中...";

        var comp = root.AddComponent<FullScreenLoadingOverlay>();
        comp.canvasGroup = cg;
        comp.messageText = txt;
        comp.tmpMessageText = null;
        s_instance = comp;

        // 默认隐藏
        root.SetActive(false);
    }

    private void SetVisible(bool visible, string message, bool blockRaycasts)
    {
        if (this == null) return;

        if (visible)
        {
            EnsureWiredFromScene();
            if (!string.IsNullOrEmpty(message))
            {
                if (tmpMessageText != null) tmpMessageText.text = message;
                if (messageText != null) messageText.text = message;
            }
            else
            {
                // 如果 message 为空，清空文字并隐藏文字节点
                if (tmpMessageText != null)
                {
                    tmpMessageText.text = "";
                    tmpMessageText.gameObject.SetActive(false);
                }
                if (messageText != null)
                {
                    messageText.text = "";
                    messageText.gameObject.SetActive(false);
                }
            }

            if (moveToTopOnShow)
            {
                TryMoveToTop();
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling(); // 始终在最上层

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = blockRaycasts;
                canvasGroup.interactable = blockRaycasts;
            }
        }
        else
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            gameObject.SetActive(false);
        }
    }

    private void EnsureWiredFromScene()
    {
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        if (messageText == null)
        {
            // 优先找名为 Message 的 Text，找不到就全局找一个
            var t = transform.Find("Message");
            if (t != null) messageText = t.GetComponent<Text>();
            if (messageText == null) messageText = GetComponentInChildren<Text>(true);
        }

        if (tmpMessageText == null)
        {
            var t = transform.Find("Message");
            if (t != null) tmpMessageText = t.GetComponent<TMP_Text>();
            if (tmpMessageText == null) tmpMessageText = GetComponentInChildren<TMP_Text>(true);
        }

        // 如果场景里没放 Message（或名字/组件不对），为了避免“只看到 mask”，这里自动补一个 UGUI Text。
        if (messageText == null && tmpMessageText == null)
        {
            if (!s_loggedMissingMessage)
            {
                s_loggedMissingMessage = true;
                Debug.LogWarning("[FullScreenLoadingOverlay] 未找到 Message 的 Text/TMP_Text，将自动创建默认文字节点。建议在 Overlay 下放一个名为 'Message' 的 Text/TMP 文本。");
            }

            var textGo = new GameObject("Message");
            textGo.transform.SetParent(transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = new Vector2(0.5f, 0.5f);
            textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = Vector2.zero;
            textRt.sizeDelta = new Vector2(800, 120);

            var txt = textGo.AddComponent<Text>();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.fontSize = 40;
            txt.raycastTarget = false;
            try { txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { /* ignore */ }
            txt.text = "加载中...";

            messageText = txt;
        }

        EnsureZOrder();
    }

    private void TryMoveToTop()
    {
        Transform top = null;
        try
        {
            if (GameUI.Instance != null && GameUI.Instance.top != null)
                top = GameUI.Instance.top.transform;
        }
        catch
        {
            // ignore
        }

        if (top == null) return;
        if (transform.parent == top) return;

        transform.SetParent(top, false);

        // 重新铺满（避免场景里原本挂在 SceneCanvas 下的 RectTransform 约束不一致）
        var rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.localPosition = Vector3.zero;
        }

        EnsureZOrder();
    }

    /// <summary>
    /// 确保层级：Mask 在下，Message 在上。
    /// 避免场景搭建时把 Message 放在 Mask 后面/Mask 子节点里导致被遮住。
    /// </summary>
    private void EnsureZOrder()
    {
        try
        {
            var mask = transform.Find("Mask");
            var msg = transform.Find("Message");

            if (mask != null)
            {
                // 确保 mask 在最底层
                mask.SetAsFirstSibling();
            }

            if (msg != null)
            {
                // 确保 message 在最上层
                msg.SetAsLastSibling();

                // message 不应挡点击
                var g = msg.GetComponent<Graphic>();
                if (g != null) g.raycastTarget = false;
            }
        }
        catch
        {
            // ignore
        }
    }

    private void OnDestroy()
    {
        if (s_instance == this)
        {
            s_instance = null;
            s_refCount = 0;
        }
    }
}

