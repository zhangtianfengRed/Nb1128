using System;
using System.Threading.Tasks;
using CS;
using Game.Com.Network.Protocol;
using Google.Protobuf;
using UnityEngine;

namespace Game.Com.Network
{
    /// <summary>
    /// WebSocket 网络管理器（单例）
    /// 负责连接生命周期管理、心跳、重连，以及对外提供收发接口
    /// 使用示例：
    ///   await NetworkMgr.Instance.ConnectAsync("ws://127.0.0.1:8080/ws");
    ///   var rsp = await NetworkMgr.Instance.SendAsync&lt;MsgReqLogin, MsgRspLogin&gt;(req);
    /// </summary>
    public class NetworkMgr
    {
        private static NetworkMgr _instance;
        public static NetworkMgr Instance => _instance ??= new NetworkMgr();

        private INetworkWrapper _wrapper;

        // 当前服务器地址
        public string ServerUrl { get; private set; }

        // 是否已连接
        public bool IsConnected => _wrapper?.IsConnected ?? false;

        // 服务端推送事件（外部订阅）
        public event Action<MsgRsp> OnPushMessage;

        private NetworkMgr() { }

        // ─── 初始化 ────────────────────────────────────────

        /// <summary>
        /// 初始化网络管理器，设置协议处理器
        /// 如不传入则使用 DefaultProtocolHandler
        /// </summary>
        public void Initialize(IProtocolHandler protocolHandler = null)
        {
            var handler = protocolHandler ?? new Game.Com.Network.Generated.Protocol.DefaultProtocolHandler();
            var wsWrapper = new WebSocketNetworkWrapper(handler);
            wsWrapper.AddPushListener(OnRawPushMessage);
            _wrapper = wsWrapper;
            Debug.Log("[NetworkMgr] 初始化完成");
        }

        // ─── 连接 / 断开 ───────────────────────────────────

        public async Task ConnectAsync(string url, int maxRetries = 3)
        {
            ServerUrl = url;
            int delay = 1000;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    EnsureInitialized();
                    await _wrapper.ConnectAsync(url);
                    Debug.Log($"[NetworkMgr] 连接成功（第{attempt}次）: {url}");
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[NetworkMgr] 连接失败（第{attempt}/{maxRetries}次）: {ex.Message}");
                    if (attempt < maxRetries)
                    {
                        await Task.Delay(delay);
                        delay *= 2;
                    }
                }
            }

            throw new Exception($"[NetworkMgr] 连接失败，已重试 {maxRetries} 次: {url}");
        }

        public async Task DisconnectAsync()
        {
            if (_wrapper != null)
                await _wrapper.DisconnectAsync();
        }

        // ─── 收发 ──────────────────────────────────────────

        /// <summary>
        /// 发送请求并等待对应响应
        /// TRequest / TResponse 均须为 protobuf 生成类
        /// </summary>
        public Task<TResponse> SendAsync<TRequest, TResponse>(TRequest request)
            where TRequest  : IMessage
            where TResponse : class, IMessage<TResponse>, new()
        {
            EnsureInitialized();
            return _wrapper.SendAsync<TRequest, TResponse>(request);
        }

        /// <summary>
        /// 发送已组装的 <see cref="MsgReq"/>（如登录包），返回原始 <see cref="MsgRsp"/>（不经过 ResponseExtractor）
        /// </summary>
        public Task<MsgRsp> SendRawAsync(MsgReq msgReq)
        {
            EnsureInitialized();
            return _wrapper.SendRawAsync(msgReq);
        }

        /// <summary>
        /// 设置登录 OpenId
        /// </summary>
        public void SetOpenId(string openId)
        {
            EnsureInitialized();
            _wrapper.SetOpenId(openId);
        }

        // ─── 清理 ──────────────────────────────────────────

        public void Cleanup()
        {
            if (_wrapper != null)
            {
                _wrapper.RemovePushListener(OnRawPushMessage);
                _wrapper.Cleanup();
            }
            _wrapper = null;
        }

        // ─── 内部 ──────────────────────────────────────────

        private void EnsureInitialized()
        {
            if (_wrapper == null)
                Initialize();
        }

        private void OnRawPushMessage(MsgRsp msgRsp)
        {
            OnPushMessage?.Invoke(msgRsp);
        }
    }
}
