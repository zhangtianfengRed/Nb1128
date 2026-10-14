using System;

namespace P8SDKTT
{
    public struct LevelUpgradeOption
    {
        /// <summary>
        /// 关卡
        /// </summary>
        public string level;
        
        /// <summary>
        /// "0" 进入关卡
        /// "1" 通关成功
        /// "2" 通关失败
        /// "3" 主动退出
        /// </summary>
        public string level_status;
        
        public Action success;
        public Action<GeneralCallbackData> fail;
    }
}