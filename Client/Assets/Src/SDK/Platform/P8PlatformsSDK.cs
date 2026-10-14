#if DOUYIN_MINIGAME || WECHAT_MINIGAME
using System;
using System.Collections;
using UnityEngine;
using P8SDKTT;

#if DOUYIN_MINIGAME
using TTSDK;
#endif

/// <summary>
/// P8 平台 SDK 接入（强类型、无反射）：
/// - 登录：P8SDK.Login
/// - 登录行为上报：P8SDK.PushLoginData
/// - 新创角色上报：P8SDK.SignLog（首次通关视为角色创建完成）
/// - 角色升级上报：P8SDK.UpgradeRecord（通关视为升级）
/// - 关卡进出上报：P8SDK.LevelUpgrade
/// </summary>
public class P8PlatformsSDK : BasePlatformsSDK
{
    private const string ROLE_CREATED_REPORTED_KEY = "P8.RoleCreatedReported";
    private const float WAIT_GAME_DATA_TIMEOUT_SEC = 10f;

    private bool _enabled;
    private bool _deferredForFeedPreload;
    private bool _waitingForFeedLaunchDecision;
    private bool _p8LoginCalled;
    private bool _pushLoginDataCalled;
    private bool _signLogCalled;

    private string _p8Uid;
    private string _p8OpenId;

    public override void Init(Action<bool, bool> onConsentGiven)
    {
        // 业务侧需要这个回调继续往下走；P8SDK 本身的隐私授权若后续要接，再在这里扩展。
        onConsentGiven?.Invoke(true, true);

        _enabled = ShouldEnableP8();
        if (!_enabled)
        {
            Debug.Log("[P8PlatformsSDK] 非容器环境：已关闭 P8SDK 调用。");
            return;
        }

#if DOUYIN_MINIGAME
        // The host preloads a direct-play game before it is shown to a user.
        // Do not start P8 until the asynchronous TT launch scene/query has
        // been classified as normal launch or feed preload.
        if (DouyinSDKMgr.Instance != null && !DouyinSDKMgr.Instance.IsFeedLaunchOptionsReady)
        {
            _waitingForFeedLaunchDecision = true;
            DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady -= OnFeedLaunchOptionsReady;
            DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady += OnFeedLaunchOptionsReady;
            Debug.Log("[P8PlatformsSDK] Waiting for feed launch scene/query before starting P8.");
            return;
        }
#endif

        StartAfterFeedLaunchDecision();
    }

    private void OnFeedLaunchOptionsReady()
    {
        if (!_waitingForFeedLaunchDecision) return;
        _waitingForFeedLaunchDecision = false;
        DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady -= OnFeedLaunchOptionsReady;
        StartAfterFeedLaunchDecision();
    }

    private void StartAfterFeedLaunchDecision()
    {
        // Feed direct-play starts in an invisible preload state.  Do not login,
        // create user-side requests, or report data until FeedEnter is received.
        if (ShouldDeferForFeedPreload())
        {
            _deferredForFeedPreload = true;
            Debug.Log("[P8PlatformsSDK] Deferred P8 login during feed preload.");
            return;
        }

        CallP8LoginOnce();
        TryPushLoginDataOnce();
    }

    public void StartDeferredFeedSession()
    {
        if (!_enabled || !_deferredForFeedPreload) return;

        _deferredForFeedPreload = false;
        CallP8LoginOnce();
        TryPushLoginDataOnce();
    }

    public override void OnGameStarted(int levelNumber, System.Collections.Generic.Dictionary<string, object> eventProperties = null)
    {
        if (!_enabled) return;

        // 抖音直玩预加载阶段不创建用户、不请求 P8；等待 FeedEnter 后再开始业务会话。
        if (_deferredForFeedPreload) return;

        CallP8LoginOnce();
        // 关卡进出上报：进入
        LevelUpgrade(levelNumber, "0");
    }

    public override void OnGameFinished(bool levelComplete, float score, int levelNumber, System.Collections.Generic.Dictionary<string, object> eventProperties = null)
    {
        if (!_enabled) return;
        if (_deferredForFeedPreload) return;

        // 关卡进出上报：结束
        LevelUpgrade(levelNumber, levelComplete ? "1" : "2");

        if (levelComplete)
        {
            // 新创角色上报：首次通关（新手战斗关结束）视为角色创建完成
            TrySignLogOnce(levelNumber);

            // 角色升级上报：通关视为升级
            UpgradeRecord(levelNumber);
        }
    }

