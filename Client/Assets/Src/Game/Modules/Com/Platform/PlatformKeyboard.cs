using System;
using UnityEngine;

/// <summary>
/// 小游戏平台键盘封装：
/// - 抖音：TTSDK.TT.ShowKeyboard
/// - 微信：预留（若工程集成了 WX SDK，可在 WECHAT_MINIGAME 分支补齐）
///
/// 设计目标：业务（GM 等）不要直接依赖平台 SDK。
/// </summary>
public static class PlatformKeyboard
{
    public static bool IsSupported
    {
        get
        {
#if DOUYIN_MINIGAME
            return true;
#elif WECHAT_MINIGAME
            // 需要微信 SDK 时再补齐；目前只做编译期占位
            return false;
#elif UNITY_WEBGL && !UNITY_EDITOR
            // WebGL 手机浏览器：Unity 的 InputField/TMP_InputField 很多机型无法稳定拉起系统键盘，使用 JS prompt 兜底
            return Application.isMobilePlatform;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// 尝试拉起平台键盘。
    /// </summary>
    public static bool TryShow(
        string defaultValue,
        Action<string> onInput,
        Action<string> onConfirm,
        Action<string> onComplete,
        out string error)
    {
        error = null;

#if DOUYIN_MINIGAME
        return DouyinKeyboardBridge.TryShow(defaultValue, onInput, onConfirm, onComplete, out error);
#elif WECHAT_MINIGAME
        error = "WeChat 平台键盘未接入（需要 WX SDK 封装）";
        return false;
#elif UNITY_WEBGL && !UNITY_EDITOR
        return WebGLPromptBridge.TryShow(defaultValue, onInput, onConfirm, onComplete, out error);
#else
        error = "非小游戏平台";
        return false;
#endif
    }

#if DOUYIN_MINIGAME
    /// <summary>
    /// 抖音键盘桥接（TTSDK）。
    /// </summary>
    private static class DouyinKeyboardBridge
    {
        private static Action<string> s_onInput;
        private static Action<string> s_onConfirm;
        private static Action<string> s_onComplete;

        private static bool s_hooked;
        public static string LastError { get; private set; }

        public static bool TryShow(
            string defaultValue,
            Action<string> onInput,
            Action<string> onConfirm,
            Action<string> onComplete,
            out string error)
        {
            error = null;
            LastError = null;

            try
            {
                // 非抖音容器环境不拉起
                if (DouyinSDKMgr.Instance == null || !DouyinSDKMgr.Instance.IsInContainerEnv())
                {
                    error = "非抖音容器环境（TT.InContainerEnv=false）";
                    return false;
                }

                s_onInput = onInput;
                s_onConfirm = onConfirm;
                s_onComplete = onComplete;

                HookKeyboardEventsOnce();

                var options = new TTSDK.TTKeyboard.ShowKeyboardOptions();
                TrySetOptionsValue(options, "defaultValue", defaultValue ?? "");
                TrySetOptionsValue(options, "maxLength", 200);
                // confirmType/placeholder 等字段因 TTSDK 版本差异可能不同，尽量不强依赖

                TTSDK.TT.ShowKeyboard(
                    options,
                    () => { },
                    (errMsg) =>
                    {
                        // 注意：这是异步回调，不能写 out 参数（会触发 CS1628）。
                        LastError = errMsg;
                        Debug.LogWarning("[PlatformKeyboard] TT.ShowKeyboard failed: " + errMsg);
                    }
                );

                // onError 是异步回调：TryShow 只表示“已发起调用”
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                LastError = e.Message;
                return false;
            }
        }

        private static void HookKeyboardEventsOnce()
        {
            if (s_hooked) return;
            s_hooked = true;

            try
            {
                // 直接订阅 TTSDK 的公开事件（TTAPIUpdate.cs 也表明旧 onKeyboardInputEvent 已迁移到 OnKeyboardInput）
                TTSDK.TT.OnKeyboardInput += OnKeyboardInput;
                TTSDK.TT.OnKeyboardConfirm += OnKeyboardConfirm;
                TTSDK.TT.OnKeyboardComplete += OnKeyboardComplete;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PlatformKeyboard] HookKeyboardEventsOnce 失败: " + e.Message);
            }
        }

        private static void OnKeyboardInput(string value)
        {
            try { s_onInput?.Invoke(value); } catch { }
        }

        private static void OnKeyboardConfirm(string value)
        {
            try { s_onConfirm?.Invoke(value); } catch { }
        }

        private static void OnKeyboardComplete(string value)
        {
            try { s_onComplete?.Invoke(value); } catch { }
        }

        private static void TrySetOptionsValue(object options, string name, object value)
        {
            if (options == null || string.IsNullOrEmpty(name)) return;
            try
            {
                var t = options.GetType();
                var p = t.GetProperty(name);
                if (p != null && p.CanWrite)
                {
                    p.SetValue(options, value);
                    return;
                }
                var f = t.GetField(name);
                if (f != null)
                {
                    f.SetValue(options, value);
                }
            }
            catch { }
        }
    }
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
    /// <summary>
    /// WebGL 手机浏览器键盘桥接：通过 JS prompt 拉起系统键盘。
    /// </summary>
    private static class WebGLPromptBridge
    {
        private const string ReceiverGoName = "__PlatformKeyboardReceiver";

        private static Action<string> s_onInput;
        private static Action<string> s_onConfirm;
        private static Action<string> s_onComplete;

        private static WebGLPromptReceiver s_receiver;

        public static bool TryShow(
            string defaultValue,
            Action<string> onInput,
            Action<string> onConfirm,
            Action<string> onComplete,
            out string error)
        {
            error = null;

            if (!Application.isMobilePlatform)
            {
                error = "非移动端 WebGL";
                return false;
            }

            try
            {
                EnsureReceiver();

                s_onInput = onInput;
                s_onConfirm = onConfirm;
                s_onComplete = onComplete;

                // prompt 只会一次性返回最终字符串，因此这里按“Confirm/Complete”语义回调
                NBKeyboardPrompt_Show(ReceiverGoName, nameof(WebGLPromptReceiver.OnPromptResult), "GM Command", defaultValue ?? "");
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        private static void EnsureReceiver()
        {
            if (s_receiver != null) return;
            var go = GameObject.Find(ReceiverGoName);
            if (go == null)
            {
                go = new GameObject(ReceiverGoName);
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
            s_receiver = go.GetComponent<WebGLPromptReceiver>();
            if (s_receiver == null) s_receiver = go.AddComponent<WebGLPromptReceiver>();
            s_receiver.BindCallbacks(
                v => { try { s_onInput?.Invoke(v); } catch { } },
                v => { try { s_onConfirm?.Invoke(v); } catch { } },
                v => { try { s_onComplete?.Invoke(v); } catch { } }
            );
        }

        [System.Runtime.InteropServices.DllImport("__Internal")]
        private static extern void NBKeyboardPrompt_Show(string gameObjectName, string callbackMethod, string title, string defaultValue);

        private class WebGLPromptReceiver : MonoBehaviour
        {
            private Action<string> onInput;
            private Action<string> onConfirm;
            private Action<string> onComplete;

            public void BindCallbacks(Action<string> onInput, Action<string> onConfirm, Action<string> onComplete)
            {
                this.onInput = onInput;
                this.onConfirm = onConfirm;
                this.onComplete = onComplete;
            }

            // 给 JS 的 SendMessage 调用
            public void OnPromptResult(string value)
            {
                try { onInput?.Invoke(value); } catch { }
                try { onConfirm?.Invoke(value); } catch { }
                try { onComplete?.Invoke(value); } catch { }
            }
        }
    }
#endif
}

