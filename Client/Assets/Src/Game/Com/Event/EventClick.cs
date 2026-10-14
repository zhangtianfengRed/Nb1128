using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
/** 3D适用 摄像机需要挂 PhysicsRaycaster 脚本*/
public class EventClick : MonoBehaviour, IPointerClickHandler
{
    // Start is called before the first frame update
    //
    private float num;
    public delegate void VoidDelegate();
    public delegate void VoidDelegate<T>(T arg1);

    public VoidDelegate callBack = null;
    public VoidDelegate<GameObject> callBackT = null;

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.pointerPress.name == this.transform.name)
        {
            if (callBack != null)
            {
                callBack();
            }
            else if (callBackT != null)
            {
                callBackT(this.gameObject);
            }
        }
        // Debug.Log("点击了：" + eventData.pointerPress.name);
        // EventMgr.Dispatcher(GameEventType.OnPointerClick, eventData.pointerEnter);
    }
}
