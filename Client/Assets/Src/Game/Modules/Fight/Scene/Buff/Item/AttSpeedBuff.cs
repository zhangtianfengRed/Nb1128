/// <summary>
/// 
/// 长工
/// 2023-11-01 11:31
/// </summary>
public class AttSpeedBuff : BaseBuff
{
    // public override void Init()
    // {
    //     base.Init();
    // }
    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();
        this.data.target.livingData.OnChangeAttSpeedPer(-this.data.buffVal);
        this.data.target.OnChangeAttSpeed();
    }
    public override void Hide()
    {
        this.data.target.livingData.OnChangeAttSpeedPer(this.data.buffVal);
        this.data.target.OnChangeAttSpeed();
        
        base.Hide();
    }
}