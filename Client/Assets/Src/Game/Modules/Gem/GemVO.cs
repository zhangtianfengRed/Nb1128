/// <summary>
/// 宝石镶嵌持久化（槽位不占用背包格子）。
/// </summary>
public class GemVO : BaseVO
{
    private string gemSocketStr;
    private string gemInstancesStr;
    private int nextGemUid;

    public string GemSocketStr
    {
        get => this.gemSocketStr;
        set
        {
            this.gemSocketStr = value;
            this.saveData();
        }
    }

    /// <summary>所有宝石实例序列化字符串，格式：uid:typeId,uid:typeId,...</summary>
    public string GemInstancesStr
    {
        get => this.gemInstancesStr;
        set
        {
            this.gemInstancesStr = value;
            this.saveData();
        }
    }

    /// <summary>全局 UID 自增计数器，每次分配后 +1，写入 GemInstancesStr 时随之持久化。</summary>
    public int NextGemUid
    {
        get => this.nextGemUid;
        set
        {
            this.nextGemUid = value;
            this.saveData();
        }
    }

    public GemVO(string nameId = "GemVO")
        : base(nameId)
    {
    }

    public override void OnReset()
    {
        this.gemSocketStr = "";
        this.gemInstancesStr = "";
        this.nextGemUid = 1;
    }

    public override void getData()
    {
        PlayerPrefsUtils.GetObj<GemVO>(this, this.nameId);
    }

    /// <summary>批量写入三个字段后执行一次 saveData，避免多次序列化。</summary>
    public void SaveAll(string socketStr, string instancesStr, int nextUid)
    {
        this.gemSocketStr = socketStr;
        this.gemInstancesStr = instancesStr;
        this.nextGemUid = nextUid;
        this.saveData();
    }

    public override void saveData()
    {
        PlayerPrefsUtils.SetObj<GemVO>(this, this.nameId);
    }
}
