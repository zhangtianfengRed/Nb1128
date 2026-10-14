using CS;
using Game.Com.Network.Protocol;
using UnityEngine;

namespace Game.Com.Network.Generated.Protocol
{
    /// <summary>
    /// 默认协议请求包装器（对应 client.proto MsgReq oneof 字段）
    /// 字段名来自 protobuf 生成：StMsgReqLogIn / StMsgReqGetRank / StMsgReqGm
    /// </summary>
    public class DefaultProtocolRequestWrapper : IProtocolRequestWrapper
    {
        public MsgReq WrapRequest<TRequest>(TRequest request, string openId, CMD cmd)
        {
            if (request == null)
            {
                Debug.LogError("[DefaultProtocolRequestWrapper] 请求对象为 null");
                return null;
            }

            var msgReq = new MsgReq
            {
                StMsgHead = new MsgHead
                {
                    ICmd     = (int)cmd,
                    SzOpenId = openId ?? string.Empty,
                }
            };

            var t = typeof(TRequest);

            if (t == typeof(MsgReqLogin))
            {
                // proto 生成字段名为 StMsgReqLogIn（LogIn 大写 I）
                msgReq.StMsgReqLogIn = request as MsgReqLogin;
                return msgReq;
            }
            if (t == typeof(MsgReqGetRank))
            {
                msgReq.StMsgReqGetRank = request as MsgReqGetRank;
                return msgReq;
            }
            if (t == typeof(MsgReqGM))
            {
                msgReq.StMsgReqGm = request as MsgReqGM;
                return msgReq;
            }

            Debug.LogWarning($"[DefaultProtocolRequestWrapper] 不支持的请求类型: {t.Name}");
            return msgReq;
        }
    }
}
