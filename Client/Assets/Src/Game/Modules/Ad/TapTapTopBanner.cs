#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using TapTapMiniGame;
using UnityEngine;
using UnityEngine.UI;

// Native banners sit above Unity; reserve their space before asking the SDK to display.
public sealed class TapTapTopBanner : MonoBehaviour
{
    private const float FirstDisplayDelaySeconds = 60f;
    private const float RequestIntervalSeconds = 30f;
    private const float DismissCooldownSeconds = 120f;
    private const float ShowTimeoutSeconds = 15f;
    private const float CloseRowHeight = 36f;
    private static float nextRequestAt = FirstDisplayDelaySeconds;
    private static TapTapTopBanner activePresentation;

    private RectTransform screen;
    private RectTransform parent;
    private Camera canvasCamera;
    private Camera battleCamera;
    private Rect originalBattleViewport;
    private Rect reservedBattleViewport;
    private TapTapAdWrapper owner;
    private PanelId screenId;
    private GameObject closeControl;
    private RectTransform[] battleMargins;
    private Vector2 originalOffsetMax;
    private readonly Vector3[] corners = new Vector3[4];
    private bool screenVisible;
    private bool hostVisible = true;
    private bool applicationPaused;
    private bool reserved;
    private bool visible;
    private int widthAtRequest;
    private int heightAtRequest;
    private float requestDeadline;

    internal static TapTapTopBanner Attach(GameObject view, PanelId screenId)
    {
        var wrapper = AdMgr.Instance?.TapTapBanner;
        if (wrapper?.CanShowTopBanner != true) return null;
        var banner = view.AddComponent<TapTapTopBanner>();
        banner.owner = wrapper;
        banner.screenId = screenId;
        return banner;
    }

    private void Awake()
    {
        screen = transform as RectTransform;
        parent = transform.parent as RectTransform;
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            canvasCamera = canvas.worldCamera;
        Tap.OnHide(OnTapHide);
        Tap.OnShow(OnTapShow);
    }

    public void SetScreenVisible(bool value)
    {
        screenVisible = value;
        if (!value) Hide();
    }

