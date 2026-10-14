using UnityEngine;
using UnityEngine.Events;

public class GlowPointController : MonoBehaviour
{
    public float moveSpeed = 1f; // 光点移动速度
    //
    private Vector3 targetPos;
    private UnityAction callback;
    /// <summary>
    /// 
    /// </summary>
    public void SetTargetPos(Vector3 targetPos, UnityAction callback)
    {
        this.targetPos = targetPos;
        this.callback = callback;
    }
    void Update()
    {
        // 使光点跟随鼠标移动
        Vector3 mousePosition = targetPos;
        transform.position = Vector3.MoveTowards(transform.position, mousePosition, moveSpeed * Time.deltaTime);
        if (transform.position == this.targetPos)
        {
            this.callback.Invoke();
            GameObject.Destroy(this.gameObject);
        }
    }
}