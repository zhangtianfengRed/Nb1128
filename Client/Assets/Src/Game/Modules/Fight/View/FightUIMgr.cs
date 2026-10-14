using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-11-27 19:41
/// </summary>
public class FightUIMgr : BaseMgr<FightUIMgr>, IMgr
{
    public MapData data;

    private Dictionary<int, ChoiceTimesRef> choiceTimesRefs;
    // private Dictionary<int, List<ChoiceTimesRef>> choiceTimesRefDicByTeamId;

    public event System.Action ChangeExp;
    public event System.Action ChangeBuyMoney;
    // public event System.Action<int, int, ERoleCamp> ChangeHp;//
    // public event System.Action<int, ERoleCamp> ChangeReviveHp;//
    // public event System.Action<int, ERoleCamp, Vector3> ChangeReviveEffect;//
    public event System.Action<Vector2> ChangeJoyStick;// 控制方向
    public event System.Action StartJoyStick;// 
    public event System.Action EndJoyStick;// 
    public event System.Action CloseJoyStick;// 
    public event System.Action FightStartEffect;// 
    public event System.Action StartReady;// 

    public override void Init()
    {
        base.Init();

        this.choiceTimesRefs = new Dictionary<int, ChoiceTimesRef>();
        // Dictionary<int, ChoiceTimesRef> Refs = RefMgr.Instance.GetChoiceTimesRefs();

        // this.choiceTimesRefDicByTeamId = new Dictionary<int, List<ChoiceTimesRef>>();
        // foreach (var item in Refs.Values)
        // {
        //     // this.choiceTimesRefs.Add(item.times, item);
        //     if (!this.choiceTimesRefDicByTeamId.ContainsKey(item.strategyTeamID))
        //     {
        //         this.choiceTimesRefDicByTeamId[item.strategyTeamID] = new List<ChoiceTimesRef>();
        //     }
        //     this.choiceTimesRefDicByTeamId[item.strategyTeamID].Add(item);
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    public ChoiceTimesRef GetRefByTimes(int times)
    {
        return this.choiceTimesRefs[times];
    }
    // public List<ChoiceTimesRef> GetRefsByTeamId(int teamId)
    // {
    //     return this.choiceTimesRefDicByTeamId[teamId];
    // }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeExp(int exp)
    {

        // this.data.fightUIData.currExp += exp * (1f + this.data.fightUIData.expPer);
        this.data.fightUIData.currExp += exp;

        // if (this.data.fightUIData.currRef.exp <= this.data.fightUIData.currExp)
        // {
        //     this.data.fightUIData.currExp -= this.data.fightUIData.currRef.exp;
        //     this.data.fightUIData.currRef = this.GetRefByTimes(this.data.fightUIData.currRef.times + 1);

        //     if (this.data.isStart)
        //     {
        //         // PanelOpen.ThreeChoice();
        //     }
        // }
        this.ChangeExp?.Invoke();
    }
    public void OnChangeJoyStick(Vector2 val)
    {
        this.ChangeJoyStick(val);
    }
    public void OnStartJoyStick()
    {
        this.StartJoyStick?.Invoke();
    }
    public void OnEndJoyStick()
    {
        this.EndJoyStick?.Invoke();
    }
    public void OnFightStartEffect()
    {
        this.FightStartEffect?.Invoke();
    }
    public void OnChangeBuyMoney()
    {

        this.data.fightUIData.OnChangeBuyNum();
        this.ChangeBuyMoney?.Invoke();
    }
    public void OnStartReady()
    {
        this.StartReady?.Invoke();
    }

    public void OnStartFight()
    {
        // this.data.fightUIData.currRef = this.GetRefByTimes(1);
    }
}