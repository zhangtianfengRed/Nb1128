using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-08-23 16:42
/// </summary>
public class BaseSkillData
{
    public ESkillType type;
    //伤害数字
    public float hurtVal = 300;
    public BaseLiving target;//目标
    // public BaseFrontWeapon target2;//目标
    public Vector3 targetPos;
    public int targetId;
    public ERoleCamp targetCamp;

    public float range = 0;//施法距离
    //
    public BaseLiving fromTarget;//来自放
    public GameObject fromObj;//来自放
    public Vector3 fromPos;//来自放
    public ERoleCamp fromCamp;

    //
    public float cdTime = 0;
    public float releaseTime = 0;//释放的时间
    //
    public SkillRef Ref;
    public float moveSpeed;
    public bool isSkill;

    /// <summary>
    /// 
    /// </summary>
    public virtual void SetRef(SkillRef Ref)
    {
        this.Ref = Ref;
        this.cdTime = Ref.CD / 1000f;
        this.range = Ref.range / 1000f;
        this.type = (ESkillType)(Ref.type);
    }
    public virtual void SetTarget(BaseLiving target)
    {
        this.target = target;
        if (target != null)
        {
            this.targetCamp = target.Camp;
            this.targetId = target.id;
            this.targetPos = target.transform.position;
        }
    }


}