using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-26 16:08
/// </summary>
public class MainViewBottom : BaseMainView
{
    //
    private TabControl tab;
    // private ImageWhite imageWhite;
    private Transform upgrate;

    public override void Init()
    {
        this.ui = this.transform.Find("bottom").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.up * 300;

        // StartPKBtn / StartLvBtn 逻辑已废弃，当前仅使用 TabControl 作为主入口


        // MainMgr.Instance.data.foodPos = this.ui.transform.Find("Button_Sqeure01").position;

        this.tab = this.ui.transform.Find("tab").AddComponent<TabControl>();
        this.tab.Init();
        List<Button> btns = new List<Button>();
        this.tab.GetComponentsInChildren<Button>(btns);
        this.tab.SetTabBut(btns, MainMgr.Instance.OnChangeTab);


        //  { EMainTab.Store, EMainTab.Unknown, EMainTab.Fight, EMainTab.WeaponBag, EMainTab.Unknown2 }
        EMainTab[] eMainTabs = new EMainTab[3];
        int length = eMainTabs.Length;
        for (int i = 0; i < length; i++)
        {
            eMainTabs[i] = (EMainTab)(i);
            btns[i].name = ((int)eMainTabs[i]).ToString();

            // if (i == (int)EMainTab.WeaponBag)
            //     this.upgrate = btns[i].transform.Find("upgrate");
        }

        this.data.soliderTF = this.tab.TabBtn[(int)EMainTab.Solider].transform;

    }
    public override void Show()
    {
        base.Show();

        this.tab.SelectIndex = (int)EMainTab.Fight;
        GuideMgr.Instance.ChangeGuide += this.OnChangeGuide;
        SoliderMgr.Instance.ChangeRed += this.OnChangeSoliderRed;

        this.OnChangeReds();

        if (!GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20001, this.tab.TabBtn[(int)EMainTab.Solider].gameObject))
        {
            GuideMgr.Instance.OnStartGuideById(EGuideId.ID_30001, this.tab.TabBtn[(int)EMainTab.Fight].gameObject);
        }

    }
    public override void Hide()
    {
        base.Hide();

        GuideMgr.Instance.ChangeGuide -= this.OnChangeGuide;
        SoliderMgr.Instance.ChangeRed -= this.OnChangeSoliderRed;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowFightPK()
    {
        PanelMgr.Instance.HidePanel(PanelId.Main);
        // PanelOpen.FightPVPEffect();
        // 统一走战斗加载门，便于 Addressables 预加载（禁止 WaitForCompletion）
        PanelOpen.FightPVPLoading();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowFightLV()
    {
        // PanelMgr.Instance.HidePanel(PanelId.Main);
        // PanelOpen.Fight();

    }
    private void OnChangeReds()
    {
        this.OnChangeSoliderRed();
    }

    private void OnChangeSoliderRed()
    {
        Transform box = this.tab.TabBtn[(int)EMainTab.Solider].transform;
        box.Find("Red").gameObject.SetActive(SoliderMgr.Instance.IsRed());
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnChangeGuide(EGuideId id)
    {
        if (id == EGuideId.ID_30001)
        {
            TimeManager.Instance.Once(0.2f, () =>
            {
                GuideMgr.Instance.OnStartGuideById(id, this.tab.TabBtn[(int)EMainTab.Fight].gameObject);
            });
        }
    }
}