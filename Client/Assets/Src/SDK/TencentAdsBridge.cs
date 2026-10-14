using System.Collections.Generic;
using System.Runtime.InteropServices;
using Newtonsoft.Json;
using UnityEngine;

public static class TencentAdsBridge
{
#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
    [DllImport("__Internal")]
    private static extern void DN_SetOpenId(string openId);

    [DllImport("__Internal")]
    private static extern void DN_TrackEvent(string eventName, string propsJson);

    [DllImport("__Internal")]
    private static extern void DN_OnRegister();

    [DllImport("__Internal")]
    private static extern void DN_OnTutorialFinish();
#endif

    public static bool IsSupportedRuntime
    {
        get
        {
#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
            return true;
#else
            return false;
#endif
        }
    }

    public static void SetOpenId(string openId)
    {
        if (string.IsNullOrEmpty(openId))
        {
            return;
        }

#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
        try
        {
            DN_SetOpenId(openId);
        }
        catch (System.Exception)
        {
            Debug.LogError("[TencentAdsBridge] SetOpenId bridge failed.");
        }
#endif
    }

    public static void Track(string eventName, Dictionary<string, object> props = null)
    {
        if (string.IsNullOrEmpty(eventName))
        {
            return;
        }

        string propsJson = string.Empty;
        if (props != null && props.Count > 0)
        {
            try
            {
                propsJson = JsonConvert.SerializeObject(props);
            }
            catch (System.Exception)
            {
                Debug.LogError("[TencentAdsBridge] Serialize props failed; event rejected.");
                return;
            }
        }

#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
        try
        {
            DN_TrackEvent(eventName, propsJson ?? string.Empty);
        }
        catch (System.Exception)
        {
            Debug.LogError("[TencentAdsBridge] Track bridge failed.");
        }
#endif
    }

    public static void OnRegister()
    {
#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
        try
        {
            DN_OnRegister();
        }
        catch (System.Exception)
        {
            Debug.LogError("[TencentAdsBridge] OnRegister bridge failed.");
        }
#endif
    }

    public static void OnTutorialFinish()
    {
#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME
        try
        {
            DN_OnTutorialFinish();
        }
        catch (System.Exception)
        {
            Debug.LogError("[TencentAdsBridge] OnTutorialFinish bridge failed.");
        }
#endif
    }
}
