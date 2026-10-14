using System.Collections.Generic;
using Unity.VisualScripting;

/// <summary>
/// 
/// 长工
/// 2024-10-14 22:01
/// </summary>
public class SkillCenterAttribute : BaseAttribute
{
    // public float sputterRange;//伤害范围
    // public int repairHp;//修复的血量
    // public List<int> criticals = new List<int>();//暴击
    // public int damageReverseHit;//撞击反伤
    // public int burstTargetNum;//碎片,额外增加的伤害目标数量
    // public int integral;//分数,额外增加的积分
    // public int skillContinuous;//连发
    // public SkillBulletAttribute bulletAttribute = new SkillBulletAttribute();
    //
    //
    public Dictionary<int, int> addAttById = new Dictionary<int, int>();
    public List<SkillRef> addAttByStep = new List<SkillRef>();
    // public Dictionary<int, int> addAttById2 = new Dictionary<int, int>();//每局增加

    public Dictionary<int, int> dgAddAttById = new Dictionary<int, int>();//单关
    public Dictionary<int, int> dgMultiplyAttById = new Dictionary<int, int>();//单关

    public override void Clear()
    {
        base.Clear();
        // this.criticalMultiple = 0;

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnReset()
    {
        this.addAttById.Clear();
        this.addAttByStep.Clear();
        // this.addAttById2.Clear();
    }
    /// <summary>
    /// 
    /// </summary>
    public void SetAddAttById(int id, int att)
    {
        if (!this.addAttById.ContainsKey(id))
        {
            this.addAttById[id] = att;
        }
        else
        {
            this.addAttById[id] += att;
        }
    }

    public void OnStartNextLevelStep()
    {
        this.dgAddAttById.Clear();
        this.dgMultiplyAttById.Clear();
    }
    public void SetDGAddAttById(int id, int att)
    {
        if (!this.dgAddAttById.ContainsKey(id))
        {
            this.dgAddAttById[id] = att;
        }
        else
        {
            this.dgAddAttById[id] += att;
        }
    }
    public void SetMultiplyAddAttById(int id, int att)
    {
        if (!this.dgMultiplyAttById.ContainsKey(id))
        {
            this.dgMultiplyAttById[id] = att;
        }
        else
        {
            this.dgMultiplyAttById[id] += att;
        }
    }

    // public override void Init()
    // {
    //     base.Init();
    // }

}