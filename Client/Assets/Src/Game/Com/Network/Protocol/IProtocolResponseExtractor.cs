using CS;

namespace Game.Com.Network.Protocol
{
    /// <summary>
    /// 协议响应提取器接口
    /// 从 CS.MsgRsp（protobuf 生成类）中提取具体响应类型
    /// </summary>
    public interface IProtocolResponseExtractor
    {
        TResponse ExtractResponse<TResponse>(MsgRsp msgRsp);
    }
}
