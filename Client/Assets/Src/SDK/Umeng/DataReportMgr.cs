using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// 数据上报管理器
/// 统一管理友盟等数据上报服务
/// </summary>
public class DataReportMgr : BaseMgr<DataReportMgr>, IMgr
{
    private IDataReportSystem _dataReportSystem;
    private bool _isInitialized = false;
    private UmengConfig _umengConfig;
    private readonly Queue<PendingEvent> _pendingEvents = new Queue<PendingEvent>(32);
    private bool _warnedQueued = false;
    private string _currentPlayerId = string.Empty;
    private bool _sessionLoginReported = false;
    private bool _sessionLogoutReported = false;
    private string _activeLevelId = string.Empty;
    private float _activeLevelStartRealtime = -1f;
    private bool _activeLevelSession = false;
    private bool _activeLevelReported = false;

    // These products have not supplied Umeng credentials. Do not borrow another
    // product's default app key or queue events for a later accidental flush.
    // DataNexus uses TencentAdsMgr independently and is not affected.
    private static bool AnalyticsDisabledForProduct =>
        IsUmengOptOutApp(AdBuildRuntimeConfig.GetWeChatAppId()) ||
        IsUmengOptOutApp(AdBuildRuntimeConfig.GetAppId());

    private static bool IsUmengOptOutApp(string appId) =>
        AdBuildRuntimeConfig.IsNaoApp(appId) ||
        AdBuildRuntimeConfig.IsNewIndependentWeChatApp(appId) ||
        string.Equals(appId, "wx1e40d5c4672b1012", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(appId, "wxa0fa3d9adafd5eea", StringComparison.OrdinalIgnoreCase);

    private struct PendingEvent
    {
        public string EventName;
        public string PropsJson;
    }

    /// <summary>
    /// 检查是否已初始化
    /// </summary>
    public bool IsInitialized()
    {
        return _isInitialized;
    }

    public override void Init()
    {
        if (AnalyticsDisabledForProduct) return;
        // 默认使用友盟（幂等：避免重复 Init 时替换对象）
        if (_dataReportSystem == null)
        {
            _dataReportSystem = new UMeng();
        }
    }

    public override void InitData()
    {
        if (AnalyticsDisabledForProduct) return;
        // 防止重复初始化
        if (_isInitialized)
        {
            Debug.LogWarning("[DataReportMgr] InitData: 友盟已初始化，跳过重复初始化");
            return;
        }

        // 自动初始化友盟（根据平台自动选择AppKey和ChannelId）
        // 开发期开启 debug，有助于在抖音/微信真机看到 SDK 的网络请求失败原因（例如域名白名单）
        InitUmengWithDefault(debug: false);
    }

    /// <summary>
    /// 确保已完成初始化（用于 Loading 等极早期阶段）。
    /// </summary>
    public void EnsureInitialized(bool debug = false)
    {
        if (AnalyticsDisabledForProduct) return;
        if (_isInitialized) return;
        if (_dataReportSystem == null) Init();
        if (_isInitialized) return;
        InitUmengWithDefault(debug);
    }

    /// <summary>
    /// 初始化友盟上报
    /// </summary>
    /// <param name="config">友盟配置</param>
    /// <param name="debug">是否开启调试模式</param>
    public void InitUmeng(UmengConfig config, bool debug = false)
    {
        if (AnalyticsDisabledForProduct) return;
        // 防止重复初始化
        if (_isInitialized)
        {
            Debug.LogWarning("[DataReportMgr] 友盟已初始化，跳过重复初始化");
            return;
        }

        _umengConfig = config;
        
        // 如果未指定AppKey，自动根据平台获取
        if (string.IsNullOrEmpty(_umengConfig.AppKey))
        {
            _umengConfig.AppKey = GetDefaultAppKey();
        }
        
        // 如果未指定渠道ID，自动根据平台获取
        if (string.IsNullOrEmpty(_umengConfig.ChannelId))
        {
            _umengConfig.ChannelId = GetDefaultChannelId();
        }
        
        if (_dataReportSystem != null && !string.IsNullOrEmpty(_umengConfig.AppKey))
        {
            _dataReportSystem.Init(_umengConfig.AppKey, debug);
            _isInitialized = true;
            Debug.Log($"[DataReportMgr] 友盟初始化成功，AppKey: {_umengConfig.AppKey}, ChannelId: {_umengConfig.ChannelId}");

            FlushPendingEvents();
        }
        else if (string.IsNullOrEmpty(_umengConfig.AppKey))
        {
            Debug.LogWarning("[DataReportMgr] 友盟AppKey为空，初始化失败");
        }
    }

    /// <summary>
    /// 根据当前平台自动获取默认渠道ID
    /// </summary>
    private string GetDefaultChannelId()
    {
#if DOUYIN_MINIGAME
        return "douyin";
#elif WECHAT_MINIGAME || WEIXINMINIGAME
        return "wechat";
#else
        return "default";
#endif
    }

    /// <summary>
    /// 根据当前平台自动获取默认友盟AppKey
    /// </summary>
    private string GetDefaultAppKey()
    {
#if DOUYIN_MINIGAME
        return "698c35a09a7f3764886035b9";  // 抖音友盟ID
#elif WECHAT_MINIGAME || WEIXINMINIGAME
        return "698c34a76f259537c7581937";  // 微信友盟ID
#else
        return string.Empty;  // Editor或其他平台需要手动配置
#endif
    }

    /// <summary>
    /// 使用默认配置初始化友盟（根据平台自动选择AppKey和ChannelId）
    /// </summary>
    /// <param name="debug">是否开启调试模式</param>
    public void InitUmengWithDefault(bool debug = false)
    {
        if (AnalyticsDisabledForProduct) return;
        var config = new UmengConfig
        {
            AppKey = GetDefaultAppKey(),
            ChannelId = GetDefaultChannelId()
        };
        
        if (string.IsNullOrEmpty(config.AppKey))
        {
            Debug.LogWarning("[DataReportMgr] 当前平台未配置默认AppKey，请使用 InitUmeng 手动指定");
            return;
        }
        
        InitUmeng(config, debug);
    }

    /// <summary>
    /// 上报事件（使用事件名称和JSON参数字符串）
    /// </summary>
    /// <param name="eventName">事件名称</param>
    /// <param name="properties">事件属性字典</param>
    public void TrackEvent(string eventName, Dictionary<string, object> properties = null)
    {
        if (AnalyticsDisabledForProduct) return;
        string propsJson = string.Empty;
        if (properties != null && properties.Count > 0)
        {
            try
            {
                // 使用 Newtonsoft.Json 序列化字典
                propsJson = JsonConvert.SerializeObject(properties);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[DataReportMgr] JSON序列化失败: {e.Message}");
                propsJson = "{}";
            }
        }

        TrackEvent(eventName, propsJson);
    }

    /// <summary>
    /// 上报事件（使用事件名称和JSON字符串）
    /// </summary>
    /// <param name="eventName">事件名称</param>
    /// <param name="propsJson">事件属性JSON字符串</param>
    public void TrackEvent(string eventName, string propsJson)
    {
        if (AnalyticsDisabledForProduct) return;
        string finalPropsJson = NormalizePropsJsonWithStandardTime(propsJson);

#if UNITY_EDITOR
        DataReportDebug.Add(
            _isInitialized ? DataReportDebug.StateDispatch : DataReportDebug.StateQueued,
            eventName,
            finalPropsJson);
#endif

        if (string.IsNullOrEmpty(eventName)) return;

        // 保证所有上报发生在初始化之后：未初始化时先入队，初始化成功后统一 flush
        if (!_isInitialized)
        {
            EnqueuePending(eventName, finalPropsJson);
            return;
        }

        _dataReportSystem?.TrackEvent(eventName, finalPropsJson);
    }

    /// <summary>
    /// 上报事件（使用事件名称和单个属性）
    /// </summary>
    /// <param name="eventName">事件名称</param>
    /// <param name="key">属性键</param>
    /// <param name="value">属性值</param>
    public void TrackEvent(string eventName, string key, object value)
    {
        if (AnalyticsDisabledForProduct) return;
        var props = new Dictionary<string, object> { { key, value } };
        TrackEvent(eventName, props);
    }

    private void EnqueuePending(string eventName, string propsJson)
    {
        // 入队时不刷屏 warning，只提示一次（便于定位“早于初始化的上报”）
        if (!_warnedQueued)
        {
            _warnedQueued = true;
            Debug.LogWarning("[DataReportMgr] 检测到上报早于初始化，事件将进入队列并在初始化完成后自动补发");
        }

        // 队列限长，避免极端情况下无限增长（默认保留最近 200 条）
        const int MAX = 200;
        while (_pendingEvents.Count >= MAX)
        {
            _pendingEvents.Dequeue();
        }
        _pendingEvents.Enqueue(new PendingEvent { EventName = eventName, PropsJson = propsJson ?? string.Empty });
    }

    private static string NormalizePropsJsonWithStandardTime(string propsJson)
    {
        JObject props = ParsePropsObject(propsJson);
        AppendStandardTimeFields(props);
        return props.ToString(Formatting.None);
    }

    private static JObject ParsePropsObject(string propsJson)
    {
        if (string.IsNullOrWhiteSpace(propsJson))
        {
            return new JObject();
        }

        try
        {
            JToken token = JToken.Parse(propsJson);
            if (token.Type == JTokenType.Object)
            {
                return (JObject)token;
            }

            Debug.LogWarning($"[DataReportMgr] TrackEvent props is not a JSON object, Date/Time will be appended on an empty payload. props={propsJson}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[DataReportMgr] TrackEvent props parse failed, Date/Time will be appended on an empty payload. err={e.Message}");
        }

        return new JObject();
    }

    private static void AppendStandardTimeFields(JObject props)
    {
        DateTime now = DateTime.Now;
        if (props.Property("Date") == null)
        {
            props["Date"] = now.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        }

        if (props.Property("Time") == null)
        {
            props["Time"] = now.ToString("HH/mm/ss", CultureInfo.InvariantCulture);
        }
    }

    private void FlushPendingEvents()
    {
        if (!_isInitialized) return;
        if (_pendingEvents.Count <= 0) return;

        int n = _pendingEvents.Count;
        while (_pendingEvents.Count > 0)
        {
            var e = _pendingEvents.Dequeue();
            if (!string.IsNullOrEmpty(e.EventName))
            {
                _dataReportSystem?.TrackEvent(e.EventName, e.PropsJson);
            }
        }

        Debug.Log($"[DataReportMgr] 已补发初始化前缓存事件: {n} 条");
    }

    public void SetCurrentPlayerId(string playerId)
    {
        if (AnalyticsDisabledForProduct) return;
        if (string.IsNullOrEmpty(playerId))
        {
            Debug.LogWarning("[DataReportMgr] SetCurrentPlayerId ignored: playerId is empty.");
            return;
        }

        _currentPlayerId = playerId;
        if (!_sessionLoginReported)
        {
            TrackLoginFlow(1);
        }
    }

    public void TrackLoginFlow(int status)
    {
        if (AnalyticsDisabledForProduct) return;
        if (status == 1)
        {
            if (_sessionLoginReported)
            {
                return;
            }
        }
        else if (status == 2)
        {
            if (_sessionLogoutReported)
            {
                return;
            }
        }
        else
        {
            Debug.LogWarning($"[DataReportMgr] TrackLoginFlow ignored: unsupported status={status}");
            return;
        }

        if (string.IsNullOrEmpty(_currentPlayerId))
        {
            Debug.LogWarning($"[DataReportMgr] TrackLoginFlow skipped: PlayerId unavailable. status={status}");
            return;
        }

        Dictionary<string, object> props = new Dictionary<string, object>
        {
            { "PlayerId", _currentPlayerId },
            { "Status", status }
        };
        TrackEvent("LoginFlow", props);

        if (status == 1)
        {
            _sessionLoginReported = true;
        }
        else
        {
            _sessionLogoutReported = true;
        }
    }

    public void BeginLevelSession(LevelRef levelRef)
    {
        if (AnalyticsDisabledForProduct) return;
        _activeLevelId = levelRef != null ? levelRef.id.ToString() : string.Empty;
        _activeLevelStartRealtime = Time.realtimeSinceStartup;
        _activeLevelReported = false;
        _activeLevelSession = !string.IsNullOrEmpty(_activeLevelId);
    }

    public void TrackLevelEndFlow(EFightBalanceType type)
    {
        if (AnalyticsDisabledForProduct) return;
        if (!_activeLevelSession || _activeLevelReported)
        {
            return;
        }

        try
        {
            if (string.IsNullOrEmpty(_currentPlayerId))
            {
                Debug.LogWarning("[DataReportMgr] TrackLevelEndFlow skipped: PlayerId unavailable.");
                return;
            }

            if (string.IsNullOrEmpty(_activeLevelId))
            {
                Debug.LogWarning("[DataReportMgr] TrackLevelEndFlow skipped: LevelId unavailable.");
                return;
            }

            int status = MapLevelEndStatus(type);
            int rankPt = GetCurrentRankPoint();
            int rankChange = status == 3 ? 0 : GetRankChange();

            Dictionary<string, object> props = new Dictionary<string, object>
            {
                { "LevelId", _activeLevelId },
                { "PlayerId", _currentPlayerId },
                { "Status", status },
                { "Duration", GetLevelDurationSeconds() },
                { "Round", GetCurrentRoundCount() },
                { "PlayerBaseHp", GetBaseHp(ERoleCamp.A) },
                { "EnemyBaseHp", GetBaseHp(ERoleCamp.B) },
                { "RankChange", rankChange },
                { "RankPt", status == 3 ? rankPt : Mathf.Max(0, rankPt + rankChange) }
            };

            TrackEvent("LevelEndFlow", props);
            _activeLevelReported = true;
        }
        finally
        {
            ClearLevelSession();
        }
    }

    public void TrackInterruptedLevelEndOnQuit()
    {
        if (AnalyticsDisabledForProduct) return;
        if (!_activeLevelSession || _activeLevelReported)
        {
            return;
        }

        try
        {
            if (string.IsNullOrEmpty(_currentPlayerId))
            {
                Debug.LogWarning("[DataReportMgr] TrackInterruptedLevelEndOnQuit skipped: PlayerId unavailable.");
                return;
            }

            if (string.IsNullOrEmpty(_activeLevelId))
            {
                Debug.LogWarning("[DataReportMgr] TrackInterruptedLevelEndOnQuit skipped: LevelId unavailable.");
                return;
            }

            Dictionary<string, object> props = new Dictionary<string, object>
            {
                { "LevelId", _activeLevelId },
                { "PlayerId", _currentPlayerId },
                { "Status", 3 },
                { "Duration", GetLevelDurationSeconds() },
                { "Round", GetCurrentRoundCount() },
                { "PlayerBaseHp", GetBaseHp(ERoleCamp.A) },
                { "EnemyBaseHp", GetBaseHp(ERoleCamp.B) },
                { "RankChange", 0 },
                { "RankPt", GetCurrentRankPoint() }
            };

            TrackEvent("LevelEndFlow", props);
            _activeLevelReported = true;
        }
        finally
        {
            ClearLevelSession();
        }
    }

    private static int MapLevelEndStatus(EFightBalanceType type)
    {
        switch (type)
        {
            case EFightBalanceType.Win:
                return 1;
            case EFightBalanceType.Fail:
                return 2;
            case EFightBalanceType.Out:
            default:
                return 3;
        }
    }

    private int GetLevelDurationSeconds()
    {
        if (_activeLevelStartRealtime < 0f)
        {
            return 0;
        }

        return Mathf.Max(0, Mathf.RoundToInt(Time.realtimeSinceStartup - _activeLevelStartRealtime));
    }

    private static int GetCurrentRoundCount()
    {
        try
        {
            if (FightMgr.Instance != null &&
                FightMgr.Instance.data != null &&
                FightMgr.Instance.data.enemyData != null)
            {
                return Mathf.Max(0, FightMgr.Instance.data.enemyData.choiceNums);
            }
        }
        catch
        {
        }

        return 0;
    }

    private static int GetBaseHp(ERoleCamp camp)
    {
        try
        {
            if (FightMgr.Instance == null || FightMgr.Instance.data == null)
            {
                return 0;
            }

            BaseHome home = camp == ERoleCamp.A ? FightMgr.Instance.data.homeA : FightMgr.Instance.data.homeB;
            if (home == null || home.LifeData == null)
            {
                return 0;
            }

            return Mathf.Max(0, Mathf.RoundToInt(home.LifeData.currHP));
        }
        catch
        {
            return 0;
        }
    }

    private static int GetRankChange()
    {
        try
        {
            if (FightMgr.Instance != null &&
                FightMgr.Instance.data != null &&
                FightMgr.Instance.data.fightStatisticsDate != null &&
                FightMgr.Instance.data.fightStatisticsDate.score != null)
            {
                return FightMgr.Instance.data.fightStatisticsDate.score.num;
            }
        }
        catch
        {
        }

        return 0;
    }

    private static int GetCurrentRankPoint()
    {
        try
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                return Mathf.Max(0, PlayerMgr.Instance.vo.Score);
            }
        }
        catch
        {
        }

        return 0;
    }

    private void ClearLevelSession()
    {
        _activeLevelId = string.Empty;
        _activeLevelStartRealtime = -1f;
        _activeLevelSession = false;
        _activeLevelReported = false;
    }

}
