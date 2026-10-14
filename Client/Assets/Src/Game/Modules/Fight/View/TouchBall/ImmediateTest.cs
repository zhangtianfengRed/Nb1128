using UnityEngine;

public class ImmediateTest : MonoBehaviour
{
    void Start()
    {
        // 立即创建一个测试球体
        GameObject testSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        testSphere.name = "测试球体";
        testSphere.transform.position = new Vector3(0, 0, 10f); // 放在摄像机前方
        
        Debug.Log("创建了测试球体，请点击球体进行测试");
        Debug.Log($"球体位置: {testSphere.transform.position}");
        Debug.Log($"请确保球体在摄像机视野内");
    }
    
    void Update()
    {
        // 每帧都检测，不需要点击
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.yellow, 0.1f);
        
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit))
        {
            Debug.Log($"✓ 鼠标悬停在: {hit.collider.name}");
        }
        
        // 点击检测
        if (Input.GetMouseButtonDown(0))
        {
            if (Physics.Raycast(ray, out hit))
            {
                Debug.Log($"🎯 点击命中: {hit.collider.name}");
            }
            else
            {
                Debug.Log("❌ 点击未命中任何物体");
                
                // 显示鼠标位置
                Vector3 mousePos = Input.mousePosition;
                Debug.Log($"鼠标位置: {mousePos}");
                Debug.Log($"请尝试点击测试球体的中心区域");
            }
        }
    }
}