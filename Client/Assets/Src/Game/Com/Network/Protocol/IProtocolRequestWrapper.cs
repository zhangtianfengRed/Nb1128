using CS;

namespace Game.Com.Network.Protocol
{
    /// <summary>
    /// 协议请求包装器接口
    /// 将具体请求类型包装成 CS.MsgReq（protobuf 生成类）统一消息格式
    /// </summary>
    public interface IProtocolRequestWrapper
    {
        MsgReq WrapRequest<TRequest>(TRequest request, string openId, CMD cmd);
    }
}
