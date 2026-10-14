using UnityEngine.Scripting;

namespace P8SDKTT
{
    [Preserve]
    public class LoginFailCallbackResult
    {
        [Preserve]
        public class Data
        {
            public string errorcode;
            public string msg;
        }

        /// <summary>
        /// 1   表示拿微信获取的jscode请求微信服务器异常
        /// -1  调用微信原生的登录(wx.login) 接口调用失败，这里一定要重启游戏
        /// 999 调用微信原生的登录成功，但不存在code
        /// </summary>
        public string result;

        public string msg;
        public Data data;
    }
}