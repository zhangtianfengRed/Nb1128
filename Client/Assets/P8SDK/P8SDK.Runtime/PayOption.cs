using System;
using LitJson;

namespace P8SDKTT
{
    public enum PayResultType : int
    {
        /// <summary>
        /// 支付成功
        /// </summary>
        Success = 0,

        /// <summary>
        /// 支付失败/用户取消支付
        /// </summary>
        Fail = 1,

        /// <summary>
        /// 没有配置当前的paytype
        /// </summary>
        NoConfig = -1,

        /// <summary>
        /// 请求p8sdk下单异常 
        /// </summary>
        RequestError = -2,
    }

    public struct PayResult
    {
        /// <summary>
        /// 0: 支付成功
        /// 1: 支付失败/用户取消支付
        /// -1: 没有配置当前的paytype
        /// -2: 请求p8sdk下单异常 
        /// </summary>
        public PayResultType result;
    }

    public struct PayOption
    {
        public string cp_order_id; // 订单号 后期对账使用 每笔订单号唯一
        public string roleid; // 角色ID
        public string rolename; // 角色名
        public string serverid; // 服务器ID
        public string productid; // 商品ID
        public string product_name; // 商品名
        public string ext; // 透传字段，由CP定义的字段
        public string money; // 付款金额，单位：CNY
        public string ce;
        public string level; //玩家等级
        public string vip; // 玩家vip等级
        public JsonData extraInfo; // 透传数据
        public Action<PayResult> callback;
    }
}