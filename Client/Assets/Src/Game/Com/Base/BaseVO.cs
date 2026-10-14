//禁用 '|'和'='
public class BaseVO //: Object
{
    protected string nameId;

    // Start is called before the first frame update
    public BaseVO(string nameId)
    {
        this.nameId = "AAA" +  nameId;
    }

    // Update is called once per frame
    public virtual void OnReset()
    {

    }
    /** 获取数据 */
    public virtual void getData()
    {

    }
    /** 第二天重置数据 */
    public virtual void OnResetBySecondDay()
    {
        // this.saveData();
    }
    /** 存储数据数据 */
    public virtual void saveData()
    {
        // TypeUtils.GetType<PlayerVO>(this);
    }
    public virtual void SetVal(string key, int val = 1)
    {
        // SerializeLibrary.SetObjectPropertyValue<ShipVO>(this, key, val);
    }
    public virtual void SetVal(string key, object val)
    {
        // SerializeLibrary.SetObjectPropertyValue<ShipVO>(this, key, val);
    }
}
