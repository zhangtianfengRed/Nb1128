/// <summary>
/// 
/// 长工
/// 2023-02-13 15:08
/// </summary>
public class BaseData
{
    private static int num = 0;
    public int dataId;
    public BaseData()
    {
        this.Init();
        BaseData.num++;
        this.dataId = BaseData.num;
    }
    public virtual void Init()
    {

    }
    public virtual void OnReset()
    {

    }
}