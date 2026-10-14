using System;
using UnityEngine;

/// <summary>
/// 战斗广告辅助类
/// 处理战斗中的广告逻辑，包括免广告券功能
/// 长工
/// 2025-01-XX
/// </summary>
public static class FightAdHelper
{
    /// <summary>
    /// 免广告券的ItemID
    /// </summary>
    private const int AD_FREE_TICKET_ITEM_ID = 4;

    public static int AdFreeTicketItemId => AD_FREE_TICKET_ITEM_ID;

    /// <summary>
    /// 检查是否在战斗中
    /// </summary>
    public static bool IsInFight()
    {
        return PanelMgr.Instance.HasPanel(PanelId.Fight);
    }

    /// <summary>
    /// 检查玩家是否有免广告券
    /// </summary>
    public static bool HasAdFreeTicket()
    {
        return PropMgr.Instance.HasItem(AD_FREE_TICKET_ITEM_ID, 1);
    }

    /// <summary>
    /// 获取免广告券数量
    /// </summary>
    public static int GetAdFreeTicketCount()
    {
        return PropMgr.Instance.GetItemNum(AD_FREE_TICKET_ITEM_ID);
    }

    /// <summary>
    /// 使用免广告券
    /// </summary>
    public static bool UseAdFreeTicket()
    {
        if (!HasAdFreeTicket())
        {
            return false;
        }
        PropMgr.Instance.OnChangeItemNum(AD_FREE_TICKET_ITEM_ID, -1);
        TencentAdsMgr.Instance.TrackAdFreeTicketUse();
        return true;
    }

    /// <summary>
    /// 战斗内广告：暂停战斗并返回“广告开始前是否已处于暂停”
    /// 说明：战斗倒计时/大部分逻辑依赖 Time.timeScale；广告期间需要冻结战斗。
    /// </summary>
    public static bool PauseFightForAd()
    {
        if (!IsInFight())
        {
            return false;
        }

        try
        {
            bool wasPaused = FightMgr.Instance != null && FightMgr.Instance.data != null && FightMgr.Instance.data.isPause;
            if (!wasPaused && FightMgr.Instance != null)
            {
                FightMgr.Instance.OnFightPause(true);
            }
            return wasPaused;
        }
        catch
        {
            // 兜底：不要因为暂停逻辑异常影响广告流程
            return false;
        }
    }

    /// <summary>
    /// 战斗内广告：按“广告开始前是否已暂停”恢复战斗
    /// </summary>
    public static void ResumeFightAfterAd(bool wasPausedBeforeAd)
    {
        if (!IsInFight())
        {
            return;
        }

        try
        {
            if (!wasPausedBeforeAd && FightMgr.Instance != null)
            {
                FightMgr.Instance.OnFightPause(false);
            }
        }
        catch
        {
            // ignore
        }
    }

    /// <summary>
    /// 在战斗中播放广告或使用免广告券
    /// 如果不在战斗中，直接播放广告
    /// 如果在战斗中且有免广告券，优先使用免广告券（如果没有弹窗）或添加到弹窗选项
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFailed">失败回调</param>
    /// <param name="showPopup">是否显示弹窗（如果为false，默认优先使用免广告券）</param>
    /// <param name="popupData">弹窗数据（如果showPopup为true，会添加免广告券选项）</param>
    public static void ShowFightAd(Action onSuccess, Action<string> onFailed = null, bool showPopup = false, PopupData popupData = null,
        AdMgr.AdBizSlot slot = AdMgr.AdBizSlot.FightRecruitRefresh, Func<bool> rewardWasApplied = null)
    {
        // 如果不在战斗中，直接播放广告
        if (!IsInFight())
        {
            AdMgr.Instance.ShowRewardedAd(slot, onSuccess, onFailed, rewardWasApplied);
            return;
        }

        // 在战斗中
        bool hasTicket = HasAdFreeTicket();
        
        // 如果没有弹窗，默认优先使用免广告券
        if (!showPopup)
        {
            if (hasTicket)
            {
                // 使用免广告券
                UseAdFreeTicket();
                onSuccess?.Invoke();
            }
            else
            {
                // 没有免广告券，播放广告
                AdMgr.Instance.ShowRewardedAd(slot, onSuccess, onFailed, rewardWasApplied);
            }
            return;
        }

        // 有弹窗的情况
        if (hasTicket && popupData != null)
        {
            // 添加免广告券按钮
            int ticketCount = GetAdFreeTicketCount();
            popupData.allStr = $"使用免广告券({ticketCount})";
            popupData.allHandler = () =>
            {
                if (UseAdFreeTicket())
                {
                    onSuccess?.Invoke();
                }
                else
                {
                    onFailed?.Invoke("免广告券不足");
                }
            };
        }
        
        // 原有的观看广告按钮保持不变
        // popupData.okHandler 应该已经设置为播放广告的逻辑
    }
}
