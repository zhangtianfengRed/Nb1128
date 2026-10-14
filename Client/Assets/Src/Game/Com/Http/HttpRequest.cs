using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;


public class HttpRequest : UnitySingleton<HttpRequest>
{

    /// <summary>
    /// 根链接
    /// </summary>
    // public string Api = "http://192.168.0.125:8068/api/";
    public string Api = "http://127.0.0.1/get.php?account=";
    public string getApi = "http://139.199.204.226/get.php?";
    public string setApi = "http://139.199.204.226/set.php?account=";
    public string account = "";

    /// <summary>
    /// Token键
    /// </summary>
    private readonly string TokenKey = "token";

    /// <summary>
    /// Token值
    /// </summary>
    public static string Token;

    /// <summary>
    /// Get请求
    /// </summary>
    /// <param name="url"></param>
    public void SetRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IeGetRequest(setApi + this.account + url, OnCallback, Header));
    }
    /// <summary>
    /// Get请求
    /// </summary>
    /// <param name="url"></param>
    public void GetRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IeGetRequest(getApi + url, OnCallback, Header));
    }

    /// <summary>
    /// Get请求(携程)
    /// </summary>
    /// <param name="url"></param>
    private IEnumerator IeGetRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> Header)
    {
        UnityWebRequest webRequest = UnityWebRequest.Get(url);
        if (Token != null)
        {
            webRequest.SetRequestHeader(TokenKey, Token);
        }
        //添加头部内容
        if (Header != null)
            foreach (KeyValuePair<string, string> kvp in Header)
            {
                webRequest.SetRequestHeader(kvp.Key, kvp.Value);
            }
        yield return webRequest.SendWebRequest();
        // if (webRequest.isHttpError || webRequest.isNetworkError)
        if (webRequest.result == UnityWebRequest.Result.ProtocolError || webRequest.result == UnityWebRequest.Result.ConnectionError)
        {
            string text = webRequest.error;
            ErrorHit(webRequest.responseCode);
        }
        else
        {
            if (OnCallback != null)
            {
                string text = webRequest.downloadHandler.text;
                HttpData vipData = HttpData.ToVIPData(text, this.account);
                OnCallback(vipData);
            }
        }
    }

    /// <summary>
    /// Post请求（后台使用@RequestParam接收，传字典，Content-Type类型为：application/x-www-form-urlencoded;charset=UTF-8）
    /// </summary>
    public void PostRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> formFields = null, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IePostRequest(Api + url, OnCallback, formFields, Header));
    }

    /// <summary>
    /// Post请求（后台使用@RequestBody，传Json字符串，Content-Type类型为：application/json;charset=UTF-8）
    /// </summary>
    public void PostRequest(string url, UnityAction<HttpData> OnCallback, string formFields = null, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IePostRequest(Api + url, OnCallback, formFields, Header));
    }

    /// <summary>
    /// Post请求(携程)
    /// </summary>
    /// <param name="url"></param>
    /// <param name="formFields"></param>
    private IEnumerator IePostRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> formFields, Dictionary<string, string> Header)
    {
        UnityWebRequest webRequest = UnityWebRequest.Post(url, formFields);
        if (Token != null)
        {
            webRequest.SetRequestHeader(TokenKey, Token);
        }
        //添加头部内容
        foreach (KeyValuePair<string, string> kvp in Header)
        {
            webRequest.SetRequestHeader(kvp.Key, kvp.Value);
        }
        yield return webRequest.SendWebRequest();
        if (webRequest.result == UnityWebRequest.Result.ProtocolError || webRequest.result == UnityWebRequest.Result.ConnectionError)
        {
            string text = webRequest.error;
            ErrorHit(webRequest.responseCode);
        }
        else
        {
            string text = webRequest.downloadHandler.text;
            HttpData vipData = HttpData.ToVIPData(text, this.account);
            if (OnCallback != null)
            {
                OnCallback(vipData);
            }
        }
    }

    /// <summary>
    /// Post请求(携程)
    /// </summary>
    /// <param name="url"></param>
    /// <param name="formFields"></param>
    private IEnumerator IePostRequest(string url, UnityAction<HttpData> OnCallback, string formFields, Dictionary<string, string> Header)
    {
        UnityWebRequest webRequest = UnityWebRequest.PostWwwForm(url, formFields);
        DownloadHandlerBuffer dhb = new DownloadHandlerBuffer();
        byte[] body = Encoding.UTF8.GetBytes(formFields);
        webRequest.uploadHandler = new UploadHandlerRaw(body);
        webRequest.downloadHandler = dhb;
        if (Token != null)
        {
            webRequest.SetRequestHeader(TokenKey, Token);
        }
        //添加头部内容
        foreach (KeyValuePair<string, string> kvp in Header)
        {
            webRequest.SetRequestHeader(kvp.Key, kvp.Value);
        }
        yield return webRequest.SendWebRequest();
        if (webRequest.result == UnityWebRequest.Result.ProtocolError || webRequest.result == UnityWebRequest.Result.ConnectionError)
        {
            string text = webRequest.error;
            ErrorHit(webRequest.responseCode);
        }
        else
        {
            string text = webRequest.downloadHandler.text;
            HttpData vipData = HttpData.ToVIPData(text, this.account);
            if (OnCallback != null)
            {
                OnCallback(vipData);
            }
        }
    }

    /// <summary>
    /// Put请求
    /// </summary>
    /// <param name="url"></param>
    /// <param name="bodyData"></param>
    /// <param name="OnCallback"></param>
    public void PutRequest(string url, UnityAction<HttpData> OnCallback, string bodyData = null, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IePutRequest(Api + url, OnCallback, bodyData, Header));
    }

    /// <summary>
    /// Put请求(携程)
    /// </summary>
    /// <param name="url"></param>
    /// <param name="bodyData"></param>
    /// <returns></returns>
    public IEnumerator IePutRequest(string url, UnityAction<HttpData> OnCallback, string bodyData, Dictionary<string, string> Header)
    {
        UnityWebRequest webRequest = UnityWebRequest.Put(url, bodyData);
        // if (Token!= null)
        {
            webRequest.SetRequestHeader(TokenKey, Token);
        }
        //添加头部内容
        foreach (KeyValuePair<string, string> kvp in Header)
        {
            webRequest.SetRequestHeader(kvp.Key, kvp.Value);
        }
        yield return webRequest.SendWebRequest();
        if (webRequest.result == UnityWebRequest.Result.ProtocolError || webRequest.result == UnityWebRequest.Result.ConnectionError)
        {
            string text = webRequest.error;
            ErrorHit(webRequest.responseCode);
        }
        else
        {
            string text = webRequest.downloadHandler.text;
            HttpData vipData = HttpData.ToVIPData(text, this.account);
            if (OnCallback != null)
            {
                OnCallback(vipData);
            }
        }
    }

    /// <summary>
    /// Delete请求
    /// </summary>
    /// <param name="url"></param>
    /// <param name="bodyData"></param>
    /// <param name="OnCallback"></param>
    public void DeleteRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> Header = null)
    {
        StartCoroutine(IeDeleteRequest(Api + url, OnCallback, Header));
    }

    /// <summary>
    /// Delete请求（携程）
    /// </summary>
    /// <returns></returns>
    public IEnumerator IeDeleteRequest(string url, UnityAction<HttpData> OnCallback, Dictionary<string, string> Header)
    {
        UnityWebRequest webRequest = UnityWebRequest.Delete(url);
        if (Token != null)
        {
            webRequest.SetRequestHeader(TokenKey, Token);
        }
        //添加头部内容
        foreach (KeyValuePair<string, string> kvp in Header)
        {
            webRequest.SetRequestHeader(kvp.Key, kvp.Value);
        }
        yield return webRequest.SendWebRequest();
        if (webRequest.result == UnityWebRequest.Result.ProtocolError || webRequest.result == UnityWebRequest.Result.ConnectionError)
        {
            string text = webRequest.error;
            ErrorHit(webRequest.responseCode);
        }
        else
        {
            string text = webRequest.downloadHandler.text;
            HttpData vipData = HttpData.ToVIPData(text, this.account);
            if (OnCallback != null)
            {
                OnCallback(vipData);
            }
        }
    }

    /// <summary>
    /// 根据状态码提示错误
    /// </summary>
    /// <param name="responseCode"></param>
    private void ErrorHit(long responseCode)
    {
        string str = "";
        switch (responseCode)
        {
            case 0:
                {
                    str = "请求超时";
                    // VIPToast.Instance.Show("请求超时");
                }
                break;
            case 1001:
                {
                    str = "未登陆";
                    // VIPToast.Instance.Show("未登陆");
                }; break;
            default:
                {
                    str = "未知错误：" + responseCode;
                    // VIPToast.Instance.Show("未知错误：" + responseCode);
                }
                break;
        }
        Debug.LogError(str);
    }

}

