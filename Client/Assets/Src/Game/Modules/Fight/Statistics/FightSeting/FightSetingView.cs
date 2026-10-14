using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Experimental.AI;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-10-22 16:48
/// </summary>
public class FightSetingView : BaseView
{
    //
    private GameObject skillItemObj;
    private List<FightSetingSkillItem> skillItems;
    private Transform skillItemBox;

    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.FightSeting;
        // this.skillItemObj = this.transform.GetComponentInChildren<FightSetingSkillItem>().gameObject;
        // this.skillItems = new List<FightSetingSkillItem>();
        // this.skillItems.Add(this.skillItemObj.GetComponent<FightSetingSkillItem>());
        // this.skillItems[0].Init();

        // this.skillItemBox = this.skillItemObj.transform.parent;

        Button btn;

        btn = this.transform.Find("bottom/returnBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnReturn);
        btn = this.transform.Find("bottom/cancelBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnCancel);
        // btn = this.transform.Find("SetUpBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnShowSetUp);

    }
    public override void Show()
    {
        base.Show();
        this.ShowItems();

        FightMgr.Instance.OnFightPause(true);
    }
    public override void Hide()
    {
        base.Hide();
        // FightMgr.Instance.OnFightPause(false);
    }
    /// <summary>
    /// 
    /// </summary>
    private void ShowItems()
    {
        // Dictionary<int, SkillRef> hasSkillsByTeamId = SkillMgr.Instance.data.skillData.hasSkillsByTeamId;
        // int length = hasSkillsByTeamId.Count;
        // int index = this.skillItems.Count;
        // FightSetingSkillItem skillItem;
        // GameObject obj;
        // if (index < length)
        // {
        //     for (int i = index; i < length; i++)
        //     {
        //         obj = GameObject.Instantiate(this.skillItemObj, this.skillItemBox);
        //         this.skillItems.Add(obj.GetComponent<FightSetingSkillItem>());
        //         skillItem = this.skillItems[i];
        //         skillItem.Init();
        //     }
        // }
        // else if (index > length)
        // {
        //     for (int i = length; i < index; i++)
        //     {
        //         skillItem = this.skillItems[i];
        //         skillItem.Hide();
        //     }
        // }

        // index = 0;
        // foreach (var itemData in hasSkillsByTeamId.Values)
        // {
        //     this.skillItems[index].Show(itemData);
        //     index++;
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnReturn()
    {
        this.OnCancel();
        FightMgr.Instance.OnEndFight();
        // 主动退出：与失败区分，不结算任何奖励/惩罚
        FightMgr.Instance.data.fightStatisticsDate.levelResult = 3;
        PanelOpen.FightBalance(EFightBalanceType.Out);
    }
    private void OnCancel()
    {
        FightMgr.Instance.OnFightPause(false);
        this.OnClose();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowSetUp()
    {
        PanelOpen.SetUp();
    }
}