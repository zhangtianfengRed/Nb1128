using UnityEngine;
using UnityEngine.EventSystems;
/// <summary>
/// 
/// 长工
/// 2022-09-12 14:17
/// </summary>
public class DragHandler : MonoBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    public delegate void VoidDelegate(Transform obj, PointerEventData param);

    public VoidDelegate DownCall = null;
    public object DownParam = null;
    public VoidDelegate UpCall = null;
    public object UpParam = null;
    public VoidDelegate MoveCall = null;
    public object MoveParam = null;

    private bool isDrag = true;
    // private float startTime = 0;
    // private float startDragHorizontal;
    // private Vector3 startDragVec;

    public void OnEndDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        Debug.Log("----拖动结束");
        isDrag = false;
        //开始拖动
        if (UpCall != null)
        {
            UpCall(transform, eventData);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        Debug.Log("----开始拖动");
        isDrag = true;
        //开始拖动
        // startDragHorizontal = rect.horizontalNormalizedPosition;  //horizontalNormalizedPosition这个参数是scrollRect滑动期间变化的x坐标值，在（0， 1）之间
        // eventData.
        // this.startDragVec = Input.mousePosition;
        if (DownCall != null)
        {
            DownCall(transform, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        if(!isDrag){
            return;
        }
        if (MoveCall != null)
        {
            MoveCall(transform, eventData);
        }
    }

    public void SetBeginDrag(VoidDelegate call, object param = null)
    {
        DownCall = call;
        DownParam = param;
    }

    public void SetEndDrag(VoidDelegate call, object param = null)
    {
        UpCall = call;
        UpParam = param;
    }
    public void SetDrag(VoidDelegate call, object param = null)
    {
        MoveCall = call;
        MoveParam = param;
    }

}