    public override void ReportAd(string adSlot, string adUnitId, string type, string status, string adPosition = "")
    {
        if (!_enabled) return;
        if (_deferredForFeedPreload) return;
        if (string.IsNullOrEmpty(adUnitId)) return;

        // 确保已触发登录（P8SDK 某些能力依赖 login/bridge ready）
        CallP8LoginOnce();

        var d = BuildCommonLoginData();
        if (string.IsNullOrEmpty(adSlot)) adSlot = "unknown";

        try
        {
            P8SDK.RewardedAdLog(new RewardedAdLogOption()
            {
                sid = d.sid,
                roleid = d.roleid,
                rolename = d.rolename,
                level = d.level,
                ad_slot = adSlot,
                ad_unit_id = adUnitId,
                type = type,
                status = status,
                ad_positon = adPosition ?? "",
                success = () => { },
                fail = e => P8SDK.Log($"[P8PlatformsSDK] RewardedAdLog fail. {e}"),
            });
        }
        catch (Exception e)
        {
            P8SDK.Log($"[P8PlatformsSDK] RewardedAdLog exception: {e.Message}");
        }
    }

    public override void ReportAdWithLevel(string adSlot, string adUnitId, string type, string status, int reportLevelNumber, string adPosition = "")
    {
        if (!_enabled) return;
        if (_deferredForFeedPreload) return;
        if (string.IsNullOrEmpty(adUnitId)) return;

        CallP8LoginOnce();

        var d = BuildCommonLoginData();
        if (string.IsNullOrEmpty(adSlot)) adSlot = "unknown";

        // 关键：战斗内广告要求 level=当前所在关卡号
        string levelStr = reportLevelNumber > 0 ? reportLevelNumber.ToString() : d.level;

#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.RewardedAdLog", P8ReportDebug.ToJsonLike(
            ("sid", d.sid),
            ("roleid", d.roleid),
            ("rolename", d.rolename),
            ("level", levelStr),
            ("ad_slot", adSlot),
            ("ad_unit_id", adUnitId),
            ("type", type),
            ("status", status),
            ("ad_positon", adPosition ?? "")
        ));
