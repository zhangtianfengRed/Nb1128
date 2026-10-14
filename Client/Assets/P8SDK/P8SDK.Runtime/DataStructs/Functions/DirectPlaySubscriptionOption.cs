namespace P8SDKTT
{
    public struct DirectPlaySubscriptionOption
    {
        /// <summary>
        /// 1 离线收益场景
        /// 2 体力恢复场景
        /// 3 重要事件掉落 
        /// </summary>
        public string scene;

        /// <summary>
        /// 文案id 运营提供
        /// </summary>
        public string[] contentIDs;
    }
}