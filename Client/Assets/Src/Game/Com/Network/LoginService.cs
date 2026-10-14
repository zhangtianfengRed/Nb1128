using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CS;
using Game.Com.Network.Serialization;
using UnityEngine;

#if DOUYIN_MINIGAME
using TTSDK;
#endif
#if UNITY_WEBGL && WECHAT_MINIGAME
using WeChatWASM;
#endif

namespace Game.Com.Network
{
    /// <summary>
    /// 微信统计身份通过独立 HTTPS 云函数获取；原有可选联机登录协议保持独立。
    /// </summary>
    public sealed class LoginService
    {
        private static LoginService _instance;
        public static LoginService Instance => _instance ??= new LoginService();
        private static string _lastOpenId = string.Empty;
        private static bool _tencentOpenIdFetchInFlight;

#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME && !DOUYIN_MINIGAME
        [DllImport("__Internal")]
        private static extern int DN_BeginOpenIdLogin(string url, string requestJson, string expectedAppId);
        [DllImport("__Internal")]
        private static extern string DN_PollOpenIdLogin();
        [DllImport("__Internal")]
        private static extern void DN_CancelOpenIdLogin();
#endif

        /// <summary>
        /// 为 true 时跳过 WebSocket 连接与 <see cref="CMD.LobbyLogin"/>（含平台取 code），主流程照常往下走。
        /// 恢复联机前请改回 false。
        /// </summary>
        public static bool SkipNetworkLogin = true;

        /// <summary>在 <see cref="Main"/> 初始化流程中串行执行：连接 → 登录 → 再继续进主界面</summary>
        public IEnumerator LoginCoroutine()
        {
            if (SkipNetworkLogin)
            {
                Debug.Log("[LoginService] SkipNetworkLogin：已跳过连接与 LobbyLogin");
                yield break;
            }

            var task = LoginAsync();
            while (!task.IsCompleted)
                yield return null;

            if (task.IsFaulted)
                Debug.LogError($"[LoginService] 登录流程异常: {task.Exception?.GetBaseException()?.Message}");
        }

