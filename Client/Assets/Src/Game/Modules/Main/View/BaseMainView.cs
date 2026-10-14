using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-10-26 16:07
/// </summary>
public class BaseMainView : BaseUI
{
    protected GameObject ui;
    protected Vector3 initVec;
    protected Vector3 outVec;
    //
    protected float twTime = 0.5f;
    protected PlayerVO playerVO;
    protected PlayerData playerData;
    protected MainData data;

    public override void Init()
    {
        base.Init();
        this.initVec = this.ui.transform.localPosition;
        this.playerVO = PlayerMgr.Instance.vo;
        this.playerData = PlayerMgr.Instance.data;
        this.data = MainMgr.Instance.data;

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
    public virtual void OnChangeModuleOpen()
    {

    }
    public virtual void OnStartFight()
    {

    }
    public virtual void OnEndFight()
    {

    }
}