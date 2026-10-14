/// <summary>
/// 
/// 长工
/// 2023-11-15 16:51
/// </summary>
public class BaseHeroSkill : BaseSkill
{
    protected override void OnStart()
    {
        base.OnStart();
        this.OnHurt(true);

        // this.OnRemove();
    }
    public override void OnEnd()
    {
        this.OnHurt(false);
        base.OnEnd();
    }
    /// <summary>
    /// 伤害
    /// </summary>
    protected virtual void OnHurt(bool flag)
    {

        SkillRef Ref = this.data.Ref;

        // HeroMgr.Instance.OnChangeHeroSkill(this.data.fromTarget.livingData as HeroData, Ref, flag);
    }

}