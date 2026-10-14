using System;
using UnityEngine;
using UnityEngine.UI;

// Bound to the real entry, including pooled popup buttons. Reports once per
// continuous visible/usable interval, after the UI has rendered.
public sealed class TencentAdPlacementVisibility : MonoBehaviour
{
    private AdMgr.AdBizSlot slot;
    private Func<bool> eligible;
    private bool reported;
    private int visibleFrame = -1;
    private bool worldEntry;
    private Button cachedButton;
    private CanvasGroup[] cachedGroups;
    private Renderer cachedRenderer;
    private void Cache()
    {
        cachedButton = GetComponent<Button>();
        cachedGroups = GetComponentsInParent<CanvasGroup>();
        cachedRenderer = GetComponentInChildren<Renderer>();
    }
    private void OnEnable() { Cache(); }
    private void OnTransformParentChanged() { Cache(); }
    public static void BindWorld(GameObject marker, AdMgr.AdBizSlot slot, Func<bool> eligible)
    {
        if (!TencentAdsBridge.IsSupportedRuntime && !Application.isEditor) return;
        if (marker == null) return;
        var tracker = marker.GetComponent<TencentAdPlacementVisibility>();
        if (tracker == null) tracker = marker.AddComponent<TencentAdPlacementVisibility>();
        tracker.worldEntry = true;
        tracker.slot = slot;
        tracker.eligible = eligible;
        tracker.Cache();
    }
    public static void Bind(Button button, AdMgr.AdBizSlot slot, Func<bool> eligible = null, bool newContext = false)
    {
        if (!TencentAdsBridge.IsSupportedRuntime && !Application.isEditor) return;
        if (button == null) return;
        var tracker = button.GetComponent<TencentAdPlacementVisibility>();
        if (tracker == null) tracker = button.gameObject.AddComponent<TencentAdPlacementVisibility>();
        if (tracker.slot != slot || newContext)
        {
            tracker.reported = false;
            tracker.visibleFrame = -1;
        }
        tracker.slot = slot;
        tracker.eligible = eligible;
        tracker.Cache();
    }
    private void OnDisable() { reported = false; visibleFrame = -1; }
    private void LateUpdate()
    {
        var button = cachedButton;
        bool visible = slot != AdMgr.AdBizSlot.Unknown && (eligible == null || eligible());
        var scale = transform.lossyScale;
        visible &= Mathf.Abs(scale.x) > 0.001f && Mathf.Abs(scale.y) > 0.001f;
        if (worldEntry)
        {
            var renderer = cachedRenderer;
            visible &= renderer != null && renderer.enabled && renderer.isVisible;
        }
        else visible &= button != null && button.IsInteractable() && button.isActiveAndEnabled;
        if (visible)
        {
            foreach (var group in cachedGroups)
                if (group != null && (group.alpha <= 0.001f || !group.interactable || !group.blocksRaycasts)) visible = false;
            var graphic = button != null ? button.targetGraphic : null;
            if (graphic != null && (!graphic.isActiveAndEnabled || graphic.canvasRenderer.cull)) visible = false;
        }
        if (!visible) { reported = false; visibleFrame = -1; return; }
        if (visibleFrame < 0) { visibleFrame = Time.frameCount; return; }
        if (reported || Time.frameCount <= visibleFrame) return;
        reported = true;
        TencentAdsMgr.Instance.TrackRewardedPlacementShown(slot);
    }
}
