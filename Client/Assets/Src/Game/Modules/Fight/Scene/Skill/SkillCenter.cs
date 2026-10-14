using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 技能中心
/// 长工
/// 2023-10-08 11:51
/// </summary>
public class SkillCenter : BaseFightCenter
{
    private GameObject bulletObj;

    private List<BaseSkill> skillList;
    // private List<BaseSkillData> skillDataList;
    public override void Init()
    {
        base.Init();
        this.bulletObj = new GameObject();
        this.bulletObj.transform.SetParent(this.transform);
        this.bulletObj.name = "skills";

        this.skillList = new List<BaseSkill>();
        SkillMgr.Instance.skillList = this.skillList;
        // this.skillDataList = new List<BaseSkillData>();
    }
    public override void Show()
    {
        base.Show();

        SkillMgr.Instance.AddSkill += this.OnAddSkill;
        // SkillMgr.Instance.AddSkillRef += this.OnAddSkillRef;
        SkillMgr.Instance.RemoveSkill += this.OnRemoveSkill;
        SkillMgr.Instance.RemoveAllHeroSkill += this.OnRemoveAllHeroSkill;

    }
    public override void Hide()
    {
        base.Hide();

        SkillMgr.Instance.AddSkill -= this.OnAddSkill;
        // SkillMgr.Instance.AddSkillRef -= this.OnAddSkillRef;

        SkillMgr.Instance.RemoveSkill -= this.OnRemoveSkill;
        SkillMgr.Instance.RemoveAllHeroSkill -= this.OnRemoveAllHeroSkill;

        int len = this.skillList.Count;
        for (int i = 0; i < len; i++)
        {
            this.skillList[i].Hide();
        }
        this.skillList.Clear();

        // FunctionUtils.DestroyChild(this.bulletObj);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnAddSkillRef(SkillRef skillRef)
    // {
    //     ESkillType eSkillType = (ESkillType)skillRef.type;
    //     switch (eSkillType)
    //     {
    //         case ESkillType.REPAIR:

    //             break;
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddSkill(BaseSkillData data)
    {
        this.OnAddActiveSkill(data);
        // this.OnAddPassiveSkill(data);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddActiveSkill(BaseSkillData data)
    {
        switch (data.type)
        {
            // case ESkillType.CarImpact:
            //     this.AddSkill<CarImpactSkill>(data);
            //     break;
            // case ESkillType.REPAIR:
            //     this.AddSkill<RepairSkill>(data);
            //     break;
            // case ESkillType.BOMB:
            //     this.AddSkill<BombSkill>(data);
            //     break;

            case ESkillType.MonomerBlood:
                this.AddSkill<MonomerBloodSkill>(data);
                break;
            // case ESkillType.Taunt:
            //     this.AddSkill<TauntSkill>(data);
            //     break;
            // case ESkillType.Backstab:
            //     this.AddSkill<BackstabSkill>(data);
            //     break;
            case ESkillType.Icearrow:
                this.AddSkill<IcearrowSkill>(data);
                break;
            case ESkillType.ZhouYu_ChiBi:
                this.AddSkill<ZhouYuChiBiSkill>(data);
                break;
            case ESkillType.LvBu_MoShen:
                this.AddSkill<LuBuMoShenSkill>(data);
                break;
            // case ESkillType.Grab:
            //     this.AddSkill<GrabSkill>(data);
            //     break;
            // case ESkillType.Multishot:
            //     this.AddSkill<MultishotSkill>(data);
            //     break;
            // case ESkillType.Godlike:
            //     this.AddSkill<GodlikeSkill>(data);
            //     break;
            // case ESkillType.Angelcome:
            //     this.AddSkill<AngelcomeSkill>(data);
            //     break;
            // case ESkillType.Shadowmaster:
            //     this.AddSkill<ShadowmasterSkill>(data);
            //     break;
            // case ESkillType.Magicmaster:
            //     this.AddSkill<MagicmasterSkill>(data);
            //     break;
            // case ESkillType.BRUTAL:
            //     this.AddSkill<BrutalSkill>(data);
            //     break;
            default:
                this.AddSkill<BaseHeroSkill>(data);
                break;
        }
        // switch (switch_on)
        // {

        //     default:
        // }
    }
    private void AddSkill<T>(BaseSkillData data) where T : BaseSkill
    {
        GameObject obj;
        if (data.fromTarget == null)
        {
            obj = data.fromObj;
        }
        else
        {
            obj = data.fromTarget.gameObject;
        }
        BaseSkill bullet = obj.AddComponent<T>();
        bullet.Init(data);
        this.skillList.Add(bullet);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveSkill(BaseSkill baseSkill)
    {
        this.skillList.Remove(baseSkill);
        baseSkill.OnEnd();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRemoveAllHeroSkill()
    {
        int len = this.skillList.Count;
        for (int i = 0; i < len; i++)
        {
            this.skillList[i].OnEnd();
        }
        this.skillList.Clear();
    }
    /// <summary>
    /// 被动技能
    /// </summary>
    private void OnAddPassiveSkill(BaseSkillData data)
    {
        // switch (data.type)
        // {
        //     case ESkillType.MonomerBlood:
        //         this.AddSkill<DoublehealSkill>(data);
        //         break;
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    public override void OnStartFight()
    {

    }
    public override void OnEndFight()
    {
        // int len = this.skillList.Count;
        // for (int i = 0; i < len; i++)
        // {
        //     this.skillList[i].Hide();
        // }
        // this.skillList.Clear();
    }
}