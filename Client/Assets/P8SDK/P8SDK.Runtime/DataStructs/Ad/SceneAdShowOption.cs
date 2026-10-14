using System;

namespace P8SDKTT
{
    public struct SceneAdShowOption
    {
        /// <summary>
        /// 插屏广告关闭回调
        /// </summary>
        public Action close;

        /// <summary>
        /// 插屏广告加载异常回调
        /// </summary>
        public Action fail;
    }
}