using System;
using UnityEngine;

/// <summary>
/// 平台能力统一入口（尽量不依赖 UI 初始化）：
/// - 原生弹窗：用于启动阶段/资源加载失败等“Unity UI 可能尚未就绪”的场景
/// - 重启小游戏：微信/抖音容器环境支持；其它平台回退为退出应用
/// </summary>
public class PlatformMgr : BaseMgr<PlatformMgr>, IMgr
{
    private static bool s_dialogShowing;
    private static bool s_restarting;

    public override void Init() { }
    public override void InitData() { }

    /// <summary>
    /// 显示原生弹窗（尽量只显示一次；避免重复弹出）。
    /// onResult: true=确认，false=取消/关闭/失败
    /// </summary>
    public void ShowNativeDialogOnce(
        string title,
        string content,
        string confirmText,
        string cancelText,
        bool showCancel,
        Action<bool> onResult = null)
    {
        if (s_dialogShowing) return;
        s_dialogShowing = true;

        title = string.IsNullOrEmpty(title) ? "提示" : title;
        content = string.IsNullOrEmpty(content) ? "" : content;
        confirmText = string.IsNullOrEmpty(confirmText) ? "确定" : confirmText;
        cancelText = string.IsNullOrEmpty(cancelText) ? "取消" : cancelText;

#if UNITY_WEBGL && !UNITY_EDITOR
#if WECHAT_MINIGAME
        try
        {
            WeChatWASM.WX.ShowModal(new WeChatWASM.ShowModalOption()
            {
                title = title,
                content = content,
                showCancel = showCancel,
                confirmText = confirmText,
                cancelText = cancelText,
                success = res =>
                {
                    s_dialogShowing = false;
                    bool ok = false;
                    try { ok = res != null && res.confirm; } catch { ok = false; }
                    onResult?.Invoke(ok);
                },
                fail = _ =>
                {
                    s_dialogShowing = false;
                    onResult?.Invoke(false);
                },
                complete = _ => { },
            });
            return;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlatformMgr] WX.ShowModal exception: {e.Message}");
        }
#elif DOUYIN_MINIGAME
        try
        {
            // 抖音：优先使用原生 Toast（不依赖 Unity UI，且不会因 SDK 参数类型差异导致编译/运行失败）。
            // 对“必须重启”的场景，toast + 立即回调确认即可触发重启。
            string msg = string.IsNullOrEmpty(content) ? title : $"{title}\n{content}";
            TTSDK.TTUIManager.ShowToastLong(msg);
            s_dialogShowing = false;
            onResult?.Invoke(true);
            return;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlatformMgr] TT.ShowModal exception: {e.Message}");
        }
#endif
#endif

        // 兜底：非容器环境/调用失败时，至少打日志并回调
        Debug.LogError($"[PlatformMgr] NativeDialog fallback. title={title}, content={content}");
        s_dialogShowing = false;
        onResult?.Invoke(true);
    }

    /// <summary>
    /// 重启小游戏（容器环境）。无法重启时回退为退出应用。
    /// </summary>
    public void RestartMiniGame(string reason = null)
    {
        if (s_restarting) return;
        s_restarting = true;
        if (!string.IsNullOrEmpty(reason))
        {
            Debug.LogError($"[PlatformMgr] RestartMiniGame requested. reason={reason}");
        }

#if UNITY_WEBGL && !UNITY_EDITOR
#if WECHAT_MINIGAME
        try
        {
            WeChatWASM.WX.RestartMiniProgram(new WeChatWASM.RestartMiniProgramOption()
            {
                success = _ => { },
                fail = _ => { },
                complete = _ => { },
            });
            return;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlatformMgr] WX.RestartMiniProgram exception: {e.Message}");
        }
#elif DOUYIN_MINIGAME
        try
        {
            TTSDK.TT.RestartMiniProgramSync();
            return;
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlatformMgr] TT.RestartMiniProgramSync exception: {e.Message}");
        }
#endif
#endif

        // 兜底：非小游戏环境（或失败）直接退出
        try { Application.Quit(); } catch { }
    }

    /// <summary>
    /// Addressables 致命失败统一处理：弹原生弹窗要求重启。
    /// </summary>
    public void RequireRestartForAddressablesFailure(string detail)
    {
        string msg = "资源加载失败，请重启小游戏重试。\n\n" + (detail ?? "");
        ShowNativeDialogOnce(
            "资源错误",
            msg,
            "重启",
            "退出",
            showCancel: true,
            onResult: ok =>
            {
                if (ok) RestartMiniGame(detail);
                else
                {
                    // 抖音可以退出并带原生二次确认；其它平台走 Quit
#if UNITY_WEBGL && !UNITY_EDITOR && DOUYIN_MINIGAME
                    try
                    {
                        TTSDK.TT.ExitMiniProgram(true, _ => { });
                        return;
                    }
                    catch { }
#endif
                    try { Application.Quit(); } catch { }
                }
            });
    }

    /// <summary>
    /// 可恢复的资源加载失败提示。调用方已经回到了可再次操作的入口，不能在这里重启或退出小游戏。
    /// </summary>
    public void ShowAddressablesLoadRetryHint(string detail)
    {
        string msg = "战斗资源加载失败，已返回主界面，请检查网络后重试。";
        if (!string.IsNullOrEmpty(detail))
        {
            Debug.LogError($"[PlatformMgr] Recoverable addressables load failure. {detail}");
        }

        ShowNativeDialogOnce(
            "资源加载失败",
            msg,
            "知道了",
            null,
            showCancel: false,
            onResult: _ => { });
    }
}

