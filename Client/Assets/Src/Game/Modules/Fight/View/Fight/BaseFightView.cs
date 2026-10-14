using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-06 20:33
/// </summary>
public class BaseFightView : BaseUI
{
    protected GameObject ui;
    protected Vector3 initVec;
    protected Vector3 outVec;
    //
    protected float twTime = 0.5f;
    protected PlayerVO playerVO;
    protected PlayerData playerData;
    protected MapData mapData;

    public override void Init()
    {
        base.Init();
        this.initVec = this.ui.transform.localPosition;
        this.playerVO = PlayerMgr.Instance.vo;
        this.playerData = PlayerMgr.Instance.data;
        this.mapData = FightMgr.Instance.data;

    }
    public virtual void DoChangeUI(bool flag)
    {
        // this.ui.SetActive(flag);
        this.ui.transform.DOKill();
        if (flag)
        {
            this.ui.transform.DOLocalMove(this.initVec, this.twTime).SetEase(Ease.OutBack);
        }
        else
        {
            this.ui.transform.DOLocalMove(this.outVec, this.twTime).SetEase(Ease.OutBack);
        }
    }
    public virtual void OnChangeUI(bool flag)
    {
        // this.ui.SetActive(flag);
        this.ui.transform.DOKill();
        if (flag)
        {
            this.ui.transform.localPosition = this.initVec;
        }
        else
        {
            this.ui.transform.localPosition = this.outVec;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public virtual void CamerasChange(bool flag)
    {
    }
    public virtual void OnChangeRed()
    {

    }
    // public virtual void OnChangeModuleOpen()
    // {

    // }
    public virtual void OnEnterLevelResult(bool flag)
    {
    }
    public virtual void OnStartNextLevelStep()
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
    /// <summary>
    /// 开始战斗
    /// </summary>
    public virtual void OnStartAttack()
    {
    }
    public virtual void OnStopAttack()
    {
    }
    public virtual void OnLevelStepStart()
    {

    }
    public virtual void OnLevelStepEnd()
    {

    }

    public virtual void OnStartFight()
    {

    }
    public virtual void OnEndFight()
    {

    }

}