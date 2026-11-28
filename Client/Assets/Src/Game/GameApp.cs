
using UnityEngine;

public class GameApp : Singleton<GameApp>
{
    private const int RevisitSubscribeGoldReward = 100;
    private const int RevisitSubscribeTicketReward = 3;
    // public GameData gameData;
    // public GameUI gameUI;
    public GameObject mainCamera;
    public GameObject Light;
    public PublicScript publicScript;//公共脚本
    private bool isOpeningFeedDirectPlayFight;
    private bool isGameEntered;
    private bool isPreparingFeedDirectPlay;
    private bool isEnterGameRouted;

    public void Init()
    {
        // Managed singletons survive Editor Play when domain reload is disabled.
        // These flags belong to this Main lifetime, not to the singleton lifetime.
        this.isOpeningFeedDirectPlayFight = false;
        this.isGameEntered = false;
        this.isPreparingFeedDirectPlay = false;
        this.isEnterGameRouted = false;
        DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady -= this.RouteEnterGame;

        this.mainCamera = GameObject.Find("Main Camera");
        this.Light = GameObject.Find("Directional Light");
        this.publicScript = this.mainCamera.AddComponent<PublicScript>();


        // 加载玩家数据
        GameConfig.Instance.Init();
        GameData.Instance.Init();
        // GameData.Instance.getAllData();
        // end

        // 加载策划的配置表
        // RefMgr.Instance.GetParaRef();
        // MeteoriteMgr.Instance.Init();
        // MinerMgr.Instance.Init();
        MgrCenter.Instance.Init();
        // end

        // A 3041 launch may arrive after EnterGame.  During feed preloading we
        // only prepare an idle, reportable game state.  A real match must wait
        // until Douyin sends FeedEnter after the player taps direct-play.
        DouyinSDKMgr.Instance.OnFeedDirectPlayLaunchDetected -= this.PrepareFeedDirectPlayPreview;
        DouyinSDKMgr.Instance.OnFeedDirectPlayLaunchDetected += this.PrepareFeedDirectPlayPreview;
        DouyinSDKMgr.Instance.OnFeedUserEntered -= this.OpenFeedDirectPlayFight;
        DouyinSDKMgr.Instance.OnFeedUserEntered += this.OpenFeedDirectPlayFight;

        GameUI.Instance.Init();


        this.publicScript.Init();

        // ResMgr.Instance.Init();
        // this.gameObject.AddComponent<FightScene>().Init();
        Input.multiTouchEnabled = false; //-- 禁止多点触摸
    }

    public void EnterGame()
    {
        this.isGameEntered = true;

        this.RouteEnterGame();
    }

    private void RouteEnterGame()
    {
        if (this.isEnterGameRouted)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[Startup] EnterGame route already completed for this Main lifetime.");
#endif
            return;
        }

        // InitSDK completes asynchronously.  Wait for the launch-options
        // callback so a 3041 launch cannot first start a normal match.
        if (!DouyinSDKMgr.Instance.IsFeedLaunchOptionsReady)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[Startup] EnterGame waiting for SDK launch options.");
#endif
            DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady -= this.RouteEnterGame;
            DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady += this.RouteEnterGame;
            return;
        }

        DouyinSDKMgr.Instance.OnFeedLaunchOptionsReady -= this.RouteEnterGame;
        this.isEnterGameRouted = true;

        // TTSDK can provide direct-play query parameters a little later than
        // manager initialisation. Read once more at the actual routing point.
        // Otherwise acquisition launches are routed to the main page and
        // Douyin never receives ReportScene(7001).
        DouyinSDKMgr.Instance.RefreshFeedDirectPlayLaunch();

        // The feed card is preloaded before the player taps it.  Do not start
        // matching, the first-round choice, countdown, or battle at this point.
        if (DouyinSDKMgr.Instance.IsFeedDirectPlayLaunch)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log("[Startup] EnterGame routed to feed preview.");
