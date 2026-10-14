namespace P8SDKTT
{
    public struct RewardedAdOption
    {
        /// <summary>
        /// 激励广告id
        /// </summary>
        public string adUnitId;

        /// <summary>
        /// 广告位
        /// </summary>
        public string adSlot;
    }
    
    public struct InterstitialAdOption
    {
        /// <summary>
        /// 插屏广告id
        /// </summary>
        public string adUnitId;
    }
    
    public struct BannerAdOption
    {
        public string adUnitId;
        public float left;
        public float top;
        public float width;
    }
    
    public struct CustomAdOption
    {
        public string adUnitId;
        public float left;
        public float top;
        public float width;
    }
    
    public struct AdInitOption
    {
        /// <summary>
        /// 激励广告参数
        /// </summary>
        public RewardedAdOption rewardedAdOption;

        /// <summary>
        /// 插屏广告参数
        /// </summary>
        public InterstitialAdOption interstitialAdOption;

        /// <summary>
        /// banner广告参数 
        /// </summary>
        public BannerAdOption bannerAdOption;
        
        /// <summary>
        /// 模版广告参数
        /// </summary>
        public CustomAdOption customAdOption;
    }
}