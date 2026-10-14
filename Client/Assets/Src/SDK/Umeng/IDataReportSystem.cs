/// <summary>
/// 数据上报系统接口
/// </summary>
public interface IDataReportSystem
{
    void Init(string appKey, bool debug = false);
    void TrackEvent(string eventName, string propsJson);
}
