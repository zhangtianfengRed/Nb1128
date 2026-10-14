using UnityEngine;
/// <summary>
/// 自动旋转
/// 长工
/// 2023-04-15 21:59
/// </summary>
public class RotateMove : MonoBehaviour
{
    public Vector3 movePoint = Vector3.zero;
    void Update()
    {
        this.transform.Rotate(this.movePoint);
    }

}