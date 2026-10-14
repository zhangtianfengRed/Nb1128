using System.Collections.Generic;

/// <summary>
/// 多重箭数据
/// 长工
/// 2023-11-08 10:59
/// </summary>
public class MultishotSkillData : BaseSkillData
{
    // public int hurtNum = 1;//伤害次数
    public float hurtPer = 1;//伤害加成
    public int hurtNumMax = 1;//伤害次数
    public float hurtInterval = 1;//伤害間隔
    // public int area = 1;//范围
    //
    private BulletData bulletData;

    public BulletData BulletData
    {
        get => bulletData; set
        {
            bulletData = value;
        }
    }

    public override void SetRef(SkillRef Ref)
    {
        base.SetRef(Ref);
        // this.hurtNum = 0;
        this.hurtNumMax = Ref.para1;
        this.hurtInterval = Ref.para3 / 1000f;
        this.hurtPer = Ref.para2 / 1000f;

    }
    /// <summary>
    /// 
    /// </summary>
    public MultishotBulletData GetMultishotBulletData(BaseLiving target)
    {
        MultishotBulletData data = new MultishotBulletData();
        data.url = this.bulletData.url;
        data.type = EBulletType.Multishot;
        data.SetTarget(target);
        data.fromTarget = this.bulletData.fromTarget;
        data.startPos = this.bulletData.startPos;
        data.hurtPer = this.hurtPer;

        return data;
    }
}