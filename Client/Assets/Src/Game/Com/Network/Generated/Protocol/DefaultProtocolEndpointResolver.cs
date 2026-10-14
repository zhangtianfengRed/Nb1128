using CS;
using Game.Com.Network.Protocol;

namespace Game.Com.Network.Generated.Protocol
{
    /// <summary>
    /// 默认协议端点解析器（client.proto 当前所有请求统一路由到 /message）
    /// </summary>
    public class DefaultProtocolEndpointResolver : IProtocolEndpointResolver
    {
        public string GetEndpoint(CMD cmd) => "/message";
    }
}
