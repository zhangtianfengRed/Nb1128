/// <summary>
/// 中毒
/// 配置（tb_buff_ref.json）：
/// - para1: 持续时间(ms)
/// - para2: 每跳伤害（para4=0 为固定伤害；para4=1 为最大生命百分比 /1000）
/// - para3: 跳伤间隔(ms)
/// - para4: 伤害模式（0=固定 1=最大生命百分比）
/// - para5: 受治疗倍率（500=50%）
/// </summary>
public class PoisonBuffData : BaseBuffData
{
    public float oneInterval;
    public bool isPercentMaxHp;
    public float healTakenMul = 0.5f;

    /// <summary>
    /// 降护甲：使用 BaseLivingData.def 作为“额外护甲”，这里存绝对值（正数代表降低多少护甲）。
    /// </summary>
    public int armorReduce;

    public override void SetRef(BuffRef Ref)
    {
        base.SetRef(Ref);
        this.oneInterval = Ref.para3 / 1000f;
        this.isPercentMaxHp = Ref.para4 == 1;
        this.buffVal = this.isPercentMaxHp ? (Ref.para2 / 1000f) : Ref.para2;
        // healTakenMul：默认 0.5（-50%），para5=0 则不改
        if (Ref.para5 > 0) this.healTakenMul = Ref.para5 / 1000f;
    }
}

