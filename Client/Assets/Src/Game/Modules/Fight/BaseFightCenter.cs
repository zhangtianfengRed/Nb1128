using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-08-22 16:56
/// </summary>
public class BaseFightCenter : BaseUI
{
    protected MapData mapData;

    public override void Init()
    {
        base.Init();
        this.mapData = FightMgr.Instance.data;

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    public virtual void OnEnterLevelResult(bool flag)
    {
    }
    public virtual void OnLevelStepStart()
    {
    }
    public virtual void OnLevelStepEnd()
    {
    }
    public virtual void OnStartNextLevelStep()
    {
    }
    public virtual void OnChangeJoyStick(Vector2 vector2)
    {
    }
    /// <summary>
    /// 开始布置
    /// </summary>
    public virtual void OnStartArrange()
    {
    }
    public virtual void OnStopArrange()
    {
    }

    public virtual void OnStartAttack()
    {
    }
    public virtual void OnStopAttack()
    {

    }
    public virtual void OnStartFight()
    {

    }
    public virtual void OnEndFight()
    {
        StopAllCoroutines();

        // this.RemoveMonsters();
    }
}