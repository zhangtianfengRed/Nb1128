using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-03-16 11:31
/// </summary>
public class FightUIData : BaseData
{
    //
    public int currExp;
    public float expPer;//经验加成
    // public bool isUp;//是否升级
    public int maxExp;
    public int explv;

    public ChoiceNumsRef buyChoiceNumsRef;
    //
    public int buyChoiceNums;
    public ChoiceNumsRef buyChoiceNumsRefB;
    //
    public int buyChoiceNumsB;

    public override void Init()
    {
        base.Init();

    }
    public override void OnReset()
    {
        base.OnReset();
        this.expPer = 0;
        this.currExp = 0;
        this.explv = 1;
        this.buyChoiceNums = 1;
        this.OnChangeBuyNum();
        this.buyChoiceNumsB = 1;
        this.OnChangeBuyNumB();
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeBuyNum(int num = 1)
    {
        this.buyChoiceNumsRef = ThreeChoiceMgr.Instance.GetChoiceNumsRefByTimes(this.buyChoiceNums);
        this.buyChoiceNums += num;
    }
    public void OnChangeBuyNumB(int num = 1)
    {
        this.buyChoiceNumsRefB = ThreeChoiceMgr.Instance.GetChoiceNumsRefByTimes(this.buyChoiceNumsB);
        this.buyChoiceNumsB += num;
    }

}