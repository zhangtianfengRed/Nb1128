using Unity.VisualScripting;
using UnityEngine;
using static FunctionUtils;
/// <summary>
/// 广告
/// 长工
/// 2022-08-05 20:45
/// </summary>
public class SDKMgr : MonoBehaviour
{
    //
    private SDKData data;
    private SDKVO vo;

    private static SDKMgr instance;
    public static SDKMgr Instance
    {
        get
        {
            // if (instance != null) return instance;
            // var gameObject = GameApp.Instance.mainCamera.gameObject;
            // instance = gameObject.GetComponent<SDKMgr>();
            return instance;
        }
    }
    // public LightGameCore Core => gameObject.GetComponent<LightGameCore>();
    // #if !LIGHTGAME_DEMO_ACCOUNT_DISABLE
    // public LightGameAccount Account => gameObject.GetComponent<LightGameAccount>();
    // #endif
    // public LightGameSDK.Ad.LightGameRewardAd RewardAd => gameObject.GetComponent<LightGameSDK.Ad.LightGameRewardAd>();
    // public LightGameSDK.Push.LightGamePush Push => gameObject.GetComponent<LightGameSDK.Push.LightGamePush>();
    // public LightGameRealName RealName => gameObject.GetComponent<LightGameRealName>();
    // public LightGameDeviceInfo DeviceInfo => gameObject.GetComponent<LightGameDeviceInfo>();
    // public LightGameServiceBase ServiceBase => gameObject.GetComponent<LightGameServiceBase>();
    // public LightGameDeviceAntiAddiction DeviceAntiAddiction => gameObject.GetComponent<LightGameDeviceAntiAddiction>();

    // public AdvertMgr()
    // {
    // }
    public Handler OnRealNameSuccessHandler;
    public SDKLogService logService;
    public BasePlatformsSDK sdk;

    private void Start()
    {
        if (SDKMgr.instance != null) return;
        SDKMgr.instance = this;
        this.Init();
    }
    public void Init()
    {
        Debug.Log("SDKMgr初始化");
#if DOUYIN_MINIGAME
        // 直玩场景会先预加载。先读取启动参数，避免 P8 SDK 在预加载阶段发起登录。
        DouyinSDKMgr.Instance?.RefreshFeedDirectPlayLaunch();
#endif
        this.logService = new SDKLogService();
        // this.vo = GameData.Instance.sdkVO;
        this.data = new SDKData();

        // if (this.vo.LvCosttime == "")
        //     this.vo.LvCosttime = DateUtils.GetCurrTimeSecond().ToString();
        // LGSDKCore.Init(lgInitSuccessInfo =>
        // {
        //     Debug.Log("deviceID = " + lgInitSuccessInfo.DeviceID + "--installID =  " + lgInitSuccessInfo.InstallID +
        //           "--ssID = " + lgInitSuccessInfo.SsID + "--userUniqueID=" +
        //           lgInitSuccessInfo.UserUniqueID);
        // }, (errorCode, errorMessage) =>
        // {
        //     var toastMsg = $"Init Fail errCode = {errorCode}, errMessage = {errorMessage}";
        //     Debug.Log(toastMsg);
        // });
        // Debug.Log("SDKMgrStart");
#if UNITY_EDITOR//我是从Windows的电脑上运行的
        sdk = new BasePlatformsSDK();
#else
        // 平台包：P8SDK 接入点（登录 + 登录信息上报）
#if DOUYIN_MINIGAME || WECHAT_MINIGAME
        sdk = new P8PlatformsSDK();
#else
        sdk = new BasePlatformsSDK();
#endif
#endif
        {
        }

        // 广告逻辑已迁移到 AdMgr（此处仅保留平台 SDK 初始化与埋点/上报能力）
        sdk.Init(LoadScene);
#if DOUYIN_MINIGAME
        // FeedEnter 可能早于 SDKMgr 初始化；此处补一次，确保真正进入后能继续登录。
        if (DouyinSDKMgr.Instance != null && DouyinSDKMgr.Instance.IsFeedUserEntered)
            OnFeedUserEntered();
#endif
        // this.SetPlaceId(PlayerMgr.Instance.data.defaultPlaceRef.id);

        // TinySauce.SubscribeOnInitFinishedEvent(LoadScene);
        DontDestroyOnLoad(this);
    }

    /// <summary>
    /// A feed direct-play process is preloaded before the user has entered it.
    /// Start deferred platform services only when the host reports FeedEnter.
    /// </summary>
    public void OnFeedUserEntered()
    {
#if DOUYIN_MINIGAME
        if (sdk is P8PlatformsSDK p8Sdk)
            p8Sdk.StartDeferredFeedSession();
#endif
    }

    private void LoadScene(bool adConsent, bool trackingConsent)
    {
        this.data.isLoginSucceeded = true;
        Debug.Log("adConsent=" + adConsent + " trackingConsent=" + trackingConsent);
        // SceneManager.LoadScene(1);
    }

    // 广告相关接口已废弃：统一走 Game/Modules/Ad/AdMgr
    /// <summary>
    /// SDK预置游戏埋点 进行任务
    /// Ons the event quest.
    /// </summary>
    /// <param name="questId">Quest identifier 任务id.</param>
    /// <param name="questType">Quest type 任务类型.</param>
    /// <param name="questName">Quest name 教学/任务/副本名.</param>
    /// <param name="questNo">Quest no 第几个任务.</param>
    /// <param name="isSuccess">If set to <c>true</c> is success 状态string yes or no.</param>
    /// <param name="description">Description.</param>
    // public void OnEventQuest(string questId, string questType, string questName, int questNo, bool isSuccess, string description)
    // {
    //     // SDK预置游戏埋点 进行任务
    //     LGSDKCore.GameReportService.OnEventQuest(questId,
    //         questType,
    //         questName,
    //         questNo,
    //         isSuccess,
    //         description);
    // }
    /// <summary>
    /// 
    /// </summary>
    public void SetPlaceId(int id)
    {
        // LGSDKCore.AppLogService.SetCommonHeader("level", id.ToString());
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnEventLevelup(int aflevel)
    {
        long time = DateUtils.GetCurrTimeSecond();
        long offlineTime = long.Parse(this.vo.LvCosttime);
        int costtime = (int)(time - offlineTime);
        // int costtime;
        this.logService.OnEventLevelup(aflevel, this.vo.Beflevel, costtime);
        this.vo.LvCosttime = time.ToString();
        this.vo.Beflevel = aflevel;
    }
}
