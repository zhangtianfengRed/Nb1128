using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 地块效果提示：点按带卡牌的效果地块时，在该地块上方弹出效果名与触发条件。
/// 纯展示控件：整组 raycastTarget=false（CanvasGroup.blocksRaycasts=false 双保险），
/// 不拦截任何点击；显示 3.5 秒后自动消失（TimeManager.OnceUnscaled），再次点击/起拖也会刷新或隐藏。
/// </summary>
public static class TileEffectTip
{
    private const float AutoHideSeconds = 3.5f;
    private const float CanvasOffsetYPx = 90f;   // 面板中心相对地块 UI 点的上移量（画布像素）
    private const float PanelWidth = 460f;
    private const float PanelHeight = 150f;

    private static GameObject panel;
    private static TextMeshProUGUI titleText;
    private static TextMeshProUGUI descText;
    private static TimeTaskDelegate hideTask;

    /// <summary>
    /// 在指定地块上方显示效果提示（sceneWorldPos 为场景世界坐标，如 FightBgItem.transform.position）。
    /// </summary>
    public static void Show(Vector3 sceneWorldPos, CardRef cardRef)
    {
        if (cardRef == null)
        {
            return;
        }

        SkillRef skill = null;
        try
        {
            skill = SkillMgr.Instance.GetRef(cardRef.skillID);
        }
        catch
        {
            skill = null;
        }

        string title;
        if (skill != null && !string.IsNullOrEmpty(skill.chineseName))
        {
            title = skill.chineseName;
        }
        else
        {
            title = cardRef.name;
        }

        string triggerHint;
        if ((ECardTriggerType)cardRef.triggerType == ECardTriggerType.Ad)
        {
            triggerHint = "观看广告后生效";
        }
        else
        {
            triggerHint = "有士兵驻扎时自动生效";
        }

        if (!string.IsNullOrEmpty(cardRef.des))
        {
            triggerHint = triggerHint + "\n" + cardRef.des;
        }

        EnsurePanel();
        if (panel == null)
        {
            return;
        }

        Vector3 uiPos = Vector3Utils.ScenesToUIPoint(sceneWorldPos);
        float offsetY = CanvasOffsetYPx * panel.transform.lossyScale.y;
        panel.transform.position = new Vector3(uiPos.x, uiPos.y + offsetY, uiPos.z);

        panel.gameObject.SetActive(true);
        titleText.text = title;
        descText.text = triggerHint;

        if (hideTask != null)
        {
            TimeManager.Instance.RemoveLoop(hideTask);
        }
        hideTask = () => TileEffectTip.Hide();
        TimeManager.Instance.OnceUnscaled(AutoHideSeconds, hideTask);
    }

    public static void Hide()
    {
        if (hideTask != null)
        {
            TimeManager.Instance.RemoveLoop(hideTask);
            hideTask = null;
        }
        if (panel != null)
        {
            panel.gameObject.SetActive(false);
        }
    }

    public static bool IsVisible()
    {
        return panel != null && panel.activeSelf;
    }

    private static void EnsurePanel()
    {
        if (panel != null)
        {
            return;
        }
        if (GameUI.Instance == null || GameUI.Instance.sceneTip == null)
        {
            return;
        }

        panel = new GameObject("TileEffectTip", typeof(RectTransform));
        panel.transform.SetParent(GameUI.Instance.sceneTip.transform, false);

        RectTransform rect = panel.transform as RectTransform;
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        }

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.78f);
        bg.raycastTarget = false;

        CanvasGroup canvasGroup = panel.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;

        titleText = CreateText("title", 30, new Color(1f, 0.92f, 0.6f), new Vector2(0f, 28f));
        descText = CreateText("desc", 24, new Color(0.92f, 0.92f, 0.92f), new Vector2(0f, -18f));

        panel.gameObject.SetActive(false);
    }

    private static TextMeshProUGUI CreateText(string nodeName, int fontSize, Color color, Vector2 anchoredPos)
    {
        GameObject go = new GameObject(nodeName, typeof(RectTransform));
        go.transform.SetParent(panel.transform, false);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        ApplyFont(text);
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        RectTransform rect = go.transform as RectTransform;
        if (rect != null)
        {
            rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
            rect.anchoredPosition = anchoredPos;
        }
        return text;
    }

    private static void ApplyFont(TextMeshProUGUI text)
    {
        if (text == null)
        {
            return;
        }

        TMP_FontAsset fontAsset = TMP_Settings.defaultFontAsset;
        if (fontAsset == null)
        {
            if (GameUI.Instance != null && GameUI.Instance.sceneTip != null)
            {
                TextMeshProUGUI[] existingTexts = GameUI.Instance.sceneTip.GetComponentsInChildren<TextMeshProUGUI>(true);
                if (existingTexts != null)
                {
                    for (int i = 0; i < existingTexts.Length; i++)
                    {
                        TextMeshProUGUI candidate = existingTexts[i];
                        if (candidate != null && candidate.font != null)
                        {
                            fontAsset = candidate.font;
                            text.fontSharedMaterial = candidate.fontSharedMaterial;
                            break;
                        }
                    }
                }
            }
        }

        if (fontAsset != null)
        {
            text.font = fontAsset;
        }
    }
}