    private void OnTapHide(GeneralCallbackResult _)
    {
        hostVisible = false;
        Hide();
    }
    private void OnTapShow(OnShowListenerResult _) => hostVisible = true;
    private void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused) Hide();
    }

    private void OnDisable() => Hide();

    private void OnDestroy()
    {
        Tap.OffHide(OnTapHide);
        Tap.OffShow(OnTapShow);
        Hide();
        if (closeControl != null) Destroy(closeControl);
        if (battleMargins != null)
            foreach (var margin in battleMargins) Destroy(margin.gameObject);
    }

    private bool CanPresent()
    {
        if (!isActiveAndEnabled || !screenVisible || !hostVisible || applicationPaused || owner == null
            || owner.HasFullScreenAd || FullScreenLoadingOverlay.IsVisible)
            return false;
        if (IsPopupVisible(PopupView.ins) || IsPopupVisible(PopupMoneyView.ins) || SoliderInfoOverlay.IsOpen())
            return false;

        bool isCurrentScreen = false;
        foreach (var item in PanelMgr.Instance.GetPanelList())
        {
            var panel = item.Value;
            if (panel?.IsShow != true || panel.HasDestroyedPresentation) continue;
            if (item.Key != screenId) return false;
            isCurrentScreen = panel.View != null && panel.View.gameObject == gameObject;
        }
        return isCurrentScreen;
    }

    private static bool IsPopupVisible(BasePopupView popup) =>
        popup != null && popup.isActiveAndEnabled && popup.IsShow;

    private void Update()
    {
        float now = Time.realtimeSinceStartup;
        if (!reserved && now < nextRequestAt) return;
        if (!CanPresent())
        {
            if (reserved) Hide();
            return;
        }

        if (reserved)
        {
            if (Screen.width != widthAtRequest || Screen.height != heightAtRequest
                || (battleCamera != null && (!battleCamera.isActiveAndEnabled || battleCamera.rect != reservedBattleViewport)))
                Hide();
            else if (!visible && now >= requestDeadline)
            {
                TapTapAdWrapper.TrackTopBanner(screenId, "failure", "show_timeout");
                Hide();
            }
            return;
        }

        if (activePresentation != null) return;
        // A new viewport would move the world underneath an in-progress battle gesture.
        if (screenId == PanelId.Fight && (Input.touchCount > 0 || Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
            return;
        nextRequestAt = now + RequestIntervalSeconds;
        try
        {
            if (!owner.TryGetTopBannerLayout(out var layout) || !TryReserve(layout)) return;
            widthAtRequest = Screen.width;
            heightAtRequest = Screen.height;
            requestDeadline = now + ShowTimeoutSeconds;
            owner.ShowTopBanner(screenId, layout, ShowClose, () => visible = true, _ => Hide());
        }
        catch (Exception error)
        {
            Hide();
            TapTapAdWrapper.TrackTopBanner(screenId, "failure", error.Message);
        }
    }

    private bool TryReserve(TapTapAdWrapper.TopBannerLayout layout)
    {
        if (screen == null || parent == null) return false;
        float scaleX = Screen.width / layout.WindowWidth;
        float scaleY = Screen.height / layout.WindowHeight;
        float bottom = layout.Top + layout.MaxHeight;
        float gameTop = Screen.height - (bottom + CloseRowHeight) * scaleY;
        screen.GetWorldCorners(corners);
        float currentTop = RectTransformUtility.WorldToScreenPoint(canvasCamera, corners[1]).y;
        float currentBottom = RectTransformUtility.WorldToScreenPoint(canvasCamera, corners[0]).y;
        if (gameTop <= currentBottom) return false;

        if (!GetParentPoint(Screen.width * 0.5f, gameTop, out var target)
            || !GetParentPoint(Screen.width * 0.5f, currentTop, out var original)
            || !GetParentPoint((layout.Left + layout.Width - 40f) * scaleX,
                Screen.height - (bottom + CloseRowHeight * 0.5f) * scaleY, out var closeCenter)
            || !GetParentPoint((layout.Left + layout.Width) * scaleX,
                Screen.height - (bottom + 3f) * scaleY, out var closeCorner)) return false;

        EnsureCloseControl();
        var rect = (RectTransform)closeControl.transform;
        rect.localPosition = new Vector3(closeCenter.x, closeCenter.y, 0f);
        rect.sizeDelta = new Vector2((closeCorner.x - closeCenter.x) * 2f, (closeCorner.y - closeCenter.y) * 2f);
        if (rect.sizeDelta.x <= 0 || rect.sizeDelta.y <= 0) return false;
        originalOffsetMax = screen.offsetMax;
        activePresentation = this;
        reserved = true;
        if (screenId == PanelId.Fight && !TryReserveBattleViewport(gameTop))
        {
            Hide();
            return false;
        }
        screen.offsetMax = new Vector2(originalOffsetMax.x, originalOffsetMax.y + Mathf.Min(0f, target.y - original.y));
        return true;
    }

    private bool GetParentPoint(float x, float y, out Vector2 point)
        => RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(x, y), canvasCamera, out point);

    private bool TryReserveBattleViewport(float gameTop)
    {
        var camera = GameUI.Instance.mainCamera;
        if (camera == null || !camera.isActiveAndEnabled || !camera.orthographic || camera.targetTexture != null)
            return false;

        Rect viewport = camera.rect;
        if (viewport.width <= 0f || viewport.height <= 0f) return false;
        float height = Mathf.Min(viewport.yMax, gameTop / Screen.height) - viewport.yMin;
        if (height <= 0f) return false;
        if (height >= viewport.height) return true;

        // Keep the entire original battlefield and its aspect ratio in the available area.
        // Board picking uses the same camera's ScreenPointToRay, so its mapping follows the viewport.
        float width = viewport.width * height / viewport.height;
        Rect fitted = new Rect(viewport.center.x - width * 0.5f, viewport.yMin, width, height);
        EnsureBattleMargins();
        if (!PositionBattleMargin(battleMargins[0], viewport.xMin, fitted.yMax, viewport.xMax, viewport.yMax)
            || !PositionBattleMargin(battleMargins[1], viewport.xMin, fitted.yMin, fitted.xMin, fitted.yMax)
            || !PositionBattleMargin(battleMargins[2], fitted.xMax, fitted.yMin, viewport.xMax, fitted.yMax))
            return false;

        originalBattleViewport = viewport;
        reservedBattleViewport = fitted;
        battleCamera = camera;
        camera.rect = fitted;
        foreach (var margin in battleMargins) margin.gameObject.SetActive(true);
        return true;
    }

    private void EnsureBattleMargins()
    {
        if (battleMargins != null) return;
        battleMargins = new RectTransform[3];
        for (int i = 0; i < battleMargins.Length; i++)
        {
            var margin = new GameObject("TapTapBannerBattleMargin", typeof(RectTransform), typeof(Image));
            margin.SetActive(false);
            margin.layer = gameObject.layer;
            margin.transform.SetParent(parent, false);
            margin.transform.SetAsFirstSibling();
            var image = margin.GetComponent<Image>();
            image.color = new Color(0.07f, 0.12f, 0.18f);
            image.raycastTarget = false;
            battleMargins[i] = (RectTransform)margin.transform;
        }
    }

    private bool PositionBattleMargin(RectTransform margin, float left, float bottom, float right, float top)
    {
        if (!GetParentPoint(left * Screen.width, bottom * Screen.height, out var lowerLeft)
            || !GetParentPoint(right * Screen.width, top * Screen.height, out var upperRight)) return false;
        var center = (lowerLeft + upperRight) * 0.5f;
        margin.localPosition = new Vector3(center.x, center.y, 0f);
        margin.sizeDelta = upperRight - lowerLeft;
        return true;
    }

    private void EnsureCloseControl()
    {
        if (closeControl != null) return;
        closeControl = new GameObject("TapTapBannerClose", typeof(RectTransform), typeof(Image), typeof(Button));
        closeControl.SetActive(false);
        closeControl.layer = gameObject.layer;
        closeControl.transform.SetParent(parent, false);
        closeControl.GetComponent<Image>().color = new Color(0.07f, 0.12f, 0.18f, 0.95f);
        var button = closeControl.GetComponent<Button>();
        button.onClick.AddListener(Dismiss);
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
        label.layer = gameObject.layer;
        label.transform.SetParent(closeControl.transform, false);
        var rect = (RectTransform)label.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "×";
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = 64;
        text.raycastTarget = false;
    }

    private void ShowClose()
    {
        if (!reserved || !CanPresent())
        {
            Hide();
            return;
        }
        closeControl.transform.SetAsLastSibling();
        closeControl.SetActive(true);
    }

    private void Dismiss()
    {
        nextRequestAt = Time.realtimeSinceStartup + DismissCooldownSeconds;
        TapTapAdWrapper.TrackTopBanner(screenId, "close_click");
        Hide();
    }

    private void Hide()
    {
        if (!reserved) return;
        reserved = visible = false;
        if (closeControl != null) closeControl.SetActive(false);
        if (activePresentation == this)
        {
            activePresentation = null;
            owner?.HideBannerAd();
        }
        if (screen != null) screen.offsetMax = originalOffsetMax;
        if (battleCamera != null && battleCamera.rect == reservedBattleViewport)
            battleCamera.rect = originalBattleViewport;
        battleCamera = null;
        if (battleMargins != null)
            foreach (var margin in battleMargins) margin.gameObject.SetActive(false);
    }
}
#endif
