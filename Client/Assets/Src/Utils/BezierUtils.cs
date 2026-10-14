using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-05-07 15:14
/// </summary>
public class BezierUtils
{
    // 2阶贝塞尔曲线
    public static float BezierFloat2(float p0, float p1, float p2, float t)
    {
        return (1 - t) * ((1 - t) * p0 + t * p1) + t * ((1 - t) * p1 + t * p2);
    }
    public static Vector3 BezierVec2(Vector3 p0, Vector3 p1, Vector3 p2, float t)
    {
        return (1 - t) * ((1 - t) * p0 + t * p1) + t * ((1 - t) * p1 + t * p2);
    }
    // 2阶贝塞尔曲线
    // public static Vector3 Bezier2(Vector3 startPos, Vector3 controlPos, Vector3 endPos, float t)
    // {
    //     return (1 - t) * (1 - t) * startPos + 2 * t * (1 - t) * controlPos + t * t * endPos;
    // }

    // 3阶贝塞尔曲线
    public static Vector3 BezierVec3(Vector3 startPos, Vector3 controlPos1, Vector3 controlPos2, Vector3 endPos, float t)
    {
        float t2 = 1 - t;
        return t2 * t2 * t2 * startPos
            + 3 * t * t2 * t2 * controlPos1
            + 3 * t * t * t2 * controlPos2
            + t * t * t * endPos;
    }

    //获取二阶贝塞尔曲线路径数组
    public static Vector3[] Bezier2Path(Vector3 startPos, Vector3 controlPos, Vector3 endPos, int _pointCount)
    {
        Vector3[] path = new Vector3[(int)_pointCount];
        for (int i = 1; i <= _pointCount; i++)
        {
            float t = (float)i / _pointCount;
            path[i - 1] = BezierVec2(startPos, controlPos, endPos, t);
        }
        return path;
    }
    // 计算贝塞尔曲线上一点的控制点
    public static Vector2 CalculateControlPoints(Vector2 startPoint, Vector2 throughPoint, Vector2 endPoint)
    {
        Vector2 controlPoint = Vector2.zero;
        controlPoint.x = GetPoint(throughPoint.x, startPoint.x, endPoint.x, 0.5f);
        controlPoint.y = GetPoint(throughPoint.y, startPoint.y, endPoint.y, 0.5f);
        return controlPoint;
    }
    private static float GetPoint(float x, float x0, float x2, float t)//（x-(1-t)^2*X0-t^2*X2）/2t(1-t)
    {
        return (x - Mathf.Pow(1 - t, 2) * x0 - Mathf.Pow(t, 2) * x2) / (2 * t * (1 - t));
    }
}