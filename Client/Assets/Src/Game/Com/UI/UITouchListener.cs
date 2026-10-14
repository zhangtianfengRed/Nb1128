using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 
/// 长工
/// 2022-09-07 16:19
/// </summary>
public class UITouchListener : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    public delegate void VoidDelegate(Transform obj, object param);
    // public delegate void EventCallBack();

    public VoidDelegate DownCall = null;
    public object DownParam = null;
    public VoidDelegate UpCall = null;
    public object UpParam = null;
    public VoidDelegate EnterCall = null;
    public object EnterParam = null;
    public VoidDelegate ExitCall = null;
    public object ExitParam = null;

    //
    
    public void OnPointerDown(PointerEventData data)
    {
        if (DownCall != null)
        {
            DownCall(transform, DownParam);
        }
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (UpCall != null)
        {
            UpCall(transform, UpParam);
        }
    }

    public void SetDown(VoidDelegate call, object param = null)
    {
        DownCall = call;
        DownParam = param;
    }

    public void SetUp(VoidDelegate call, object param = null)
    {
        UpCall = call;
        UpParam = param;
    }
    public void OnPointerEnter(PointerEventData data)
    {
        if (EnterCall != null)
        {
            EnterCall(transform, EnterParam);
        }
    }
    // 移动
    public void SetEnter(VoidDelegate call, object param = null)
    {
        EnterCall = call;
        EnterParam = param;
    }
    public void OnPointerExit(PointerEventData data)
    {
        if (ExitCall != null)
        {
            ExitCall(transform, ExitParam);
        }
    }
    // 退出
    public void SetExit(VoidDelegate call, object param = null)
    {
        ExitCall = call;
        ExitParam = param;
    }
}
