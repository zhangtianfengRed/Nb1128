using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// 
/// 长工
/// 2023-02-10 15:44
/// </summary>
public class EventClick3D : MonoBehaviour
{
    public delegate void VoidDelegate();
    public VoidDelegate callBack = null;
    protected Camera cam;
    private Vector3 lastPos;
    private Vector3 currentPos;

    void Start()
    {
        this.cam = GameUI.Instance.mainCamera;
    }
    void Update()
    {
        // if (SeaMgr.Instance.OrStopCamerasNum())
        // {
        //     return;
        // }
        if (Input.GetMouseButtonDown(0))
        {
            // Camera camera = this.gameObject.GetComponent<Camera>();
            // this.fieldOfView = camera.fieldOfView;

            // currentPos = Input.mousePosition;
            // timer = 0;
            RaycastHit hitInfo;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out hitInfo, 200f))
            {
                //划出射线 只有在Scene视图中才能看到
                // Debug.DrawLine(ray.origin, hitInfo.point);
                GameObject go = hitInfo.collider.gameObject;
                //组件的名字
                if (go.name == this.name)
                {
                    lastPos = Input.mousePosition;
                }
            }
        }
        // click = mouseSingleClick ? Input.GetMouseButtonDown(0) : Input.GetMouseButton(0);
        if (Input.GetMouseButtonUp(0))
        {
            currentPos = Input.mousePosition;
            float mathY = Mathf.Abs(currentPos.y - lastPos.y);
            if (mathY > 10f)
            {
                return;
            }
            lastPos = Vector3.zero;
            EventSystem eventSystem = EventSystem.current;
            PointerEventData pointerEventData = new PointerEventData(eventSystem);
            pointerEventData.position = Input.mousePosition;
            List<RaycastResult> uiRaycastResultCache = new List<RaycastResult>();
            eventSystem.RaycastAll(pointerEventData, uiRaycastResultCache);
            if (uiRaycastResultCache.Count == 0)//点击到UI
                return;
            GameObject go = uiRaycastResultCache[0].gameObject;

            // uiRaycastResultCache
            // Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            //从摄像机发出到点击坐标的射线
            // RaycastHit hitInfo;

            // if (Physics.Raycast(ray, out hitInfo, 100f))
            {
                //划出射线 只有在Scene视图中才能看到
                // Debug.DrawLine(ray.origin, hitInfo.point);
                // GameObject go = hitInfo.collider.gameObject;
                // print(btnName);
                // screenSpace = cam.WorldToScreenPoint(go.transform.position);
                // offset = go.transform.position - cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, Input.mousePosition.z));
                //物体的名字
                // raycastName = go.name;
                //组件的名字
                if (go.name == this.name)
                {
                    // Debug.Log("22");
                    if (callBack != null)
                    {
                        callBack();
                    }
                }
            }
        }
    }
}