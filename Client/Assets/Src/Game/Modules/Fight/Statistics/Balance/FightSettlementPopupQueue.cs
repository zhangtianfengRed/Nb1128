using UnityEngine;

/// <summary>
/// 战斗结算后弹窗串行队列（避免界面层叠）：
/// 当前用于：通关奖励 PopupRewardView 在“兵种解锁面板”之后再弹出。
/// </summary>
public static class FightSettlementPopupQueue
{
    private static PopupData s_pendingPassReward;

    public static void SetPendingPassReward(PopupData pd)
    {
        s_pendingPassReward = pd;
        TryShow();
    }

    public static void NotifyMainRewardEffectClosed()
    {
        TryShow();
    }

    public static void NotifyUnlockSoliderClosed()
    {
        TryShow();
    }

    private static bool IsPanelShowing(PanelId id)
    {
        return PanelMgr.Instance != null && PanelMgr.Instance.HasPanel(id);
    }

    public static void TryShow()
    {
        if (s_pendingPassReward == null)
        {
            return;
        }

        // 规则：避免与“奖励飞行动画”和“解锁士兵面板”层叠
        if (IsPanelShowing(PanelId.MainRewardEffect)) return;
        if (IsPanelShowing(PanelId.UnlockSolider)) return;

        try
        {
            PopupRewardView.ShowView(s_pendingPassReward);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightSettlementPopupQueue] Show pass reward popup failed: {e}");
        }
        finally
        {
            s_pendingPassReward = null;
        }
    }
}

