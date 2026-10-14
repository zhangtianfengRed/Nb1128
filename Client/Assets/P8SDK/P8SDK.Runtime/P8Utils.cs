using System.Collections.Generic;
using LitJson;
using Random = UnityEngine.Random;

namespace P8SDKTT
{
    public class P8Utils
    {
        public static string GetCallbackId<T>(Dictionary<string, T> dict)
        {
            int num = dict.Count;
            string text = ((float)num + Random.value).ToString();
            while (dict.ContainsKey(text))
            {
                num++;
                text = ((float)num + Random.value).ToString();
            }

            return text;
        }
        
        /// <summary>
        /// 
        /// </summary>
        /// <param name="callbackData"></param>
        /// <returns></returns>
        public static GeneralCallbackData GetFailData(JsonData callbackData)
        {
            // TODO: 无论如何，失败时，返回的数据结构固定为
            // callbackData: { result: "0", data: { errorcode: 0, msg: "" } }
            // data不一定存在，errorcode和msg也不一定存在
            // string result = callbackData.GetValueOrDefault("result").ToString();
            JsonData data = callbackData.GetValueOrDefault("data");
            int errorcode = (data?.GetValueOrDefault("errorcode")).ToInt();
            string msg = data?.GetValueOrDefault("msg").ToString();
            return new GeneralCallbackData(errorcode, msg);
        }
    }
}