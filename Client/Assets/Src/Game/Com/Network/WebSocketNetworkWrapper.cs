using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CS;
using Game.Com.Network.Protocol;
using Game.Com.Network.Serialization;
using Google.Protobuf;
using UnityEngine;

namespace Game.Com.Network
{
    /// <summary>
    /// 基于 System.Net.WebSockets 的网络包装器
    /// 使用 WebSocket + Protobuf JSON 与服务器通信，消息格式基于 client.proto 定义
    /// </summary>
    public class WebSocketNetworkWrapper : INetworkWrapper
    {
        private ClientWebSocket _ws;
        private CancellationTokenSource _cts;
        private string _openId = string.Empty;
        private IProtocolHandler _protocolHandler;

        private readonly List<Action<MsgRsp>> _pushListeners = new List<Action<MsgRsp>>();

        // 待响应回调表：key = iCmd
        private readonly Dictionary<int, TaskCompletionSource<MsgRsp>> _pendingRequests
            = new Dictionary<int, TaskCompletionSource<MsgRsp>>();

        private readonly object _lock = new object();

        public bool IsConnected => _ws?.State == WebSocketState.Open;

        public IProtocolHandler ProtocolHandler
        {
            get => _protocolHandler;
            set => _protocolHandler = value;
        }

        public WebSocketNetworkWrapper(IProtocolHandler protocolHandler = null)
        {
            _protocolHandler = protocolHandler;
        }

        // ─── 连接 / 断开 ───────────────────────────────────

        public async Task ConnectAsync(string url)
        {
            if (IsConnected)
            {
                Debug.LogWarning("[WebSocketNetworkWrapper] 已连接，忽略重复 Connect");
                return;
            }

            _cts = new CancellationTokenSource();
            _ws  = new ClientWebSocket();

            try
            {
                await _ws.ConnectAsync(new Uri(url), _cts.Token);
                Debug.Log($"[WebSocketNetworkWrapper] 连接成功: {url}");
                _ = ReceiveLoopAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WebSocketNetworkWrapper] 连接失败: {ex.Message}");
                throw;
            }
        }

