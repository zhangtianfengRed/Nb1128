using UnityEngine;
 
public class ThrowParabola : MonoBehaviour
{
    public float a = 10f; // 控制抛物线弧度
    public float k = 1f;  // 控制高度
    public float b = 0f;  // z轴偏移
    public float h = 0f;  // 水平参数偏移
    public float t = 0f;  // 时间
    public float speed = 1f; // 运动速度
 
    void Update()
    {
        t += Time.deltaTime * speed; // 更新时间
        float x = a * (t - h); // 根据参数方程计算x位置
        float y = k * (a * (t - h)) * (a * (t - h)); // 根据参数方程计算y位置
        transform.position = new Vector3(x, y, b); // 设置物体位置
    }
}