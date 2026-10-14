/// <summary>
/// 
/// 长工
/// 2022-08-11 11:42
/// </summary>
public class BaseMgr<T> where T : new()
{
    private static T _instance;
    private static object mutex = new object();
    public static T Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (mutex)
                { // 保证我们的单例，是线程安全的;
                    if (_instance == null)
                    {
                        _instance = new T();
                    }
                }
            }
            return _instance;
        }
    }

    public virtual void Init()
    {
    }
    public virtual void InitData()
    {
    }
}

public interface IMgr
{
    void Init();
    void InitData();
}