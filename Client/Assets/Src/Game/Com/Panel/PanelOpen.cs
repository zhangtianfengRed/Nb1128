using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 打开界面
/// 长工
/// 2022-08-23 11:26
/// </summary>
public class PanelOpen
{
    public static void Main()
    {
        PanelMgr.Instance.ShowPanel<MainPanel>(PanelId.Main);
    }
    public static void GM()
    {
        if (!PlatformFeatureGate.IsGMEnabled()) return;
        PanelMgr.Instance.ShowPanel<GMPanel>(PanelId.GM);
    }
    public static void Fight()
    {
        // 进入战斗：释放主界面资源（B 路线，降低战斗内内存）
        MainUIResourceReleaser.UnloadForFight();
        PanelMgr.Instance.ShowPanel<FightPanel>(PanelId.Fight);
    }
    public static void FightFail()
    {
        PanelMgr.Instance.ShowPanel<FightFailPanel>(PanelId.FightFail);
    }
    public static void FightWin()
    {
        PanelMgr.Instance.ShowPanel<FightWinPanel>(PanelId.FightWin);
    }
    public static void FightReword()
    {
        PanelMgr.Instance.ShowPanel<FightRewordPanel>(PanelId.FightReword);
    }
    public static void FightBalance(EFightBalanceType type)
    {
        PanelMgr.Instance.ShowPanel<FightBalancePanel>(PanelId.FightBalance, type);
    }
    public static void ThreeChoice()
    {
        SoliderInfoOverlay.HideIfOpen();
        PanelMgr.Instance.ShowPanel<ThreeChoicePanel>(PanelId.ThreeChoice);
    }
    public static void RoundRecruit()
    {
        PanelMgr.Instance.ShowPanel<RoundRecruitPanel>(PanelId.RoundRecruit);
    }
    public static void FightSeting()
    {
        PanelMgr.Instance.ShowPanel<FightSetingPanel>(PanelId.FightSeting);
    }
    public static void SetUp()
    {
        PanelMgr.Instance.ShowPanel<SetUpPanel>(PanelId.SetUp);
    }
    public static void PropList(Dictionary<int, BasePropListItemData> val)
    {
        PanelMgr.Instance.ShowPanel<PropListPanel>(PanelId.PropList, val);
    }
    public static void FightPVPLoading()
    {
        PanelMgr.Instance.ShowPanel<FightPVPLoadingPanel>(PanelId.FightPVPLoading);
    }
    public static void MainRewardEffect()
    {
        PanelMgr.Instance.ShowPanel<MainRewardEffectPanel>(PanelId.MainRewardEffect);
    }
    public static void MainUnlockSolider(List<SoliderRef> refs)
    {
        PanelMgr.Instance.ShowPanel<MainUnlockSoliderPanel>(PanelId.UnlockSolider, refs);
    }
    public static void DouyinSidebarTask()
    {
        if (!DouyinSDKMgr.IsSidebarPlatformEnabled) return;
        PanelMgr.Instance.ShowPanel<DouyinSidebarTaskPanel>(PanelId.DouyinSidebarTask);
    }

    public static void DesktopShortcutTask()
    {
        PanelMgr.Instance.ShowPanel<DesktopShortcutTaskPanel>(PanelId.DesktopShortcutTask);
    }

    public static void GemSelect(GemSelectOpenArgs args)
    {
        PanelMgr.Instance.ShowPanel<GemSelectPanel>(PanelId.GemSelect, args);
    }

    public static void Bag()
    {
        PanelMgr.Instance.ShowPanel<BagPanel>(PanelId.Bag);
    }

    public static void GemWash()
    {
        PanelMgr.Instance.ShowPanel<GemWashPanel>(PanelId.GemWash);
    }

    public static void GemSynth()
    {
        PanelMgr.Instance.ShowPanel<GemSynthPanel>(PanelId.GemSynth);
    }

    public static async void BagAsync()
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<BagPanel>(PanelId.Bag);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    public static async void GemWashAsync()
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<GemWashPanel>(PanelId.GemWash);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    public static async void GemSynthAsync()
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<GemSynthPanel>(PanelId.GemSynth);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    public static async void GemSelectAsync(GemSelectOpenArgs args)
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<GemSelectPanel>(PanelId.GemSelect, args);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    public static async void RoundRecruitAsync()
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<RoundRecruitPanel>(PanelId.RoundRecruit);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }

    /// <summary>编辑队伍（changeSoliderUI）：打开即进入候选池编辑态，退出时由按钮决定保存与否。</summary>
    public static async void ChangeSolider()
    {
        FullScreenLoadingOverlay.Show("加载中...");
        try
        {
            await PanelMgr.Instance.ShowPanelAsync<ChangeSoliderPanel>(PanelId.ChangeSolider);
        }
        finally
        {
            FullScreenLoadingOverlay.Hide();
        }
    }
}
