using UnityEngine;
using UnityEngine.Events;

public class Parabola2D : MonoBehaviour
{
    [Header("目标设置")]
    public Transform target;

    public float time = 1;//代表从A点出发到B经过的时长
    //
    private float moveSpeed = 1.5F;


    // public Transform pointA;//点A

    // public Transform pointB;//点B

    public float g = -10;//重力加速度

    // Use this for initialization

    // private Vector3 oldPos;//前一帧位置
    private Vector3 speed;//初速度向量

    private Vector3 Gravity;//重力向量
    // private Vector3 rotateSpeed;//旋转
    private float dTime = 0;
    //
    private float bl;
    protected Vector3 targetPos;

    private bool isMoving = false;
    // private LineRenderer lineRenderer;

    private UnityAction endBack;
    /// <summary>
    /// 
    /// </summary>
    public void OnStart(UnityAction endBack, Transform target)
    {
        this.endBack = endBack;
        this.target = target;
        this.targetPos = this.target.transform.position;

        // this.isMoving = true;
        LaunchToTarget();
    }
    public void OnStart(Vector3 targetPos, UnityAction endBack = null)
    {
        this.endBack = endBack;
        // this.target = target;
        this.targetPos = targetPos;

        // this.isMoving = true;
        LaunchToTarget();
    }

    // void Start()
    // {
    //     if (showTrajectory)
    //     {
    //         InitializeTrajectoryRenderer();
    //     }
    // }

    void Update()
    {
        // if (Input.GetKeyDown(KeyCode.Space) && target != null)
        // {
        //     LaunchToTarget();
        // }

        if (isMoving)
        {
            UpdateMovement();
        }
    }

    // void InitializeTrajectoryRenderer()
    // {
    //     lineRenderer = GetComponent<LineRenderer>();
    //     if (lineRenderer == null)
    //     {
    //         lineRenderer = gameObject.AddComponent<LineRenderer>();
    //     }

    //     lineRenderer.startWidth = 0.1f;
    //     lineRenderer.endWidth = 0.05f;
    //     lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
    //     lineRenderer.startColor = Color.green;
    //     lineRenderer.endColor = Color.red;
    // }

    void LaunchToTarget()
    {
        // this.rotateSpeed = new Vector3(0, 0, this.data.rotateSpeed);

        // Transform tfA = transform;
        // Transform tfB = this.target.transform;
        Vector3 pointA = transform.position;
        Vector3 pointB = this.targetPos;

        // transform.position = pointA.position;//将物体置于A点

        // this.data.moveSpeed = 5;
        // float moveTime = Vector2.Distance(pointB, pointA) / this.moveSpeed;
        // this.bl = time / moveTime;
        this.bl = this.moveSpeed;
        // if (time < 1)
        // {
        //     time = 1;
        // }
        //通过一个式子计算初速度

        speed = new Vector3((pointB.x - pointA.x) / time, (pointB.y - pointA.y) / time - 0.5f * g * time, 0);

        Gravity = Vector3.zero;//重力初始速度为0
        // 组件随对象池复用：必须清零上一次飞行的累积计时，否则 dTime 已 >1 时
        // 本次发射会在首帧直接吸附到终点（表现为“起飞即消失、瞬移到目标点”）。
        this.dTime = 0f;

        isMoving = true;

        // Debug.Log($"发射参数:");
        // Debug.Log($"- 水平距离: {Mathf.Abs(horizontalDistance):F2}");
        // Debug.Log($"- 水平速度: {horizontalSpeed:F2}");
        // Debug.Log($"- 垂直初速度: {requiredVerticalSpeed:F2}");
        // Debug.Log($"- 总飞行时间: {flightTime:F2}s");
    }

    void UpdateMovement()
    {
        float time = Time.fixedDeltaTime * this.bl;

        Gravity.y = g * (dTime += time);//v=at

        //模拟位移

        // transform.Translate((speed + Gravity) * time);
        transform.position += (speed + Gravity) * time;

        // transform.Translate(Gravity * Time.fixedDeltaTime);

        if (dTime > 1f)
        // if (Vector2.Distance(this.transform.position, targetPos) < 0.1f)
        // if (this.transform.position.y < targetPos.y && Gravity.y < -5)
        {
            this.isMoving = false;
            this.transform.position = targetPos;
            this.endBack?.Invoke();
            return;
        }

    }


}