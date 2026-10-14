using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2025-05-03 11:42
/// </summary>
public class TouchBallItemData : BaseData
{
    private float speed = 8f;//力 
    public float currSpeed = 8f;//力
    public float touchInterval;
    public float touchTime;
    public Dictionary<int, float> touchTimes;
    public bool isCollisionBuild;

    public override void Init()
    {
        base.Init();

        this.touchInterval = PlayerMgr.Instance.GetGlobalVal(1000005) / 1000f;
        this.speed = PlayerMgr.Instance.GetGlobalVal(1000001) / 100f;
        this.currSpeed = speed;
        this.touchTimes = new Dictionary<int, float>();
        this.isCollisionBuild = true;

    }
    public void OnChangeBallSpeed(float val)
    {
        this.currSpeed = speed * val;
    }

}