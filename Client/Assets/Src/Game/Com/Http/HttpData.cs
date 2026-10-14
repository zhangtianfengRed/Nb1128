
using UnityEngine;

[System.Serializable]
public class HttpData
{
    public AccountData[] datas;
    public AccountData myData;

    /// <summary>
    /// 状态码
    /// </summary>
    // public int Code;
    // public string account;//账号
    // public string data;//数据
    // public string data2;//数据
    // public string data3;//数据
    // public string data4;//数据
    // public string data5;//数据
    /// <summary>
    /// 提示消息
    /// </summary>
    // public string Msg;
    /// <summary>
    /// 数据
    /// </summary>
    // public JsonData Data;

    /// <summary>
    /// string转VIPData
    /// </summary>
    /// <param name="text"></param>
    /// <returns></returns>
    public static HttpData ToVIPData(string text, string myAccount)
    {
        string msg = text;
        Debug.Log(text);
        // Refs<VIPData> refs = JsonUtility.FromJson<Refs<VIPData>>(msg);
        HttpData vipData = JsonUtility.FromJson<HttpData>(msg);
        int length = vipData.datas.Length;
        AccountData data;
        for (int i = 0; i < length; i++)
        {
            data = vipData.datas[i];
            if (data.account == myAccount)
            {
                vipData.myData = data;
                break;
            }
        }
        // VIPData[] datas = refs.datas;
        // VIPData vipData = datas[0];
        // VIPData vipData = JsonUtility.FromJson<VIPData>(msg);

        // JsonData jsonData = JsonMapper.ToObject(text);
        // int code = int.Parse(jsonData["code"].ToString());
        // string msg = jsonData["msg"].ToString();
        // JsonData data = jsonData["data"];
        // VIPData vipData = new VIPData
        // {
        //     Code = code,
        //     Msg = msg,
        //     Data = data
        // };
        return vipData;
    }

}
[System.Serializable]
public class AccountData
{

    public string account;//账号
    public string playerName;//玩家名称
    public string data1;//数据
    public string data2;//数据
    public string data3;//数据
    public string data4;//数据
    public string data5;//数据
    public string data6;//数据
    public string data7;//数据
    public string data8;//数据
    public string data9;//数据
    public string data10;//数据
    public string data11;//数据
}
