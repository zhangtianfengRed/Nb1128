using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2024-11-28 19:12
/// </summary>
public class SkillBulletAttribute : BaseData
{
    public int criticalMultiple;//暴击倍率
    public float attPer;//攻击加成
    public int extraTarget;//额外弹道
    public int puncture;//穿刺
    // public int buffId;//
    public SkillRef thunderstrike;//召唤天雷
    public SkillRef shockSkillRef;//冲击波

    public Dictionary<EBuffType, int> buffDatas = new Dictionary<EBuffType, int>();//buff
    public List<int> criticals = new List<int>();//暴击

    public override void Init()
    {
        base.Init();

    }
    public override void OnReset()
    {
        base.OnReset();
        this.buffDatas.Clear();
        this.criticals.Clear();
        this.puncture = 0;
        this.extraTarget = 0;
        this.attPer = 0;
        this.criticalMultiple = 0;
        this.thunderstrike = null;
        this.shockSkillRef = null;
    }

    /// <summary>
    /// 
    /// </summary>
    public void Add(SkillBulletAttribute skillBullet)
    {
        if (skillBullet == null) return;
        this.puncture += skillBullet.puncture;
        this.extraTarget += skillBullet.extraTarget;
        this.attPer += skillBullet.attPer;
        this.criticalMultiple += skillBullet.criticalMultiple;

        if (skillBullet.thunderstrike != null)
            this.thunderstrike = skillBullet.thunderstrike;

        if (skillBullet.shockSkillRef != null)
            this.shockSkillRef = skillBullet.shockSkillRef;

        foreach (var item in skillBullet.criticals)
        {
            this.criticals.Add(item);
        }
        
        foreach (var key in skillBullet.buffDatas.Keys)
        {
            this.buffDatas[key] = skillBullet.buffDatas[key];
        }
    }
}