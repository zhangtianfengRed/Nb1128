using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-26 19:43
/// </summary>
public class LivingBar : BaseLifeBar
{
    //
    public LifeData data;
    private RectTransform shieldFill;

    internal void SetShield(float fraction)
    {
        if (fraction <= 0f)
        {
            if (this.shieldFill != null) this.shieldFill.gameObject.SetActive(false);
            return;
        }
        if (this.shieldFill == null)
        {
            var overlay = new GameObject("ShieldFill", typeof(RectTransform), typeof(Image));
            this.shieldFill = (RectTransform)overlay.transform;
            this.shieldFill.SetParent(this.transform, false);
            Image image = overlay.GetComponent<Image>();
            image.color = new Color(.96f, .98f, 1f, .95f);
            image.raycastTarget = false;
        }
        this.shieldFill.anchorMin = new Vector2(0f, .82f);
        this.shieldFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
        this.shieldFill.offsetMin = this.shieldFill.offsetMax = Vector2.zero;
        this.shieldFill.gameObject.SetActive(true);
    }

    public override void Init()
    {
        base.Init();

    }
    public override void Show<T>(T t)
    {
        this.data = t as LifeData;
        base.Show(t);

    }
    public override void Hide()
    {
        this.SetShield(0f);
        base.Hide();

    }
}