        public async Task DisconnectAsync()
        {
            if (_ws == null || _ws.State != WebSocketState.Open)
                return;

            try
            {
                _cts?.Cancel();
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "client disconnect", CancellationToken.None);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WebSocketNetworkWrapper] 断开连接时异常: {ex.Message}");
            }
        }

        // ─── 发送 ──────────────────────────────────────────

        public async Task<TResponse> SendAsync<TRequest, TResponse>(TRequest request)
            where TRequest  : IMessage
            where TResponse : class, IMessage<TResponse>, new()
        {
            if (!IsConnected)
                throw new InvalidOperationException("[WebSocketNetworkWrapper] WebSocket 未连接");

            var handler = _protocolHandler
                ?? throw new InvalidOperationException("[WebSocketNetworkWrapper] ProtocolHandler 未设置");

            var cmd    = handler.CmdMapper.GetCmdFromRequestType<TRequest>();
            var msgReq = handler.RequestWrapper.WrapRequest(request, _openId, cmd);

            var iCmd = msgReq.StMsgHead?.ICmd ?? (int)cmd;
            var tcs  = new TaskCompletionSource<MsgRsp>();
            lock (_lock)
            {
                _pendingRequests[iCmd] = tcs;
            }

            // 使用 Google.Protobuf JsonFormatter 序列化
            var json  = ProtoJson.Serialize(msgReq);
            var bytes = Encoding.UTF8.GetBytes(json);

            await _ws.SendAsync(new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text, true, _cts.Token);

            NetworkMessageLogger.LogSend(iCmd, json);

            Debug.Log($"[WebSocketNetworkWrapper] 发送 CMD={cmd}: {json}");

            // 等待服务器响应（超时 30s）
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            timeoutCts.Token.Register(() => tcs.TrySetException(
                new TimeoutException($"等待 CMD={cmd} 响应超时")));

            var msgRsp = await tcs.Task;
            return handler.ResponseExtractor.ExtractResponse<TResponse>(msgRsp);
        }

        public async Task<MsgRsp> SendRawAsync(MsgReq msgReq)
        {
            if (!IsConnected)
                throw new InvalidOperationException("[WebSocketNetworkWrapper] WebSocket 未连接");
            if (msgReq == null)
                throw new ArgumentNullException(nameof(msgReq));

            var iCmd = msgReq.StMsgHead?.ICmd ?? 0;
            if (iCmd == 0)
                throw new ArgumentException("[WebSocketNetworkWrapper] MsgReq.StMsgHead.ICmd 无效", nameof(msgReq));

            var tcs = new TaskCompletionSource<MsgRsp>();
            lock (_lock)
            {
                _pendingRequests[iCmd] = tcs;
            }

            var json  = ProtoJson.Serialize(msgReq);
            var bytes = Encoding.UTF8.GetBytes(json);

            await _ws.SendAsync(new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text, true, _cts.Token);

            NetworkMessageLogger.LogSend(iCmd, json);

            Debug.Log($"[WebSocketNetworkWrapper] SendRaw CMD={iCmd}: {json}");

            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            timeoutCts.Token.Register(() => tcs.TrySetException(
                new TimeoutException($"等待 CMD={iCmd} 响应超时")));

            return await tcs.Task;
        }

        // ─── 推送监听 ──────────────────────────────────────

        public void AddPushListener(Action<MsgRsp> listener)
        {
            if (listener != null && !_pushListeners.Contains(listener))
                _pushListeners.Add(listener);
        }

        public void RemovePushListener(Action<MsgRsp> listener)
        {
            _pushListeners.Remove(listener);
        }

        public void SetOpenId(string openId)
        {
            _openId = openId ?? string.Empty;
        }

        public void Cleanup()
        {
            _cts?.Cancel();
            _ws?.Dispose();
            _ws = null;
            _pushListeners.Clear();
            lock (_lock) { _pendingRequests.Clear(); }
        }

        // ─── 接收循环 ──────────────────────────────────────

        private async Task ReceiveLoopAsync()
        {
            var buffer = new byte[8192];

            while (_ws.State == WebSocketState.Open && !_cts.IsCancellationRequested)
            {
                try
                {
                    var sb = new StringBuilder();
                    WebSocketReceiveResult result;

                    do
                    {
                        result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            Debug.Log("[WebSocketNetworkWrapper] 服务器关闭连接");
                            return;
                        }
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);

                    HandleTextFrame(sb.ToString());
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[WebSocketNetworkWrapper] 接收异常: {ex.Message}");
                    break;
                }
            }
        }

        private void HandleTextFrame(string json)
        {
            Debug.Log($"[WebSocketNetworkWrapper] 收到: {json}");

            // 使用 Google.Protobuf JsonParser 反序列化
            if (!ProtoJson.TryDeserialize<MsgRsp>(json, out var msgRsp))
            {
                Debug.LogWarning("[WebSocketNetworkWrapper] 无法解析 MsgRsp");
                return;
            }

            var iCmd = msgRsp.StMsgHead?.ICmd ?? 0;

            TaskCompletionSource<MsgRsp> tcs;
            lock (_lock)
            {
                _pendingRequests.TryGetValue(iCmd, out tcs);
                if (tcs != null)
                    _pendingRequests.Remove(iCmd);
            }

            if (tcs != null)
            {
                NetworkMessageLogger.LogReceive(iCmd, msgRsp.IError, json);
                tcs.TrySetResult(msgRsp);
                return;
            }

            // 无待响应则分发为服务端推送
            NetworkMessageLogger.LogPush(iCmd, msgRsp.IError, json);
            foreach (var listener in _pushListeners)
            {
                try { listener(msgRsp); }
                catch (Exception ex)
                {
                    Debug.LogError($"[WebSocketNetworkWrapper] 推送监听器异常: {ex.Message}");
                }
            }
        }
    }
}
