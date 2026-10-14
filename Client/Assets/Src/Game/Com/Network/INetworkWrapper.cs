using System;
using System.Threading.Tasks;
using CS;
using Google.Protobuf;

namespace Game.Com.Network
{
    /// <summary>
    /// 网络包装器接口
    /// 抽象底层传输协议，当前由 WebSocketNetworkWrapper 实现
    /// </summary>
    public interface INetworkWrapper
    {
        bool IsConnected { get; }

        /// <summary>初始化并连接到指定 URL</summary>
        Task ConnectAsync(string url);

        /// <summary>断开连接</summary>
        Task DisconnectAsync();

        /// <summary>
        /// 发送请求并等待对应响应（request-response 模式）
        /// TRequest 须为 protobuf IMessage；TResponse 须为 protobuf IMessage&lt;TResponse&gt;
        /// </summary>
        Task<TResponse> SendAsync<TRequest, TResponse>(TRequest request)
            where TRequest  : IMessage
            where TResponse : class, IMessage<TResponse>, new();

        /// <summary>
        /// 发送已完整组装的 <see cref="MsgReq"/>（如登录时在 Head 中自行填写 SzCode），并等待同 <c>iCmd</c> 的 <see cref="MsgRsp"/>
        /// </summary>
        Task<MsgRsp> SendRawAsync(MsgReq msgReq);

        /// <summary>注册服务端推送消息监听（服务端主动推送 MsgRsp 时触发）</summary>
        void AddPushListener(Action<MsgRsp> listener);
        void RemovePushListener(Action<MsgRsp> listener);

        /// <summary>设置已登录 OpenId，后续请求自动携带</summary>
        void SetOpenId(string openId);

        void Cleanup();
    }
}
