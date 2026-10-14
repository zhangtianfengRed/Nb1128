/// <summary>
/// 碰撞检测
/// 长工
/// 2022-10-26 17:43
/// </summary>
public class CollisionalMgr : BaseCollisionalMgr
{
    public static CollisionalMgr Instance;
    public override void Init()
    {
        CollisionalMgr.Instance = this;
        base.Init();
    }

}