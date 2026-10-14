/// <summary>
/// 护甲BUFF
/// 长工
/// 2023-11-15 11:20
/// </summary>
public class DefBuff : BaseBuff
{
    protected override void OnStart()
    {
        base.OnStart();
        // 使用 BaseLivingData.def 作为“额外护甲增减”
        this.data.target.livingData.def += (int)this.data.buffVal;
    }
    public override void Hide()
    {
        if (this.data.target == null)
        {
            return;
        }
        if (!this.IsOver())
        {
            this.data.target.livingData.def -= (int)this.data.buffVal;
        }
        base.Hide();
    }
}