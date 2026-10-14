using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Settings-panel-only UI click entry. No global touch/mouse polling.</summary>
public sealed class DingfengGMEntry : MonoBehaviour
{
    private readonly DingfengGMTapSequence taps = new DingfengGMTapSequence();
    private bool settingsVisible;
    private GameObject dialog;
    private TextMeshProUGUI digits;
    private TextMeshProUGUI message;
    private string password = "";

    public static DingfengGMEntry Install(GameObject owner)
    {
        if (!DingfengGMAccess.IsCurrentProduct) return null;
        // BaseMaskView inserts another child named bg. Select the authored panel,
        // identified by its close button, never the full-screen dimming mask.
        Transform panel = null;
        foreach (Transform child in owner.transform)
            if (child.name == "bg" && child.Find("closeBtn") && child.Find("Bg")) { panel = child.Find("Bg"); break; }
        if (!panel) return null;
        Transform existing = panel.Find("Dingfeng GM Hotspot");
        if (existing) return existing.GetComponent<DingfengGMEntry>();
        RectTransform rect = Rect("Dingfeng GM Hotspot", panel, new Vector2(120, 120), new Vector2(16, 16));
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.gameObject.layer = panel.gameObject.layer;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        image.canvasRenderer.cullTransparentMesh = false;
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var entry = rect.gameObject.AddComponent<DingfengGMEntry>();
        button.onClick.AddListener(entry.OnHotspotClick);
        rect.gameObject.SetActive(false);
        return entry;
    }

    public void SetSettingsVisible(bool visible)
    {
        settingsVisible = visible && DingfengGMAccess.IsCurrentProduct;
        ResetGesture();
        CloseDialog();
        gameObject.SetActive(settingsVisible);
    }

    private void OnHotspotClick()
    {
        if (!settingsVisible || !isActiveAndEnabled || !DingfengGMAccess.IsCurrentProduct || dialog || PanelMgr.Instance.HasPanel(PanelId.GM)) return;
        if (taps.Tap(true, Time.realtimeSinceStartup)) ShowDialog();
    }

    private void ResetGesture() { taps.Reset(); }
    private void OnApplicationPause(bool paused) { if (paused) { ResetGesture(); CloseDialog(); } }
    private void OnDisable() { settingsVisible = false; ResetGesture(); CloseDialog(); }

    private void ShowDialog()
    {
        if (!settingsVisible || !isActiveAndEnabled || !DingfengGMAccess.IsCurrentProduct || dialog) return;
        password = "";
        dialog = new GameObject("Dingfeng GM Password", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        // A root overlay gets full-screen sizing and its own CanvasScaler. A nested
        // canvas inherits the game camera/scale and starts with a 100x100 rect.
        // The observer still owns cleanup via OnDisable/CloseDialog.
        Canvas canvas = dialog.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        CanvasScaler scaler = dialog.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        Image mask = dialog.AddComponent<Image>();
        mask.color = new Color(0, 0, 0, 0.8f);
        RectTransform box = Rect("Password panel", dialog.transform, new Vector2(780, 1040), Vector2.zero);
        box.gameObject.AddComponent<Image>().color = new Color(0.12f, 0.2f, 0.27f);
        Label(box, "GM 入口", new Vector2(0, 440), 52);
        message = Label(box, "请输入今日 8 位口令", new Vector2(0, 350), 34);
        digits = Label(box, "________", new Vector2(0, 255), 64);
        for (int n = 1; n <= 9; n++)
        {
            string digit = n.ToString();
            Button(box, digit, new Vector2(((n - 1) % 3 - 1) * 220, 120 - ((n - 1) / 3) * 135), () => Append(digit));
        }
        Button(box, "删除", new Vector2(-220, -285), () => { if (password.Length > 0) password = password.Substring(0, password.Length - 1); Refresh(); });
        Button(box, "0", new Vector2(0, -285), () => Append("0"));
        Button(box, "确定", new Vector2(220, -285), Submit);
        Button(box, "取消", new Vector2(0, -430), CloseDialog);
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static TextMeshProUGUI Label(Transform parent, string value, Vector2 position, int size)
    {
        TextMeshProUGUI label = Rect("Label", parent, new Vector2(730, 100), position).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static void Button(Transform parent, string value, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = Rect(value, parent, new Vector2(195, 110), position);
        rect.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.48f, 0.62f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(action);
        TextMeshProUGUI label = Label(rect, value, Vector2.zero, 42);
        label.rectTransform.sizeDelta = rect.sizeDelta;
    }

    private void Append(string digit) { if (password.Length < 8) password += digit; Refresh(); }
    private void Refresh() { digits.text = new string('*', password.Length) + new string('_', 8 - password.Length); }
    private void Submit()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (!DingfengGMAccess.IsValid(password, now))
        {
            password = "";
            Refresh();
            message.text = "口令不正确，请重新输入";
            return;
        }
        string entered = password;
        CloseDialog();
        DingfengGMAccess.OpenWithPassword(entered, now);
    }

    private void CloseDialog()
    {
        password = "";
        if (dialog)
        {
            dialog.SetActive(false);
            if (Application.isPlaying) Destroy(dialog); else DestroyImmediate(dialog);
            dialog = null;
        }
        ResetGesture();
    }
}
