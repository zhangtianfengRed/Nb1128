using System;

namespace P8SDKTT
{
    public struct RewardedAdShowOption
    {
        /// <summary>
        /// 广告展示位置选填
        /// </summary>
        public string adPosition;
        
        /// <summary>
        /// 激励广告视频观看完毕回调
        /// </summary>
        public Action success;

        /// <summary>
        /// 激励广告视频没看完回调
        /// </summary>
        public Action close;
        
        /// <summary>
        /// 激励广告视频失败回调
        /// </summary>
        public Action<GeneralCallbackData> fail;
    }
}