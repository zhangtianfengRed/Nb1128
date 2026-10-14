/// <summary>
/// 
/// 长工
/// 2023-10-13 22:50
/// </summary>
public class TauntBuff : BaseBuff
{
    // public override void Init()
    // {
    //     base.Init();
    // }
    protected override void OnStart()
    {
        // this.baseBuffData.buffName
        base.OnStart();
        // (this.Data.target.livingData as HeroData).OnChangeTauntNum((int)this.Data.buffVal);

    }

    public override void Hide()
    {
        // (this.Data.target.livingData as HeroData).OnChangeTauntNum(-(int)this.Data.buffVal);

        base.Hide();
    }
}