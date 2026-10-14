using System;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 界面中心
/// 长工
/// 2023-06-02 10:16
/// </summary>
public class PanelCenter : Singleton<PanelCenter>
{
    //
    private PanelId[] groupB;
    private PanelId[] permanentGroup;//常驻
    // private BasePopupView[] popupViews;//提示

    public PanelCenter()
    {
        this.Init();
    }
    public void Init()
    {
        // groupB = new PanelId[4]{
        //     PanelId.PlaceFish,
        //     PanelId.Erase,
        //     PanelId.Treasure,
        //     PanelId.EraseFish
        // };

        // this.permanentGroup = new PanelId[4] { PanelId.Loading, PanelId.Sea, PanelId.Main, PanelId.GiantFight };
        // this.popupViews = new BasePopupView[3] { PopupMoneyView.ins, PopupView.ins, PopupRewardView.ins };
    }

    /// <summary>
    /// 
    /// </summary>
    public bool OrOpenPanelB(PanelId id)
    {
        // if (SeaMgr.Instance.OrStop())
        // {
        //     return false;
        // }
        int len = groupB.Length;
        for (int i = 0; i < len; i++)
        {
            if (PanelMgr.Instance.HasPanel(groupB[i]))
            {
                return false;
            }
        }
        return true;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnCloseOtherPanel()
    {
        // Debug.Log("关闭界面");
        Dictionary<PanelId, BasePanel> panelViewDic = PanelMgr.Instance.GetPanelList();
        foreach (var item in panelViewDic.Values)
        {
            if (item.IsShow && Array.IndexOf(this.permanentGroup, item.panelId) == -1)
            {
                PanelMgr.Instance.HidePanel(item.panelId);
            }
        }
        this.OnCloseTips();
    }
    /// <summary>
    /// 提示
    /// </summary>
    private void OnCloseTips()
    {
        // int len = this.popupViews.Length;
        // BasePopupView view;
        // for (int i = 0; i < len; i++)
        // {
        //     view = this.popupViews[i];
        //     if (view != null && view.IsShow)
        //     {
        //         view.Hide();
        //     }
        // }
    }
}