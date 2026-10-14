using CS;

namespace Game.Com.Network.Protocol
{
    /// <summary>
    /// 协议端点解析器接口
    /// 根据 CS.CMD 枚举值返回对应的 WebSocket 消息路由标识
    /// </summary>
    public interface IProtocolEndpointResolver
    {
        string GetEndpoint(CMD cmd);
    }
}
