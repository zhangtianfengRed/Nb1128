using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-03-28 15:44
/// </summary>
public class BasePlatformsSDK
{
    //
    public string name = "BasePlatformsSDK";
    
    public virtual void Init()
    {
        
    }
    public virtual void Init(Action<bool, bool> onConsentGiven)
    {
        Debug.Log("SDK Init");
#if UNITY_EDITOR
        // Editor 下：模拟记录（不真实调用 P8SDK，只记录“业务将要上报的参数”）
        P8ReportDebug.Add("MockP8SDK.Init", "{}");
#endif
    }
    public virtual void OnGameStarted(int levelNumber, Dictionary<string, object> eventProperties = null)
    {
#if UNITY_EDITOR
        P8ReportDebug.Add("MockP8SDK.LevelUpgrade", P8ReportDebug.ToJsonLike(
            ("level", levelNumber.ToString()),
            ("level_status", "0")
        ));
#endif
    }

    public virtual void OnGameFinished(bool levelComplete, float score, int levelNumber, Dictionary<string, object> eventProperties = null)
    {
#if UNITY_EDITOR
        P8ReportDebug.Add("MockP8SDK.LevelUpgrade", P8ReportDebug.ToJsonLike(
            ("level", levelNumber.ToString()),
            ("level_status", levelComplete ? "1" : "2")
        ));
#endif
    }

    /// <summary>
    /// 广告行为上报（默认空实现；由具体平台 SDK 覆盖实现）。
    /// status 约定：
    /// - "0" 点击
    /// - "1" 观看成功（banner 点击也算成功）
    /// </summary>
    public virtual void ReportAd(string adSlot, string adUnitId, string type, string status, string adPosition = "")
    {
#if UNITY_EDITOR
        // 非战斗广告：Editor 下也做模拟记录，level 默认用“已通关进度/角色等级”逻辑（和 P8PlatformsSDK 一致）
        string lvl = ResolveProgressLevel();
        P8ReportDebug.Add("MockP8SDK.RewardedAdLog", P8ReportDebug.ToJsonLike(
            ("sid", "1"),
            ("roleid", ResolveRoleId()),
            ("rolename", ResolveRoleName()),
            ("level", lvl),
            ("ad_slot", string.IsNullOrEmpty(adSlot) ? "unknown" : adSlot),
            ("ad_unit_id", adUnitId ?? ""),
            ("type", type ?? ""),
            ("status", status ?? ""),
            ("ad_positon", adPosition ?? "")
        ));
#endif
    }

    /// <summary>
    /// 广告行为上报（可指定“当前关卡号”作为 level 字段）。
    /// - 非战斗广告：可传 0，沿用默认的 d.level（角色进度）
    /// - 战斗内广告：传当前关卡号，要求 level=当前关卡
    /// </summary>
    public virtual void ReportAdWithLevel(string adSlot, string adUnitId, string type, string status, int reportLevelNumber, string adPosition = "")
    {
#if UNITY_EDITOR
        // Editor 下：模拟记录。若传入战斗关卡号，则 level 使用当前关卡号，否则使用“进度等级”。
        string lvl = reportLevelNumber > 0 ? reportLevelNumber.ToString() : ResolveProgressLevel();
        P8ReportDebug.Add("MockP8SDK.RewardedAdLog", P8ReportDebug.ToJsonLike(
            ("sid", "1"),
            ("roleid", ResolveRoleId()),
            ("rolename", ResolveRoleName()),
            ("level", lvl),
            ("ad_slot", string.IsNullOrEmpty(adSlot) ? "unknown" : adSlot),
            ("ad_unit_id", adUnitId ?? ""),
            ("type", type ?? ""),
            ("status", status ?? ""),
            ("ad_positon", adPosition ?? "")
        ));
#else
        // 默认实现：忽略 reportLevelNumber，保持兼容
        this.ReportAd(adSlot, adUnitId, type, status, adPosition);
#endif
    }

#if UNITY_EDITOR
    private static string ResolveRoleId()
    {
        return SystemInfo.deviceUniqueIdentifier ?? "";
    }

    private static string ResolveRoleName()
    {
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null && !string.IsNullOrEmpty(PlayerMgr.Instance.vo.Name))
            {
                return PlayerMgr.Instance.vo.Name;
            }
        }
        catch { }
        return "玩家";
    }

    private static string ResolveProgressLevel()
    {
        try
        {
            if (LevelMgr.Instance != null)
            {
                return LevelMgr.Instance.GetPassLevelLv().ToString();
            }
        }
        catch { }
        return "0";
    }
#endif

}