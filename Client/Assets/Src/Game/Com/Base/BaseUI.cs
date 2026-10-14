using UnityEngine;

public class BaseUI : MonoBehaviour
{
    // protected GameObject ui;
    protected bool isShow;

    public bool IsShow { get => isShow; set => isShow = value; }

    public virtual void Init<T>(T obj)
    {
    }
    public virtual void Init<T, W>(T arg1, W arg2)
    {
    }
    public virtual void Init<T, W, E>(T arg1, W arg2, E arg3)
    {
    }
    public virtual void Init<T, W, E, R>(T arg1, W arg2, E arg3, R arg4)
    {
    }
    public virtual void Init<T, W, E, R, Y>(T arg1, W arg2, E arg3, R arg4, Y arg5)
    {
    }
    public virtual void Init()
    {
    }
    public virtual void Show()
    {
        this.ShowFun();
    }
    public virtual void Show<T>(T t)
    {
        this.ShowFun();
    }
    public virtual void Show<T, W>(T t, W w)
    {
        this.ShowFun();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void ShowFun()
    {
        if(this.isShow){
            // this.Hide();
        }
        this.isShow = true;
        // this.AddEvent();
    }
    public virtual void Hide()
    {
        this.isShow = false;
        // this.gameObject.SetActive(false);
        // this.RemoveEvent();
    }
    public virtual void Dispose()
    {
        // this.Hide();
        //移除组件，不会销毁物体
        Destroy(this);
        //销毁组件所在的物体
        Destroy(this.gameObject);
    }
    // protected virtual void AddEvent()
    // {
    // }

    // protected virtual void RemoveEvent()
    // {
    // }

}
