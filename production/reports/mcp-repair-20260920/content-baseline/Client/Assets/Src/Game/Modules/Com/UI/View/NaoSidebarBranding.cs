using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Product-scoped overlays; the original tutorial and other products remain untouched.</summary>
public sealed class NaoSidebarBranding : MonoBehaviour
{
    public const string GameName = "脑子跟不上";
    [SerializeField] private Sprite icon;
    [SerializeField] private TMP_FontAsset brandFont;
    private GameObject overlay;

    private void OnEnable()
    {
        bool show = DouyinSDKMgr.IsSidebarPlatformEnabled && AdBuildRuntimeConfig.IsNaoProduct;
        if (show && overlay == null) CreateOverlay();
        if (overlay != null) overlay.SetActive(show);
    }

    private void CreateOverlay()
    {
        var guide = transform.Find("guideImage") as RectTransform;
        var template = transform.Find("taskDesc")?.GetComponent<TextMeshProUGUI>();
        if (guide == null || template == null || template.font == null || icon == null || brandFont == null) return;
        // Only this instantiated Nao panel changes font; no shared asset/fallback list is mutated.
        template.font = brandFont;
        template.fontSharedMaterial = brandFont.material;

        var root = new GameObject("NaoBranding", typeof(RectTransform));
        overlay = root;
        var rootRect = (RectTransform)root.transform;
        rootRect.SetParent(guide, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
        root.layer = guide.gameObject.layer;

        // Source tutorial is 1888 x 833. Cover BOTH the old icon and baked-in name,
        // entirely inside the red callout, retaining the arrows and instructions.
        var cover = AddRect("CoverOldBrand", rootRect, 105, 449, 345, 351);
        var background = cover.gameObject.AddComponent<Image>();
        background.color = Color.white;
        background.raycastTarget = false;

        var portrait = AddRect("Icon", rootRect, 140, 456, 262, 252);
        var image = portrait.gameObject.AddComponent<Image>();
        image.sprite = icon;
        image.preserveAspect = true;
        image.raycastTarget = false;

        var labelRect = AddRect("GameName", rootRect, 107, 722, 340, 74);
        var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = template.font;
        label.fontSharedMaterial = template.font.material;
        label.text = GameName;
        label.color = Color.black;
        label.fontSize = 22;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 22;
        label.enableWordWrapping = false;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private static RectTransform AddRect(string name, RectTransform parent, float x, float y, float w, float h)
    {
        var node = new GameObject(name, typeof(RectTransform));
        node.layer = parent.gameObject.layer;
        var rect = (RectTransform)node.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x / 1888f, 1f - (y + h) / 833f);
        rect.anchorMax = new Vector2((x + w) / 1888f, 1f - y / 833f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
