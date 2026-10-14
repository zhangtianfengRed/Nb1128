using CS;

namespace Game.Com.Network.Protocol
{
    /// <summary>
    /// 协议CMD映射器接口
    /// 根据请求类型映射到对应的 CS.CMD 枚举值
    /// </summary>
    public interface IProtocolCmdMapper
    {
        CMD GetCmdFromRequestType<TRequest>();
    }
}
