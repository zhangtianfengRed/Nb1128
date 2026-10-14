using System;
using CS;
using Game.Com.Network.Protocol;
using UnityEngine;

namespace Game.Com.Network.Generated.Protocol
{
    /// <summary>
    /// 默认协议响应提取器（对应 client.proto MsgRsp oneof 字段）
    /// 成功判断：IError == 0（即 ERR_CODE.DbNone）
    /// </summary>
    public class DefaultProtocolResponseExtractor : IProtocolResponseExtractor
    {
        public TResponse ExtractResponse<TResponse>(MsgRsp msgRsp)
        {
            if (msgRsp == null)
            {
                Debug.LogError("[DefaultProtocolResponseExtractor] MsgRsp 为 null");
                return default;
            }

            if (msgRsp.IError != 0)
            {
                var errCode = (ERR_CODE)msgRsp.IError;
                Debug.LogError($"[DefaultProtocolResponseExtractor] 服务器错误: {errCode}({msgRsp.IError})");
                throw new Exception($"服务器返回错误: {errCode}");
            }

            var responseType = typeof(TResponse);

            if (responseType == typeof(MsgGameEnd))
                return (TResponse)(object)(msgRsp.StGameEnd ?? new MsgGameEnd());

            Debug.LogWarning($"[DefaultProtocolResponseExtractor] 不支持的响应类型: {responseType.Name}");
            return default;
        }
    }
}
