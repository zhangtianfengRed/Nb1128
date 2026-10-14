using System;

namespace P8SDKTT
{
    public struct RewardedAdLogOption
    {

        /// <summary>
        /// 服务器id
        /// </summary>
        public string sid;

        /// <summary>
        /// 角色id
        /// </summary>
        public string roleid;

        /// <summary>
        /// 角色名
        /// </summary>
        public string rolename;

        /// <summary>
        /// 用户等级
        /// </summary>
        public string level;

        /// <summary>
        /// 广告位创建的名称 在微信后台申请的广告位的名称
        /// </summary>
        public string ad_slot;

        /// <summary>
        /// 广告位id
        /// </summary>
        public string ad_unit_id;

        /// <summary>
        /// 'BannerAd' 横幅 'RewardedVideoAd' 激励视频 'InterstitialAd' 插屏广告 'CustomAd' 模板广告
        /// </summary>
        public string type;

        /// <summary>
        /// 点击传入 0 观看成功传入 1 banner广告点击就算成功
        /// </summary>
        public string status;

        /// <summary>
        /// 广告展示位置 选填
        /// </summary>
        public string ad_positon;

        public Action success;
        public Action<GeneralCallbackData> fail;
    }
}