using Game.Com.Network.Protocol;

namespace Game.Com.Network.Generated.Protocol
{
    /// <summary>
    /// 默认协议处理器（自动生成）
    /// 整合 CMD 映射、端点解析、请求包装、响应提取
    /// </summary>
    [System.Serializable]
    public class DefaultProtocolHandler : IProtocolHandler
    {
        private IProtocolCmdMapper        _cmdMapper        = new DefaultProtocolCmdMapper();
        private IProtocolEndpointResolver _endpointResolver = new DefaultProtocolEndpointResolver();
        private IProtocolRequestWrapper   _requestWrapper   = new DefaultProtocolRequestWrapper();
        private IProtocolResponseExtractor _responseExtractor = new DefaultProtocolResponseExtractor();

        public IProtocolCmdMapper         CmdMapper         => _cmdMapper        ??= new DefaultProtocolCmdMapper();
        public IProtocolEndpointResolver  EndpointResolver  => _endpointResolver ??= new DefaultProtocolEndpointResolver();
        public IProtocolRequestWrapper    RequestWrapper    => _requestWrapper   ??= new DefaultProtocolRequestWrapper();
        public IProtocolResponseExtractor ResponseExtractor => _responseExtractor ??= new DefaultProtocolResponseExtractor();
    }
}
