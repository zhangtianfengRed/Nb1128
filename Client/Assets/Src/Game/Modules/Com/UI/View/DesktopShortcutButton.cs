using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main-screen entry for the add-to-desktop guide.
/// </summary>
public class DesktopShortcutButton : MonoBehaviour
{
    // Versioned keys discard the old test flag that incorrectly meant "guide opened".
    private const string AddedKey = "DesktopShortcut.Added.v2";
    private const string GuideSeenKey = "DesktopShortcut.GuideSeen.v2";
    public const int ShortcutRewardFragmentCount = 20;

    public static event Action OnAdded;
    [SerializeField] private Button button;
    [SerializeField] private GameObject redDot;

    public static bool IsAdded => PlayerPrefs.GetInt(AddedKey, 0) == 1;
    private static bool IsGuideSeen => PlayerPrefs.GetInt(GuideSeenKey, 0) == 1;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (redDot == null) redDot = transform.Find("Red")?.gameObject;
    }

    private void OnEnable()
    {
        // This entry requires P8 AddShortcut, not enrolled by the independent Nao app.
        if (AdBuildRuntimeConfig.IsNaoProduct)
        {
            gameObject.SetActive(false);
            return;
        }
        if (button != null)
        {
            button.onClick.RemoveListener(OpenTask);
            button.onClick.AddListener(OpenTask);
        }
        OnAdded -= RefreshRedDot;
        OnAdded += RefreshRedDot;
        RefreshRedDot();
    }

    private void OnDisable()
    {
        if (button != null) button.onClick.RemoveListener(OpenTask);
        OnAdded -= RefreshRedDot;
    }

    private void OpenTask()
    {
        // Opening the guide hides the notification, but does not claim that the shortcut exists.
        MarkGuideSeen();
        DesktopShortcutTaskContext.OpenNextPanelAsDesktopTask();
        PanelOpen.DesktopShortcutTask();
    }

    public static void MarkGuideSeen()
    {
        PlayerPrefs.SetInt(GuideSeenKey, 1);
        PlayerPrefs.Save();
        RefreshAllRedDots();
    }

    public static void MarkAdded()
    {
        PlayerPrefs.SetInt(AddedKey, 1);
        PlayerPrefs.SetInt(GuideSeenKey, 1);
        PlayerPrefs.Save();
        OnAdded?.Invoke();
        RefreshAllRedDots();
    }

    /// <summary>
    /// 平台确认添加桌面后发放一次奖励。每一份碎片都从真实已解锁英雄池独立随机，
    /// 再按道具 id 聚合后交给通用奖励弹窗展示。
    /// </summary>
    public static bool TryGrantShortcutReward(out List<PopupData.ItemStack> grantedItems, out string error)
    {
        grantedItems = null;
        error = null;

        if (IsAdded)
        {
            error = "奖励已领取";
            return false;
        }

        if (PlayerMgr.Instance == null || PropMgr.Instance == null)
        {
            error = "奖励服务暂不可用";
            return false;
        }

        int[] pool = PlayerMgr.Instance.GetUnlockedHeroFragmentIdArray();
        if (pool == null || pool.Length == 0)
        {
            error = "暂无已拥有英雄，无法发放随机英雄碎片";
            return false;
        }

        Dictionary<int, int> counts = new Dictionary<int, int>();
        for (int i = 0; i < ShortcutRewardFragmentCount; i++)
        {
            // NumberUtils / Unity int Random.Range 的上界为排他值，pool.Length 才能覆盖最后一位英雄。
            int fragmentId = pool[NumberUtils.GetRange(0, pool.Length)];
            if (fragmentId <= 0)
            {
                error = "英雄碎片奖励数据无效";
                return false;
            }

            counts.TryGetValue(fragmentId, out int currentCount);
            counts[fragmentId] = currentCount + 1;
        }

        List<PopupData.ItemStack> requestedItems = new List<PopupData.ItemStack>(counts.Count);
        foreach (KeyValuePair<int, int> pair in counts)
        {
            requestedItems.Add(new PopupData.ItemStack(pair.Key, pair.Value));
        }

        grantedItems = PropMgr.Instance.OnChangeItemsCollectGains(requestedItems);
        int grantedCount = 0;
        if (grantedItems != null)
        {
            for (int i = 0; i < grantedItems.Count; i++)
            {
                grantedCount += grantedItems[i].num;
            }
        }
        if (grantedCount != ShortcutRewardFragmentCount)
        {
            Debug.LogWarning($"[DesktopShortcutButton] 添加桌面奖励未完整发放。expected={ShortcutRewardFragmentCount} actual={grantedCount}");
            grantedItems = null;
            error = "奖励发放失败，请稍后重试";
            return false;
        }

        // 仅在 20 个碎片全部写入背包后持久化完成状态，失败/空池可再次尝试。
        MarkAdded();
        return true;
    }

    private static void RefreshAllRedDots()
    {
        foreach (DesktopShortcutButton item in Resources.FindObjectsOfTypeAll<DesktopShortcutButton>())
        {
            if (item != null && item.gameObject.scene.IsValid()) item.RefreshRedDot();
        }
    }

    private void RefreshRedDot()
    {
        if (redDot != null) redDot.SetActive(!IsGuideSeen);
    }
}

/// <summary>
/// Passes desktop-task mode to the existing task popup.
/// </summary>
public static class DesktopShortcutTaskContext
{
    private static bool openAsDesktopTask;

    public static void OpenNextPanelAsDesktopTask() => openAsDesktopTask = true;

    public static bool ConsumeDesktopTaskFlag()
    {
        bool result = openAsDesktopTask;
        openAsDesktopTask = false;
        return result;
    }
}
