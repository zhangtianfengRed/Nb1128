using CS;
using Game.Com.Network.Protocol;

namespace Game.Com.Network.Generated.Protocol
{
    /// <summary>
    /// 默认协议 CMD 映射器（对应 client.proto 的 CMD 枚举 / protobuf 生成）
    /// protobuf 枚举值：LobbyLogin / LobbyGetRank / LobbyGm / GameEnd
    /// </summary>
    public class DefaultProtocolCmdMapper : IProtocolCmdMapper
    {
        public CMD GetCmdFromRequestType<TRequest>()
        {
            var t = typeof(TRequest);

            if (t == typeof(MsgReqLogin))
                return CMD.LobbyLogin;

            if (t == typeof(MsgReqGetRank))
                return CMD.LobbyGetRank;

            if (t == typeof(MsgReqGM))
                return CMD.LobbyGm;

            // MsgReqConstruct 在 MsgReq oneof 中未定义 CMD，返回无效值
            return CMD.Invalid;
        }
    }
}
