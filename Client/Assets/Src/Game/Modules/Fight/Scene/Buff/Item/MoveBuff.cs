/// <summary>
/// 
/// 长工
/// 2023-08-23 15:24
/// </summary>
public class MoveBuff : BaseBuff
{
    // public override void Init()
    // {
    //     base.Init();
    // }

    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();
        this.data.target.livingData.OnChangeMoveSpeedPer(-this.data.buffVal);
        // Debug.Log(this.baseBuffData.target.gameObject.name);
        if (this.data.target is BaseMonster)
        {
            (this.data.target as BaseMonster).OnChangeBlackColor("#" + (this.data).buffLink);
        }
    }

    public override void Hide()
    {
        if (this.IsOver())
        {
            return;
        }
        this.data.target.livingData.OnChangeMoveSpeedPer(this.data.buffVal);
        if (this.data.target is BaseMonster)
            (this.data.target as BaseMonster).OnResetBlackColor();
        base.Hide();
    }

    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeColor()
    // {

    // }
}