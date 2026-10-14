using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Events;

public class FlyFixedSpeedOptimized : MonoBehaviour
{
    public Vector3 targetPosition;
    public float flySpeed = 10.0f;
    public float controlPointOffsetRange = 3.0f;
    public bool startOnAwake = true;

    private Vector3 startPosition;
    private Vector3 controlPoint1;
    private Vector3 controlPoint2;
    private bool isFlying = false;

    // 优化：使用查找表
    private List<Vector3> bezierPoints;
    private List<float> cumulativeLengths;
    private float totalLength;
    private float currentDistance;
    private UnityAction callBack;

    public void StartFlying(Vector3 targetPos, UnityAction callBack)
    {
        this.callBack = callBack;
        targetPosition = targetPos;
        startPosition = transform.position;
        isFlying = true;
        currentDistance = 0f;

        GenerateRandomControlPoints();
        PrecomputeBezierCurve(); // 预计算曲线

        // 可以在这里播放音效
    }

    void GenerateRandomControlPoints()
    {
        Vector3 midPoint = (startPosition + targetPosition) / 2;
        Vector3 flyDirection = (targetPosition - startPosition).normalized;
        Vector3 perpendicularDir = Vector3.Cross(flyDirection, Vector3.forward).normalized;

        float randomOffset1 = Random.Range(-controlPointOffsetRange, controlPointOffsetRange);
        controlPoint1 = midPoint + perpendicularDir * randomOffset1;
        controlPoint1 += flyDirection * Random.Range(-controlPointOffsetRange * 0.5f, controlPointOffsetRange * 0.5f);

        float randomOffset2 = Random.Range(-controlPointOffsetRange, controlPointOffsetRange);
        controlPoint2 = midPoint + perpendicularDir * randomOffset2;
        controlPoint2 += flyDirection * Random.Range(-controlPointOffsetRange * 0.5f, controlPointOffsetRange * 0.5f);
    }

    // 预计算贝塞尔曲线点
    void PrecomputeBezierCurve()
    {
        int segments = 50; // 更多的分段以获得更平滑的速度
        bezierPoints = new List<Vector3>();
        cumulativeLengths = new List<float>();

        totalLength = 0f;
        cumulativeLengths.Add(0f);
        bezierPoints.Add(startPosition);

        Vector3 prevPoint = startPosition;

        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            Vector3 point = CalculateCubicBezierPoint(t, startPosition, controlPoint1, controlPoint2, targetPosition);
            bezierPoints.Add(point);

            totalLength += Vector3.Distance(prevPoint, point);
            cumulativeLengths.Add(totalLength);
            prevPoint = point;
        }
    }

    void Update()
    {
        if (!isFlying) return;

        currentDistance += flySpeed * Time.deltaTime;

        if (currentDistance >= totalLength)
        {
            transform.position = targetPosition;
            isFlying = false;
            OnFlightComplete();
            return;
        }

        // 使用查找表找到对应的位置
        transform.position = GetPositionFromDistance(currentDistance);
    }

    // 通过距离查找对应的曲线位置
    Vector3 GetPositionFromDistance(float distance)
    {
        // 找到当前距离所在的分段
        int segmentIndex = 0;
        for (int i = 0; i < cumulativeLengths.Count - 1; i++)
        {
            if (distance >= cumulativeLengths[i] && distance <= cumulativeLengths[i + 1])
            {
                segmentIndex = i;
                break;
            }
        }

        if (segmentIndex >= cumulativeLengths.Count - 1)
            return targetPosition;

        // 在当前分段内进行插值
        float segmentStart = cumulativeLengths[segmentIndex];
        float segmentEnd = cumulativeLengths[segmentIndex + 1];
        float segmentLength = segmentEnd - segmentStart;
        float segmentT = (distance - segmentStart) / segmentLength;

        return Vector3.Lerp(bezierPoints[segmentIndex], bezierPoints[segmentIndex + 1], segmentT);
    }

    Vector3 CalculateCubicBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        Vector3 point = uuu * p0;
        point += 3 * uu * t * p1;
        point += 3 * u * tt * p2;
        point += ttt * p3;

        return point;
    }

    void OnFlightComplete()
    {
        // Debug.Log("Icon reached target with fixed speed!");
        this.callBack?.Invoke();
    }
}