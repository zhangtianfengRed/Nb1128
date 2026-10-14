/// <summary>
/// 燃烧
/// 长工
/// 2024-10-25 09:53
/// </summary>
public class BurnBuffData : BaseBuffData
{
    public float oneInterval;
    /// <summary>
    /// 是否按最大生命百分比扣血（Ref.para4==1）
    /// </summary>
    public bool isPercentMaxHp;

    public override void SetRef(BuffRef Ref)
    {
        base.SetRef(Ref);

        this.oneInterval = Ref.para3 / 1000f;
        this.isPercentMaxHp = Ref.para4 == 1;
        // 兼容旧配置：para4=0 代表固定伤害（para2 为整数伤害）
        // para4=1 代表百分比伤害（para2 为 /1000 的最大生命比例）
        this.buffVal = this.isPercentMaxHp ? (Ref.para2 / 1000f) : Ref.para2;

    }

}