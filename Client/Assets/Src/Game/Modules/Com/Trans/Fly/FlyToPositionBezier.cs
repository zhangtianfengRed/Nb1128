using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 
/// 长工
/// 2025-11-26 20:27
/// </summary>

public class FlyToPositionBezier : MonoBehaviour
{
    public Vector3 targetPosition;
    public float flyDuration = 1.5f;
    // 控制点随机偏移的范围
    public float controlPointOffsetRange = 3.0f;
    public bool startOnAwake = true;

    private Vector3 startPosition;
    private Vector3 controlPoint1;
    private Vector3 controlPoint2;
    private float startTime;
    private bool isFlying = false;
    private UnityAction callBack;
    
    void Awake()
    {
        // if (startOnAwake)
        // {
        //     StartFlying(targetPosition);
        // }
    }

    public void StartFlying(Vector3 targetPos, UnityAction callBack)
    {
        this.callBack = callBack;
        targetPosition = targetPos;
        startPosition = transform.position;
        startTime = Time.time;
        isFlying = true;

        // 生成随机的控制点
        GenerateRandomControlPoints();

        // 可以在这里播放一个音效
        // AudioManager.Instance.PlaySFX("IconFly");
    }

    void GenerateRandomControlPoints()
    {
        Vector3 midPoint = (startPosition + targetPosition) / 2;

        // 计算飞行方向
        Vector3 flyDirection = (targetPosition - startPosition).normalized;
        // 计算一个垂直方向
        Vector3 perpendicularDir = Vector3.Cross(flyDirection, Vector3.forward).normalized;

        // 随机化控制点1（在路径前半部分）
        float randomOffset1 = Random.Range(-controlPointOffsetRange, controlPointOffsetRange);
        controlPoint1 = midPoint + perpendicularDir * randomOffset1;
        // 可以再给一个向前或向后的偏移，增加立体感
        controlPoint1 += flyDirection * Random.Range(-controlPointOffsetRange * 0.5f, controlPointOffsetRange * 0.5f);

        // 随机化控制点2（在路径后半部分）
        float randomOffset2 = Random.Range(-controlPointOffsetRange, controlPointOffsetRange);
        controlPoint2 = midPoint + perpendicularDir * randomOffset2;
        controlPoint2 += flyDirection * Random.Range(-controlPointOffsetRange * 0.5f, controlPointOffsetRange * 0.5f);
    }

    void Update()
    {
        if (!isFlying) return;

        float elapsedTime = Time.time - startTime;
        float t = elapsedTime / flyDuration;

        if (t >= 1.0f)
        {
            transform.position = targetPosition;
            isFlying = false;
            OnFlightComplete();
            return;
        }

        // 使用三次贝塞尔曲线公式计算位置
        transform.position = CalculateCubicBezierPoint(t, startPosition, controlPoint1, controlPoint2, targetPosition);
    }

    // 三次贝塞尔曲线公式
    Vector3 CalculateCubicBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector3 point = uuu * p0; // (1-t)^3 * P0
        point += 3 * uu * t * p1; // 3 * (1-t)^2 * t * P1
        point += 3 * u * tt * p2; // 3 * (1-t) * t^2 * P2
        point += ttt * p3; // t^3 * P3

        return point;
    }

    void OnFlightComplete()
    {
        Debug.Log("Icon reached target via Bezier!");
        // 可以在这里触发其他效果

        this.callBack?.Invoke();
    }

    // 在Scene视图中绘制飞行路径（仅在编辑器下且物体被选中时）
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || !isFlying) return;

        Gizmos.color = Color.red;
        // 绘制贝塞尔曲线
        Vector3 prevPos = startPosition;
        for (int i = 1; i <= 20; i++)
        {
            float t = i / 20.0f;
            Vector3 point = CalculateCubicBezierPoint(t, startPosition, controlPoint1, controlPoint2, targetPosition);
            Gizmos.DrawLine(prevPos, point);
            prevPos = point;
        }

        // 绘制控制点
        Gizmos.color = Color.blue;
        Gizmos.DrawSphere(controlPoint1, 0.1f);
        Gizmos.DrawSphere(controlPoint2, 0.1f);
        Gizmos.DrawLine(startPosition, controlPoint1);
        Gizmos.DrawLine(controlPoint1, controlPoint2);
        Gizmos.DrawLine(controlPoint2, targetPosition);
    }
}