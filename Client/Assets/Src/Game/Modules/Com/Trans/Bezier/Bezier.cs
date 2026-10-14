using UnityEngine;

public class Bezier : MonoBehaviour
{
    private Vector3 startPoint; // 起点
    private Vector3 throughPoint; // 通过点
    private Vector3 endPoint; // 终点
    public Transform startObj; // 起点
    public Transform throughObj; // 通过点
    public Transform endObj; // 终点
    public float curvature = 0.5f; // 曲率

    void Start()
    {
        LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();

    }
    /// <summary>
    /// 
    /// </summary>
    private void Update()
    {
        this.Bezier2Path();
    }
    /// <summary>
    /// 
    /// </summary>
    private void Bezier2Path()
    {
        this.startPoint = this.startObj.position;
        this.throughPoint = this.throughObj.position;
        this.endPoint = this.endObj.position;
        // 计算控制点
        Vector2 controlPoint = Vector2.zero;
        controlPoint.x = this.GetPoint(this.throughPoint.x, startPoint.x, endPoint.x, this.curvature);
        controlPoint.y = this.GetPoint(this.throughPoint.y, startPoint.y, endPoint.y, this.curvature);
        // x1 =（x - (1 - t) ^ 2 * X0 - t ^ 2 * X2）/ 2t(1 - t)

        // 绘制贝塞尔曲线（简单起见，这里只使用一个控制点）
        Vector3[] points = new Vector3[] { startPoint, controlPoint, endPoint };
        // points[0] = startPoint;
        // points[1] = controlPoint;
        // points[2] = endPoint;
        // points[3] = throughPoint;

        Vector3[] pathvec = BezierUtils.Bezier2Path(startPoint, controlPoint, endPoint, 10);

        // 绘制曲线（这里使用LineRenderer组件）
        LineRenderer lineRenderer = gameObject.GetComponent<LineRenderer>();
        lineRenderer.positionCount = pathvec.Length;
        lineRenderer.SetPositions(pathvec);

    }
    /// <summary>
    /// 
    /// </summary>
    private float GetPoint(float x, float x0, float x2, float t)//（x-(1-t)^2*X0-t^2*X2）/2t(1-t)
    {
        return (x - Mathf.Pow(1 - t, 2) * x0 - Mathf.Pow(t, 2) * x2) / (2 * t * (1 - t));
    }
}