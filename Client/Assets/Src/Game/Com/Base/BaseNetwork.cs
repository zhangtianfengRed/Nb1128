/// <summary>
/// 
/// 长工
/// 2023-11-27 11:27
/// </summary>
public class BaseNetwork
{
    //
    protected HttpMgr httpMgr;
    public BaseNetwork()
    {
        this.Init();
        this.httpMgr = HttpMgr.Instance;
    }
    public virtual void Init()
    {

    }
    public virtual void OnReset()
    {

    }
}