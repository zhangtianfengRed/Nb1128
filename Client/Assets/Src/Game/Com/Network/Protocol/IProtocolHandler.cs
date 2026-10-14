namespace Game.Com.Network.Protocol
{
    /// <summary>
    /// 协议处理器接口
    /// 整合 CMD 映射、端点解析、请求包装、响应提取四个子接口
    /// </summary>
    public interface IProtocolHandler
    {
        IProtocolCmdMapper CmdMapper { get; }
        IProtocolEndpointResolver EndpointResolver { get; }
        IProtocolRequestWrapper RequestWrapper { get; }
        IProtocolResponseExtractor ResponseExtractor { get; }
    }
}
