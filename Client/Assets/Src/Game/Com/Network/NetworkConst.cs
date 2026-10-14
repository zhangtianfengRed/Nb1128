namespace Game.Com.Network
{
    /// <summary>
    /// WebSocket 网关与平台类型（与 MsgReqLogin.szSysType 一致：Editor=0，微信=1，抖音=2）
    /// </summary>
    public static class NetworkConst
    {
        public const string ServerUrl = "wss://request.puffergame.cn";

        public const int PlatformEditor = 0;
        public const int PlatformWechat = 1;
        public const int PlatformDouyin = 2;
    }
}
