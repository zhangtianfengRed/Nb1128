using UnityEngine;

public class GlowPointController2 : MonoBehaviour
{
    public float moveSpeed = 5f; // 光点移动速度

    void Update()
    {
        // 使光点跟随鼠标移动
        // Vector2 mousePosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 mousePosition = Input.mousePosition;
        
        transform.localPosition = Vector2.MoveTowards(transform.localPosition, mousePosition, moveSpeed * Time.deltaTime);
    }
}