using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// 
/// 长工
/// 2023-05-25 19:51
/// </summary>
public class EventMouse : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public FunctionUtils.Handler downFun = null;
    public FunctionUtils.Handler upFun = null;

    public void OnPointerDown(PointerEventData eventData)
    {
        this.downFun();
        // Debug.Log("点击了：" + eventData.pointerPress.name);
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        this.upFun();
        // Debug.Log("点击了：" + eventData.pointerPress.name);
    }

}