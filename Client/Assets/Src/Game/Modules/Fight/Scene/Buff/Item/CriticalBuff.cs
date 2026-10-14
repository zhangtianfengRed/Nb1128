/// <summary>
/// 
/// 长工
/// 2023-11-21 15:29
/// </summary>
public class CriticalBuff : BaseBuff
{
    protected override void OnStart()
    {
        base.OnStart();
        this.data.target.livingData.OnChangeCritical((int)this.data.buffVal);
    }
    public override void Hide()
    {
        if (!this.IsOver())
        {
            this.data.target.livingData.OnChangeCritical(-(int)this.data.buffVal);
        }
        base.Hide();
    }

}