#endif
        try
        {
            P8SDK.RewardedAdLog(new RewardedAdLogOption()
            {
                sid = d.sid,
                roleid = d.roleid,
                rolename = d.rolename,
                level = levelStr,
                ad_slot = adSlot,
                ad_unit_id = adUnitId,
                type = type,
                status = status,
                ad_positon = adPosition ?? "",
                success = () => { },
                fail = e => P8SDK.Log($"[P8PlatformsSDK] RewardedAdLog fail. {e}"),
            });
        }
        catch (Exception e)
        {
            P8SDK.Log($"[P8PlatformsSDK] RewardedAdLog exception: {e.Message}");
        }
    }

    private bool ShouldEnableP8()
    {
        if (AdBuildRuntimeConfig.IsNaoProduct) return false;
        // P8SDK 走 WebGL JSBridge；非 WebGL 直接关闭
        if (Application.platform != RuntimePlatform.WebGLPlayer)
            return false;

#if DOUYIN_MINIGAME
        // 抖音：必须处于容器环境，否则很多 API 不可用
        return TT.InContainerEnv;
#elif WECHAT_MINIGAME
        // 微信：明确屏蔽 P8SDK 的所有调用（仅保留代码编译通过，不做任何登录/上报）。
        return false;
#else
        return false;
#endif
    }

    private static bool ShouldDeferForFeedPreload()
    {
#if DOUYIN_MINIGAME
        return DouyinSDKMgr.Instance != null
            && DouyinSDKMgr.Instance.IsFeedDirectPlayLaunch
            && !DouyinSDKMgr.Instance.IsFeedUserEntered;
#else
        return false;
#endif
    }

    private void CallP8LoginOnce()
    {
        if (_p8LoginCalled) return;
        _p8LoginCalled = true;

        P8SDK.Log("[P8PlatformsSDK] 调用 P8SDK.Login ...");
#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.Login", "{}");
#endif
        P8SDK.Login(new LoginOption()
        {
            success = OnP8LoginSuccess,
            fail = OnP8LoginFail,
        });
    }

    private void OnP8LoginSuccess(LoginResult res)
    {
        _p8Uid = res.uid;
        _p8OpenId = res.openid;
        PlatformUINodeVisibility.SetRuntimeAppId(res.appid);

        P8SDK.Log($"[P8PlatformsSDK] P8 Login success. uid={_p8Uid}, openid={_p8OpenId}");
        TryPushLoginDataOnce();
    }

    private void OnP8LoginFail(GeneralCallbackData err)
    {
        // 注意：某些错误需要“重启游戏”（参考旧版文档），这里先只打日志
        P8SDK.Log($"[P8PlatformsSDK] P8 Login fail. {err}");
    }

    private void TryPushLoginDataOnce()
    {
        if (_pushLoginDataCalled) return;
        _pushLoginDataCalled = true;

        // 业务侧 SDKMgr 是 MonoBehaviour，可用来跑协程
        if (SDKMgr.Instance != null)
        {
            SDKMgr.Instance.StartCoroutine(PushLoginDataWhenReady());
        }
        else
        {
            // 极端情况下找不到宿主：直接尝试上报（P8SDK 内部也会等待 Login）
            PushLoginData();
        }
    }

    private IEnumerator PushLoginDataWhenReady()
    {
        float start = Time.realtimeSinceStartup;
        while (!IsGameDataReady() && (Time.realtimeSinceStartup - start) < WAIT_GAME_DATA_TIMEOUT_SEC)
        {
            yield return null;
        }
        PushLoginData();
    }

    private void PushLoginData()
    {
        var d = BuildCommonLoginData();
        P8SDK.Log($"[P8PlatformsSDK] 调用 P8SDK.PushLoginData ... sid={d.sid}, roleid={d.roleid}, rolename={d.rolename}, level={d.level}");

#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.PushLoginData", P8ReportDebug.ToJsonLike(
            ("sid", d.sid),
            ("roleid", d.roleid),
            ("rolename", d.rolename),
            ("level", d.level),
            ("vip", d.vip),
            ("username", d.username),
            ("onlinetime", d.onlinetime)
        ));
#endif
        P8SDK.PushLoginData(new PushLoginDataOption()
        {
            sid = d.sid,
            roleid = d.roleid,
            rolename = d.rolename,
            level = d.level,
            vip = d.vip,
            oaid = d.oaid,
            username = d.username,
            onlinetime = d.onlinetime,
            success = () => P8SDK.Log("[P8PlatformsSDK] PushLoginData success."),
            fail = e => P8SDK.Log($"[P8PlatformsSDK] PushLoginData fail. {e}"),
        });
    }

    private void TrySignLogOnce(int levelNumber)
    {
        if (_signLogCalled) return;
        if (PlayerPrefs.GetInt(ROLE_CREATED_REPORTED_KEY, 0) == 1)
        {
            _signLogCalled = true;
            return;
        }

        _signLogCalled = true;

        var d = BuildCommonLoginData();
        // 新创角色上报里的 level：用当前通关关卡号（也可改成 d.level）
        string lvl = levelNumber.ToString();

        P8SDK.Log($"[P8PlatformsSDK] 调用 P8SDK.SignLog ... sid={d.sid}, roleid={d.roleid}, rolename={d.rolename}, level={lvl}");
#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.SignLog", P8ReportDebug.ToJsonLike(
            ("sid", d.sid),
            ("roleid", d.roleid),
            ("rolename", d.rolename),
            ("level", lvl)
        ));
