/// <summary>
/// 
/// 长工
/// 2023-11-21 11:39
/// </summary>
public class HpBuffData : BaseBuffData
{
    public float buffNum;//次数
    // public float buffInterVal;//间隔

    public override void Init()
    {
        this.type = EBuffType.HP;
    }
}