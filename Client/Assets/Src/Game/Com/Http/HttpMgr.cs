using UnityEngine.Events;

/// <summary>
/// 
/// 长工
/// 2023-11-26 16:45
/// </summary>
public class HttpMgr : BaseMgr<HttpMgr>, IMgr
{
    //
    public HttpRequest request;

    public override void Init()
    {
        base.Init();
        this.request = HttpRequest.Instance;
        this.request.account = GDeviceUtils.GetDeviceUniqueIdentifier();
        // this.SetHttpData(HttpEnum.PlayerName, DeviceUtils.GetDeviceName());
    }
    /// <summary>
    /// 
    /// </summary>
    public void GetAllHttpData(string dataStr, UnityAction<HttpData> OnCallback)
    {
        dataStr = dataStr + "=1";
        this.request.GetRequest(dataStr, OnCallback);
    }
    public void GetAllHttpData(string dataStr, string dataStr2, UnityAction<HttpData> OnCallback)
    {
        dataStr = dataStr + "=1" + "&" + dataStr2 + "=1";
        this.request.GetRequest(dataStr, OnCallback);
    }
    /// <summary>
    /// 
    /// </summary>
    public void GetMyHttpData(string dataStr, UnityAction<HttpData> OnCallback)
    {
        dataStr = "account=" + this.request.account + "&" + dataStr + "=1";
        this.request.GetRequest(dataStr, OnCallback);
    }
    /// <summary>
    /// 
    /// </summary>
    public void GetMyHttpData(string dataStr, string dataStr2, UnityAction<HttpData> OnCallback)
    {
        dataStr = "account=" + this.request.account + "&" + dataStr + "=1" + "&" + dataStr2 + "=1";
        this.request.GetRequest(dataStr, OnCallback);
    }
    public void SetHttpData(string dataStr, string dataVal, UnityAction<HttpData> OnCallback = null)
    {
        dataStr = "&" + dataStr + "=" + dataVal;
        this.request.SetRequest(dataStr, OnCallback);
    }
}