#endif
        P8SDK.SignLog(new SignLogOption()
        {
            sid = d.sid,
            roleid = d.roleid,
            rolename = d.rolename,
            level = lvl,
            success = () =>
            {
                P8SDK.Log("[P8PlatformsSDK] SignLog success.");
                PlayerPrefs.SetInt(ROLE_CREATED_REPORTED_KEY, 1);
            },
            fail = e => P8SDK.Log($"[P8PlatformsSDK] SignLog fail. {e}"),
        });
    }

    private void UpgradeRecord(int levelNumber)
    {
        var d = BuildCommonLoginData();
        string lvl = levelNumber.ToString();
        P8SDK.Log($"[P8PlatformsSDK] 调用 P8SDK.UpgradeRecord ... sid={d.sid}, roleid={d.roleid}, rolename={d.rolename}, level={lvl}");

#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.UpgradeRecord", P8ReportDebug.ToJsonLike(
            ("sid", d.sid),
            ("roleid", d.roleid),
            ("rolename", d.rolename),
            ("level", lvl),
            ("vip", d.vip),
            ("onlinetime", d.onlinetime)
        ));
#endif
        P8SDK.UpgradeRecord(new UpgradeRecordOption()
        {
            sid = d.sid,
            roleid = d.roleid,
            rolename = d.rolename,
            level = lvl,
            vip = d.vip,
            onlinetime = d.onlinetime,
            oaid = d.oaid,
            success = () => P8SDK.Log("[P8PlatformsSDK] UpgradeRecord success."),
            fail = e => P8SDK.Log($"[P8PlatformsSDK] UpgradeRecord fail. {e}"),
        });
    }

    private void LevelUpgrade(int levelNumber, string levelStatus)
    {
        // level_status:
        // "0" 进入关卡
        // "1" 通关成功
        // "2" 通关失败
        // "3" 主动退出（需你们提供退出关卡的统一事件点再补）
#if UNITY_EDITOR
        P8ReportDebug.Add("P8SDK.LevelUpgrade", P8ReportDebug.ToJsonLike(
            ("level", levelNumber.ToString()),
            ("level_status", levelStatus)
        ));
#endif
        P8SDK.LevelUpgrade(new LevelUpgradeOption()
        {
            level = levelNumber.ToString(),
            level_status = levelStatus,
            success = () => { },
            fail = e => P8SDK.Log($"[P8PlatformsSDK] LevelUpgrade fail. level={levelNumber}, status={levelStatus}, err={e}"),
        });
    }

    private static bool IsGameDataReady()
    {
        return (LevelMgr.Instance != null && LevelMgr.Instance.vo != null) || (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null);
    }

    private CommonLoginData BuildCommonLoginData()
    {
        // sid：项目当前没有区服概念，先给固定值（可后续接配置）
        string sid = "1";

        // roleid：优先 P8 uid，兜底设备ID
        string roleid = !string.IsNullOrEmpty(_p8Uid) ? _p8Uid : (SystemInfo.deviceUniqueIdentifier ?? "");

        // rolename：项目目前没有独立“角色名”体系，先用账号/uid兜底（可后续改成 PlayerVO.Name）
        string rolename = "游客";
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null && !string.IsNullOrEmpty(PlayerMgr.Instance.vo.Name))
            {
                rolename = PlayerMgr.Instance.vo.Name;
            }
            else if (!string.IsNullOrEmpty(_p8Uid))
            {
                rolename = _p8Uid;
            }
        }
        catch { }

        // level：用已通关关卡等级作为“角色等级/进度”
        string level = "0";
        try
        {
            if (LevelMgr.Instance != null)
            {
                level = LevelMgr.Instance.GetPassLevelLv().ToString();
            }
        }
        catch { }

        // 在线时长（分钟）
        string onlinetime = "0";
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                onlinetime = Mathf.Max(0, PlayerMgr.Instance.vo.GameTime / 60).ToString();
            }
        }
        catch { }

        return new CommonLoginData()
        {
            sid = sid,
            roleid = roleid,
            rolename = rolename,
            level = level,
            vip = "0",
            // oaid：小游戏/非 Android WebGL 获取不到，按文档传空
            oaid = "",
            // username：先用 uid/openid 兜底（如后续有账号体系可替换）
            username = !string.IsNullOrEmpty(_p8Uid) ? _p8Uid : (_p8OpenId ?? ""),
            onlinetime = onlinetime,
        };
    }

    private struct CommonLoginData
    {
        public string sid;
        public string roleid;
        public string rolename;
        public string level;
        public string vip;
        public string oaid;
        public string username;
        public string onlinetime;
    }
}
#endif
