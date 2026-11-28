using DG.Tweening;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class ExclamationBadgePulse : MonoBehaviour
{
    private const float PeakMultiplier = 1.2f;
    private const float HalfCycleSeconds = 0.45f;

    private RectTransform badgeRect;
    private Vector3 baseScale;
    private Tween pulse;

    private void Awake()
    {
        badgeRect = (RectTransform)transform;
    }

    private void OnEnable()
    {
        baseScale = badgeRect.localScale;
        Vector3 peakScale = new Vector3(baseScale.x * PeakMultiplier, baseScale.y * PeakMultiplier, baseScale.z);
        pulse = badgeRect.DOScale(peakScale, HalfCycleSeconds)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetRecyclable(false);
    }

    private void OnDisable()
    {
        if (pulse == null) return;

        pulse.Kill();
        pulse = null;
        badgeRect.localScale = baseScale;
    }
}
