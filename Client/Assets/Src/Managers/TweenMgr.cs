using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-14 16:56
/// </summary>
public class TweenMgr
{
    /// <summary>
    /// 
    /// </summary>
    public static TweenerCore<Vector3, Vector3, VectorOptions> DOMove(Transform target, Vector3 fromPos, Vector3 toPos, float speed = 2f)
    {
        float dic = Vector3.Distance(fromPos, toPos);
        float times = dic / speed;
        TweenerCore<Vector3, Vector3, VectorOptions> tweenerCore = target.DOMove(toPos, times).SetEase(Ease.Linear);
        return tweenerCore;
    }
    /// <summary>
    /// 
    /// </summary>
    public static float GetTimeBySpeed(Vector3 fromPos, Vector3 toPos, float speed = 4f)
    {
        float dic = Vector3.Distance(fromPos, toPos);
        float times = dic / speed;
        return times;
    }
    public static TweenerCore<Vector3, Vector3, VectorOptions> DOMove2D(Transform target, Vector3 fromPos, Vector3 toPos, float speed = 2f)
    {
        float dic = Vector2.Distance(fromPos, toPos);
        float times = dic / speed;
        TweenerCore<Vector3, Vector3, VectorOptions> tweenerCore = target.DOMove(toPos, times).SetEase(Ease.Linear);
        return tweenerCore;
    }

    public static TweenerCore<Vector2, Vector2, VectorOptions> DOAnchorPos(RectTransform target, Vector2 fromPos, Vector2 toPos, float speed = 1000f)
    {
        float dic = Vector2.Distance(fromPos, toPos);
        float time = dic / speed;
        TweenerCore<Vector2, Vector2, VectorOptions> tweenerCore = target.DOAnchorPos(toPos, time).SetEase(Ease.InOutQuad);
        Debug.Log(time + " " + dic + " " + toPos + " " + fromPos);
        return tweenerCore;
    }
}