        public IEnumerator FetchWeChatOpenIdForTencentAdsCoroutine()
        {
#if UNITY_EDITOR
            yield break;
#elif UNITY_WEBGL && WECHAT_MINIGAME && !DOUYIN_MINIGAME
            if (!string.IsNullOrEmpty(_lastOpenId))
            {
                global::TencentAdsMgr.Instance.OnOpenIdReady(_lastOpenId);
                yield break;
            }

            if (_tencentOpenIdFetchInFlight)
            {
                yield break;
            }

            _tencentOpenIdFetchInFlight = true;
            try
            {
                // Isolated HTTPS identity exchange; never touch gameplay sockets.
                for (int attempt = 0; attempt < 2 && string.IsNullOrEmpty(_lastOpenId); attempt++)
                {
                    yield return FetchNativeWeChatOpenId();
                    if (string.IsNullOrEmpty(_lastOpenId) && attempt == 0)
                        yield return new WaitForSecondsRealtime(2f);
                }
                if (string.IsNullOrEmpty(_lastOpenId))
                    Debug.LogWarning("[DataNexusIdentity] unavailable after 2 attempts; verify HTTPS request domain and SCF AppID configuration.");
            }
            finally
            {
                try { DN_CancelOpenIdLogin(); }
                catch { Debug.LogWarning("[DataNexusIdentity] HTTPS bridge cleanup unavailable."); }
                finally { _tencentOpenIdFetchInFlight = false; }
            }

#else
            yield break;
#endif
        }

#if !UNITY_EDITOR && UNITY_WEBGL && WECHAT_MINIGAME && !DOUYIN_MINIGAME
        private IEnumerator FetchNativeWeChatOpenId()
        {
            string appId = global::AdBuildRuntimeConfig.GetWeChatAppId();
            if (!IsSupportedIdentityApp(appId) || !IsValidIdentityEndpoint(WeChatIdentityEndpoint))
            {
                Debug.LogWarning("[DataNexusIdentity] HTTPS endpoint or product configuration unavailable.");
                yield break;
            }
            Task<string> loginTask = null;
            try { loginTask = GetWechatCodeAsync(); }
            catch { Debug.LogWarning("[DataNexusIdentity] wx.login invocation failed."); }
            if (loginTask == null) yield break;

            float deadline = Time.realtimeSinceStartup + 10f;
            while (!loginTask.IsCompleted && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!loginTask.IsCompleted || loginTask.IsCanceled || loginTask.IsFaulted || string.IsNullOrEmpty(loginTask.Result))
            {
                // Observe a possible late task fault without exposing credentials.
                _ = loginTask.ContinueWith(t => { var observed = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                Debug.LogWarning("[DataNexusIdentity] wx.login failed or timed out.");
                yield break;
            }

            var request = new IdentityRequest { appId = appId, code = loginTask.Result };
            int started = -1;
            try { started = DN_BeginOpenIdLogin(WeChatIdentityEndpoint, JsonUtility.ToJson(request), appId); }
            catch { Debug.LogWarning("[DataNexusIdentity] native HTTPS bridge unavailable."); }
            if (started != 0) yield break;

            deadline = Time.realtimeSinceStartup + 17f;
            try
            {
                while (Time.realtimeSinceStartup < deadline)
                {
                    string response = null;
                    try { response = DN_PollOpenIdLogin(); }
                    catch { response = "bridge_error"; }
                    if (!string.IsNullOrEmpty(response))
                    {
                        if (TryReadTencentOpenIdResponse(response, appId, out string openId))
                            HandleOpenIdReceived(openId);
                        else
                            Debug.LogWarning("[DataNexusIdentity] HTTPS login failed or returned no valid identity.");
                        yield break;
                    }
                    yield return null;
                }
                Debug.LogWarning("[DataNexusIdentity] HTTPS login timed out.");
            }
            finally
            {
                try { DN_CancelOpenIdLogin(); }
                catch { Debug.LogWarning("[DataNexusIdentity] HTTPS bridge cleanup unavailable."); }
            }
        }
#endif

        // Existing SCF numberbattle-wechat-login, verified direct HTTPS endpoint (2026-09-10).
        public const string WeChatIdentityEndpoint = "https://1476155335-hui9z7rz0x.ap-guangzhou.tencentscf.com";

        public static bool IsSupportedIdentityApp(string appId) =>
            appId == "wx5cefe41aeab223dc" || appId == "wx4d6062397df765c0" ||
            appId == "wx1e40d5c4672b1012" || appId == "wxa0fa3d9adafd5eea" ||
            appId == "wx875db20ecac366b9" || appId == "wx4acbd76678156d21" ||
            appId == "wx2ae6ef6b52a007d8" || appId == "wx879a5d90c8a4c94b" || appId == "wx7386ffedabfcb4d0" ||
            appId == "wx56ffd5735d49973a" || appId == "wx6fa25d2079a71097";

        public static bool IsValidIdentityEndpoint(string endpoint) =>
            Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
            uri.IsDefaultPort && uri.HostNameType == UriHostNameType.Dns &&
            !uri.IsLoopback && string.IsNullOrEmpty(uri.UserInfo) &&
            string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

        [Serializable] private sealed class IdentityRequest { public string appId; public string code; }
        [Serializable] private sealed class IdentityResponse { public bool success; public string appid; public string openid; }

        public static bool TryReadTencentOpenIdResponse(string json, string expectedAppId, out string openId)
        {
            openId = string.Empty;
            if (!IsSupportedIdentityApp(expectedAppId) || string.IsNullOrEmpty(json) || json.Length > 4096) return false;
            try
            {
                var response = JsonUtility.FromJson<IdentityResponse>(json);
                if (response == null || !response.success || response.appid != expectedAppId ||
                    string.IsNullOrWhiteSpace(response.openid) || response.openid.Length > 128 ||
                    !System.Text.RegularExpressions.Regex.IsMatch(response.openid, @"\A[A-Za-z0-9_-]{1,128}\z")) return false;
                openId = response.openid;
                return true;
            }
            catch { return false; }
        }

        private static async Task LoginAsync()
        {
            await LoginAndGetOpenIdAsync(disconnectAfter: false);
        }

        private static async Task<string> LoginAndGetOpenIdAsync(bool disconnectAfter)
        {
            try
            {
                if (!NetworkMgr.Instance.IsConnected)
                {
                    await NetworkMgr.Instance.ConnectAsync(NetworkConst.ServerUrl);
                }

                var code = await GetPlatformLoginCodeAsync();
                if (string.IsNullOrEmpty(code))
                    Debug.LogWarning("[LoginService] 未取得平台 code，仍将尝试发送登录请求（服务端可能拒绝）");

                var sysType = GetPlatformSysType();
                var msgReq = new MsgReq
                {
                    StMsgHead = new MsgHead
                    {
                        ICmd = (int)CMD.LobbyLogin,
                        SzCode = code ?? string.Empty,
                        SzOpenId = string.Empty
                    },
                    StMsgReqLogIn = new MsgReqLogin { SzSysType = sysType }
                };

                var rsp = await NetworkMgr.Instance.SendRawAsync(msgReq);
                if (rsp == null)
                {
                    Debug.LogError("[LoginService] 登录响应为空");
                    return string.Empty;
                }

                if (rsp.IError != 0)
                    Debug.LogWarning($"[LoginService] 登录响应 iError={rsp.IError}");

                var openId = rsp.StMsgHead?.SzOpenId;
                if (!string.IsNullOrEmpty(openId))
                {
                    HandleOpenIdReceived(openId);
                    return openId;
                }

                Debug.LogWarning("[LoginService] 回包未携带 StMsgHead.szOpenId");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[LoginService] {ex.Message}");
                return string.Empty;
            }
            finally
            {
                if (disconnectAfter)
                {
                    try
                    {
                        await NetworkMgr.Instance.DisconnectAsync();
                    }
                    catch (Exception disconnectEx)
                    {
                        Debug.LogWarning($"[LoginService] 断开短连失败: {disconnectEx.Message}");
                    }
                }
            }
        }

        private static void HandleOpenIdReceived(string openId)
        {
            if (string.IsNullOrEmpty(openId))
            {
                return;
            }

            _lastOpenId = openId;
            NetworkMgr.Instance.SetOpenId(openId);
            Debug.Log("[LoginService] 已 SetOpenId");
            DataReportMgr.Instance.SetCurrentPlayerId(openId);
            global::TencentAdsMgr.Instance.OnOpenIdReady(openId);
        }

        /// <summary>与协议约定：Editor=0，微信=1，抖音=2</summary>
        public static int GetPlatformSysType()
        {
#if UNITY_EDITOR
#if DOUYIN_MINIGAME
            return NetworkConst.PlatformDouyin;
#elif UNITY_WEBGL && WECHAT_MINIGAME
            return NetworkConst.PlatformWechat;
#else
            return NetworkConst.PlatformEditor;
#endif
#elif DOUYIN_MINIGAME
            return NetworkConst.PlatformDouyin;
#elif UNITY_WEBGL && WECHAT_MINIGAME
            return NetworkConst.PlatformWechat;
#else
            return NetworkConst.PlatformEditor;
#endif
        }

        private static Task<string> GetPlatformLoginCodeAsync()
        {
#if UNITY_EDITOR
            var editorCode = UnityEngine.SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(editorCode))
                editorCode = "editor-" + Guid.NewGuid().ToString("N");
#if UNITY_STANDALONE
            editorCode = "Debug" + editorCode;
#endif
            Debug.Log("[LoginService] Unity Editor：使用本地兜底 code");
            return Task.FromResult(editorCode);
#elif DOUYIN_MINIGAME
            return GetDouyinCodeAsync();
#elif UNITY_WEBGL && WECHAT_MINIGAME
            return GetWechatCodeAsync();
#else
            var fallback = UnityEngine.SystemInfo.deviceUniqueIdentifier;
            if (string.IsNullOrEmpty(fallback))
                fallback = "standalone-" + Guid.NewGuid().ToString("N");
#if UNITY_STANDALONE
            fallback = "Debug" + fallback;
#endif
            Debug.Log("[LoginService] 非小游戏 WebGL 构建，使用设备标识作为兜底 code");
            return Task.FromResult(fallback);
#endif
        }

#if UNITY_WEBGL && WECHAT_MINIGAME
        private static Task<string> GetWechatCodeAsync()
        {
            var tcs = new TaskCompletionSource<string>();
            WX.Login(new LoginOption
            {
                success = res => tcs.TrySetResult(res?.code ?? string.Empty),
                fail    = err => tcs.TrySetException(new Exception(err?.errMsg ?? "WX.Login fail"))
            });
            return tcs.Task;
        }
#endif

#if DOUYIN_MINIGAME
        private static Task<string> GetDouyinCodeAsync()
        {
            var tcs = new TaskCompletionSource<string>();
            TT.Login(
                (code, anonymousCode, isLogin) =>
                {
                    var c = !string.IsNullOrEmpty(code) ? code : anonymousCode;
                    tcs.TrySetResult(c ?? string.Empty);
                },
                errMsg => tcs.TrySetException(new Exception(errMsg ?? "TT.Login fail")),
                forceLogin: true);
            return tcs.Task;
        }
#endif
    }
}