#endif
            this.PrepareFeedDirectPlayPreview();
            if (DouyinSDKMgr.Instance.IsFeedUserEntered)
            {
                this.OpenFeedDirectPlayFight();
            }
            return;
        }

        // A normal Douyin launch starts the one-hour offline-income revisit
        // countdown.  The SDK call is a no-op outside the Douyin container.
        DouyinSDKMgr.Instance.StoreOfflineIncomeRevisitAfterOneHour();

        // PanelOpen.Loading();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Debug.Log("[Startup] EnterGame opening Main panel.");
#endif
        PanelOpen.Main();

        this.publicScript.Show();
        if (GuideMgr.Instance.IsFirstFight())
        {
            // PanelOpen.Fight();
            PanelOpen.FightPVPLoading();
            // PanelMgr.Instance.HidePanel(PanelId.Main);
        }
        else
        {
            // PanelOpen.Main();
            this.TryShowRevisitSubscribeEntry();
        }

        // PanelOpen.Fight();
        // PanelOpen.ThreeChoice();

    }

    private void PrepareFeedDirectPlayPreview()
    {
        if (!this.isGameEntered || this.isPreparingFeedDirectPlay || !DouyinSDKMgr.Instance.IsFeedDirectPlayLaunch) return;

        this.isPreparingFeedDirectPlay = true;
        PanelOpen.Main();
        this.publicScript.Show();
        FightPVPLoadingView.OpenFeedPreview();

        // The card host needs the scene-ready callback during preload.  This
        // intentionally reports an idle screen, never a running battle.
        DouyinSDKMgr.Instance.ReportFeedBattleReady();
    }

    private void OpenFeedDirectPlayFight()
    {
        if (!this.isGameEntered || this.isOpeningFeedDirectPlayFight ||
            !DouyinSDKMgr.Instance.IsFeedDirectPlayLaunch ||
            !DouyinSDKMgr.Instance.IsFeedUserEntered) return;

        this.isOpeningFeedDirectPlayFight = true;
        GuideMgr.Instance.SuspendGuideForFeedDirectPlay();
        PanelMgr.Instance.HidePanel(PanelId.FightPVPLoading);
        PanelOpen.FightPVPLoading();
    }

    /// <summary>
    /// The subscription request must originate from a real player click.  We
    /// therefore only check status automatically and show an optional entry
    /// for normal, non-tutorial launches.
    /// </summary>
    private void TryShowRevisitSubscribeEntry()
    {
        if (!DouyinSDKMgr.Instance.IsInContainerEnv()) return;

        DouyinSDKMgr.Instance.CheckRevisitSubscribeStatus(isSubscribed =>
        {
            if (isSubscribed) return;

            PopupData data = new PopupData();
            data.tlile = "开启复访提醒";
            data.doc = "订阅后可获得100金币和3张免广告券。\n游戏将在满足复访条件时提醒你回来领取收益。";
            data.okStr = "去订阅";
            data.cancelStr = "暂不";
            data.okHandler = this.RequestRevisitSubscribeFromClick;
            PopupView.ShowView(data);
        });
    }

    private void RequestRevisitSubscribeFromClick()
    {
        DouyinSDKMgr.Instance.RequestRevisitSubscribe(isSubscribed =>
        {
            if (!isSubscribed)
            {
                PromptMgr.Instance.ShowRollPrompt("订阅未完成，可稍后再试");
                return;
            }

            PlayerMgr.Instance.UpdataMoney(RevisitSubscribeGoldReward);
            PropMgr.Instance.OnChangeItemNum(FightAdHelper.AdFreeTicketItemId, RevisitSubscribeTicketReward);

            PopupData reward = new PopupData();
            reward.tlile = "订阅成功";
            reward.doc = "已获得订阅奖励";
            reward.okStr = "确定";
            reward.gainItems = new System.Collections.Generic.List<PopupData.ItemStack>
            {
                new PopupData.ItemStack((int)EPlayerResourseType.Gold, RevisitSubscribeGoldReward),
                new PopupData.ItemStack(FightAdHelper.AdFreeTicketItemId, RevisitSubscribeTicketReward)
            };
            PopupRewardView.ShowView(reward);
        });
    }
}
