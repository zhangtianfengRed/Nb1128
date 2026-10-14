using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// 友盟数据上报实现
/// 通过DllImport调用JS侧的友盟SDK
/// </summary>
public class UMeng : IDataReportSystem
{
#if !UNITY_EDITOR && (UNITY_WEBGL || DOUYIN_MINIGAME || WECHAT_MINIGAME || WEIXINMINIGAME)
    [DllImport("__Internal")]
    private static extern void UMA_Init(string _key, bool _debug);
    
    [DllImport("__Internal")]
    private static extern void UMA_TrackEvent(string _event, string _param, string _param2);
#endif

    private bool _isInitialized = false;

    public void Init(string appKey, bool debug = false)
    {
        if (string.IsNullOrEmpty(appKey))
        {
            Debug.LogWarning("[UMeng] 未配置友盟 AppKey");
            return;
        }

#if !UNITY_EDITOR && (UNITY_WEBGL || DOUYIN_MINIGAME || WECHAT_MINIGAME || WEIXINMINIGAME)
        try
        {
            UMA_Init(appKey, debug);
            _isInitialized = true;
            Debug.Log($"[UMeng] 初始化完成，AppKey: {appKey}, Debug: {debug}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[UMeng] 初始化失败: {e.Message}");
        }
#else
        _isInitialized = true;
        Debug.Log($"[UMeng] 当前平台不支持JS桥接（非WebGL/小游戏），跳过初始化（AppKey: {appKey}）");
#endif
    }

    public void TrackEvent(string eventName, string propsJson)
    {
        if (!_isInitialized)
        {
            Debug.LogWarning("[UMeng] 未初始化，无法上报事件");
            return;
        }

        if (string.IsNullOrEmpty(eventName))
        {
            Debug.LogWarning("[UMeng] 事件名称为空，无法上报");
            return;
        }

#if !UNITY_EDITOR && (UNITY_WEBGL || DOUYIN_MINIGAME || WECHAT_MINIGAME || WEIXINMINIGAME)
        try
        {
            UMA_TrackEvent(eventName, propsJson ?? string.Empty, string.Empty);
            Debug.Log($"[UMeng] 上报事件: {eventName}, 参数: {propsJson}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[UMeng] 上报事件失败: {e.Message}");
        }
#else
        Debug.Log($"[UMeng] Editor模式，事件: {eventName}, 参数: {propsJson}");
#endif
    }
}
