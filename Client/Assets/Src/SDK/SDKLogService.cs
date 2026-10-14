/// <summary>
/// 
/// 长工
/// 2023-07-03 15:47
/// </summary>
public class SDKLogService
{
    private int rit_id = 102374826;
    /// <summary>
    /// aflevel 升级后等级
    /// beflevel 升级前等级
    /// aflevel 升级消耗时长（秒）
    /// </summary>
    public void OnEventLevelup(int aflevel, int beflevel, int costtime)
    {
        // string jsonStr = "{taskid:" + id + ",taskname:" + name + ",taskresult:" + taskresult + "}";
        string jsonStr = "{" +
                    "\"aflevel\":" + aflevel +
                        ",\"beflevel\":" + beflevel +
                        ",\"costtime\":" + costtime +
                        "}";
        this.OnEventV3("ohayoo_game_levelup", jsonStr);
    }
    //taskresult 0 参加、1 完成、2 未完成、3 曝光（任务存在冲脸等情况下可打曝光，没有可不打）
    public void OnEventTask(int id, string name, int taskresult = 1)
    {
        // string jsonStr = "{taskid:" + id + ",taskname:" + name + ",taskresult:" + taskresult + "}";
        string jsonStr = "{" +
                    "\"taskid\":" + id +
                        ",\"taskname\":" + name +
                        ",\"taskresult\":" + taskresult +
                        "}";
        this.OnEventV3("ohayoo_game_task", jsonStr);
    }
    public void OnEventGuide(int id, string name)
    {
        // string jsonStr = "{guideid:" + id + ",guidedesc:" + name + "}";
        string jsonStr = "{" +
           "\"guideid\":" + id +
             ",\"guidedesc\":" + name +
             "}";
        this.OnEventV3("ohayoo_game_guide", jsonStr);
    }
    public void OnEventAdShow(string ad_position, string ad_position_type, string rit_scene, string rit_scene_describe)
    {
        // string jsonStr = "{ad_type:激励视频,rit_id:102374826,ad_position:" + ad_position + ",ad_position_type:" + ad_position_type + ",rit_scene:" + rit_scene + ",rit_scene_describe:" + rit_scene_describe + "}";
        string jsonStr = "{" +
            "\"ad_type\":激励视频" +
            ",\"rit_id\":" + rit_id +
            ",\"ad_position\":" + ad_position +
                ",\"ad_position_type\":" + ad_position_type +
                ",\"rit_scene\":" + rit_scene +
                ",\"rit_scene_describe\":" + rit_scene_describe +
                "}";
        this.OnEventV3("ohayoo_game_show", jsonStr);
    }

    public void OnEventAdShowEnd(string ad_position, string ad_position_type, bool isResult)
    {
        string result = isResult ? "成功" : "失败";
        // string jsonStr = "{ad_type:激励视频,rit_id:102374826,ad_position:" + ad_position + ",ad_position_type:" + ad_position_type + ",rit_scene:" + rit_scene + ",rit_scene_describe:" + rit_scene_describe + "}";
        string jsonStr = "{" +
           "\"ad_type\":激励视频" +
           ",\"rit_id\":" + rit_id +
           ",\"ad_position\":" + ad_position +
             ",\"ad_position_type\":" + ad_position_type +
             ",\"result\":" + result +
             "}";
        this.OnEventV3("ohayoo_game_show_end", jsonStr);
    }
    //向服务器请求广告时上报
    public void OnEventAdRequest()
    {
        string jsonStr = "{" +
                "\"ad_type\":激励视频" +
                ",\"rit_id\":" + rit_id +
                    "}";
        this.OnEventV3("ohayoo_game_request", jsonStr);
    }
    /** 向服务器请求广告有返回时。*/
    public void OnEventAdSend(int ad_code, bool isResult)
    {
        string result = isResult ? "成功" : "失败";
        string jsonStr = "{" +
           "\"ad_type\":激励视频" +
           ",\"rit_id\":" + rit_id +
           ",\"ad_code\":" + ad_code +
             ",\"result\":" + result +
             "}";
        this.OnEventV3("ohayoo_game_send", jsonStr);
    }
    /** app内各广告位button有展示时*/
    public void OnEventAdButtonShow(string ad_position, string ad_position_type)
    {
        string jsonStr = "{" +
           "\"ad_type\":激励视频" +
           ",\"rit_id\":" + rit_id +
           ",\"ad_position\":" + ad_position +
             ",\"ad_position_type\":" + ad_position_type +
             "}";
        this.OnEventV3("ohayoo_game_button_show", jsonStr);
    }
    /** 用户点击app内各广告位button时*/
    public void OnEventAdButtonClick(string ad_position, string ad_position_type)
    {
        string jsonStr = "{" +
           "\"ad_type\":激励视频" +
           ",\"rit_id\":" + rit_id +
           ",\"ad_position\":" + ad_position +
             ",\"ad_position_type\":" + ad_position_type +
             "}";
        this.OnEventV3("ohayoo_game_button_click", jsonStr);
    }

    private void OnEventV3(string label, string paramJson)
    {
        // SDK预置游戏埋点 进行任务
        // LGSDKCore.AppLogService.OnEventV3(label, paramJson);
    }
}