using DG.Tweening;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-09-07 10:45
/// </summary>
public class FightViewTop : BaseFightView
{
    //
    private TextMeshProUGUI timeTxt;
    private TextMeshProUGUI moneyTxt;
    //
    private int time;
    private string timeStr;
    private bool isAtt;
    private Button pauseBtn;
    private Button speedBtn; // 倍速按钮
    private TextMeshProUGUI speedTxt; // 倍速显示文本
    private bool wasPausedBeforeAd = false; // 广告前是否已暂停

    private TextMeshProUGUI ticketTxt; // 免广告券数量（与主界面一致）
    private bool hasShownImpatientEmote;
    private const float ImpatientEmoteDelaySeconds = 20f;
    private TimeManager timerOwner;
    private FightStatisticsMgr statisticsOwner;
    private PropMgr propOwner;

    public override void Init()
    {
        this.ui = this.transform.Find("top").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.up * 300;


        // this.moneyHead = MoneyHead.GetView(this.transform.Find("top").gameObject);

        Button btn;
        btn = this.ui.transform.Find("pauseBtn").GetComponentInChildren<Button>();
        btn.onClick.AddListener(this.OnPause);
        this.pauseBtn = btn;

        // 倍速按钮（如果UI中存在speedBtn节点）
        Transform speedBtnTrans = this.ui.transform.Find("speedBtn");
        if (speedBtnTrans != null)
        {
            this.speedBtn = speedBtnTrans.GetComponentInChildren<Button>();
            if (this.speedBtn != null)
            {
                this.speedBtn.onClick.AddListener(this.OnSpeedBtn);
            }
            // 倍速显示文本（可能在按钮内部）
            Transform speedTxtTrans = speedBtnTrans.Find("txt");
            if (speedTxtTrans == null)
            {
                speedTxtTrans = speedBtnTrans.Find("Text");
            }
            if (speedTxtTrans != null)
            {
                this.speedTxt = speedTxtTrans.GetComponent<TextMeshProUGUI>();
            }
        }

        this.timeTxt = this.ui.transform.Find("timeBox/txt").GetComponent<TextMeshProUGUI>();
        this.moneyTxt = this.ui.transform.Find("Money/txt").GetComponent<TextMeshProUGUI>();

        // 免广告券数量显示（节点命名与主界面一致：AdTicketBox / TicketBox）
        Transform ticketBox = this.ui.transform.Find("AdTicketBox");
        if (ticketBox == null) ticketBox = this.ui.transform.Find("TicketBox");
        if (ticketBox != null)
        {
            Transform txtTrans = ticketBox.Find("txt");
            if (txtTrans == null) txtTrans = ticketBox.Find("Gold/txt");
            if (txtTrans != null)
            {
                this.ticketTxt = txtTrans.GetComponent<TextMeshProUGUI>();
            }
        }

        // EquipMgr.Instance.data.treasureBoxBtnPos = Vector3Utils.UIToScenesPoint2(this.treasureBoxBar.transform.position);
    }
    public override void Show()
    {
        RemoveOwnedEvents();
        base.Show();
        statisticsOwner = FightStatisticsMgr.Instance;
        propOwner = PropMgr.Instance;
        statisticsOwner.ChangeFightMoney += this.OnChangeFightMoney;
        propOwner.ChangePropRed += this.UpdateTicketCount;
        this.UpdateTicketCount();
    }
    public override void Hide()
    {
        base.Hide();
        StopOwnedTimers();
        RemoveOwnedEvents();
    }

    private void StopOwnedTimers()
    {
        if (!timerOwner) return;
        while (timerOwner.RemoveLoop(this.OnChangeTime)) { }
        while (timerOwner.RemoveLoop(this.TryShowImpatientEmote)) { }
    }

    private void RemoveOwnedEvents()
    {
        if (statisticsOwner != null) statisticsOwner.ChangeFightMoney -= this.OnChangeFightMoney;
        if (propOwner != null) propOwner.ChangePropRed -= this.UpdateTicketCount;
        statisticsOwner = null;
        propOwner = null;
    }

    private void OnDisable()
    {
        this.isShow = false;
        StopOwnedTimers();
        RemoveOwnedEvents();
    }

    private void OnDestroy()
    {
        StopOwnedTimers();
        RemoveOwnedEvents();
    }

    private void UpdateTicketCount()
    {
        if (this.ticketTxt != null)
        {
            this.ticketTxt.text = FightAdHelper.GetAdFreeTicketCount().ToString();
        }
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnChangeTime()
    {
        if (!this || !this.isShow || !this.isActiveAndEnabled)
        {
            StopOwnedTimers();
            return;
        }
        if (this.time == 0)
        {
            if (isAtt)
            {
                FightMgr.Instance.OnStopAttack();
            }
            else
            {
                FightMgr.Instance.OnStopArrange();
            }

            return;
        }
        if (isAtt)
        {
            FightMgr.Instance.OnCheckResult();
        }
        else
        {
            if (this.time == 2)
            {
                FightUIMgr.Instance.OnFightStartEffect();
            }
        }

        this.OnChangeTimeTxt();
        this.time--;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeTimeTxt()
    {
        this.timeTxt.text = this.timeStr + this.time.ToString();

    }
    private void OnChangeFightMoney()
    {
        this.moneyTxt.text = this.mapData.fightStatisticsDate.money.ToString();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnPause()
    {
        PanelOpen.FightSeting();
    }
    /// <summary>
    /// 倍速按钮点击事件
    /// </summary>
    private void OnSpeedBtn()
    {
        // 只在战斗进行中时允许切换倍速
        if (!this.mapData.isStart || this.mapData.isPause)
        {
            return;
        }

        // 检查是否已解锁倍速功能
        if (FightMgr.Instance.IsSpeedUnlocked())
        {
            // 已解锁，直接切换倍速
            FightMgr.Instance.OnToggleFightTimeSpeed();
            this.UpdateSpeedText();
        }
        else
        {
            // 未解锁，显示广告弹窗
            this.ShowSpeedAdPopup();
        }
    }
    /// <summary>
    /// 显示倍速广告弹窗
    /// </summary>
    private void ShowSpeedAdPopup()
    {
        // 记录暂停前的状态
        this.wasPausedBeforeAd = this.mapData.isPause;
        
        // 暂停战斗
        if (!this.mapData.isPause)
        {
            FightMgr.Instance.OnFightPause(true);
        }
        
        int currentCount = PlayerMgr.Instance.vo.SpeedAdWatchCount;
        int requiredCount = PlayerMgr.Instance.GetGlobalVal(1000020);
        bool hasTicket = FightAdHelper.IsInFight() && FightAdHelper.HasAdFreeTicket();
        
        PopupData data = new PopupData();
        data.tlile = "加速功能";
        data.doc = hasTicket
            ? $"使用广告券可免费解锁加速功能\n当前观看次数：{currentCount}/{requiredCount}"
            : $"观看广告可免费解锁加速功能\n当前观看次数：{currentCount}/{requiredCount}";
        data.okStr = hasTicket
            ? "<sprite name=\"GUI/Icon/Com/img_icon_gyj\">使用广告券"
            : "<sprite name=\"GUI/Icon/Com/img_icon_ad\">观看广告";
        data.cancelStr = "取消";
        data.rewardedSlot = hasTicket ? AdMgr.AdBizSlot.Unknown : AdMgr.AdBizSlot.FightSpeedUp;
        
        // 确定按钮：有广告券则使用广告券，否则观看广告（不显示第三个all按钮）
        data.okHandler = () => {
            if (hasTicket)
            {
                this.UseAdFreeTicketForSpeed();
            }
            else
            {
                this.WatchSpeedAd();
            }
        };
        
        // 取消按钮：关闭弹窗并恢复战斗
        data.cancelHandler = () => {
            this.ResumeFightAfterAd();
        };

        PopupView.ShowView(data);
    }
    /// <summary>
    /// 使用免广告券解锁倍速功能
    /// </summary>
    private void UseAdFreeTicketForSpeed()
    {
        if (FightAdHelper.UseAdFreeTicket())
        {
            // 使用免广告券成功，视为看广告成功
            FightMgr.Instance.OnUnlockSpeedByAd();
            // 切换到2倍速
            FightMgr.Instance.OnFightTimeSpeed(2f);
            this.UpdateSpeedText();
            
            // 恢复战斗
            this.ResumeFightAfterAd();
            
            // 关闭当前弹窗
            if (PopupView.ins != null)
            {
                PopupView.ins.Hide();
            }
            
            // 成功提示改为飘字（避免弹窗打断战斗节奏）
            PromptMgr.Instance.ShowRollPrompt("加速功能已解锁！");
        }
        else
        {
            PromptMgr.Instance.ShowRollPrompt("免广告券不足");
        }
    }

    /// <summary>
    /// 观看倍速广告
    /// </summary>
    private void WatchSpeedAd()
    {
        // 注意：旧的 SDKMgr 广告接口已废弃，统一走 AdMgr（避免回调不完整导致暂停态卡死）
        AdMgr.Instance.ShowRewardedAd(
            AdMgr.AdBizSlot.FightSpeedUp,
            () =>
            {
                // 广告观看成功，解锁倍速功能
                FightMgr.Instance.OnUnlockSpeedByAd();
                // 切换到2倍速
                FightMgr.Instance.OnFightTimeSpeed(2f);
                this.UpdateSpeedText();

                // 恢复战斗
                this.ResumeFightAfterAd();

                // 关闭当前弹窗
                if (PopupView.ins != null)
                {
                    PopupView.ins.Hide();
                }

                // 成功提示改为飘字（避免弹窗打断战斗节奏）
                PromptMgr.Instance.ShowRollPrompt("加速功能已解锁！");
            },
            (string error) =>
            {
                // 广告观看失败/未准备好，恢复战斗
                this.ResumeFightAfterAd();

                // 失败改为飘字提示（避免弹窗打断战斗节奏）
                PromptMgr.Instance.ShowRollPrompt("广告观看失败");
            }
        );
    }
    /// <summary>
    /// 广告后恢复战斗
    /// </summary>
    private void ResumeFightAfterAd()
    {
        // 如果广告前未暂停，则恢复战斗
        if (!this.wasPausedBeforeAd)
        {
            FightMgr.Instance.OnFightPause(false);
        }
        // 如果广告前已暂停，则保持暂停状态（不需要操作）
    }
    /// <summary>
    /// 更新倍速显示文本
    /// </summary>
    private void UpdateSpeedText()
    {
        if (this.speedTxt != null)
        {
            float speed = this.mapData.fightTimeSpeed;
            if (speed >= 2f)
            {
                this.speedTxt.text = "x2";
            }
            else
            {
                this.speedTxt.text = "x1";
            }
        }
    }


    public override void OnStartArrange()
    {
        base.OnStartArrange();
        StopOwnedTimers();
        timerOwner = TimeManager.Instance;
        // this.time = 6;
        this.time = PlayerMgr.Instance.GetGlobalVal(1000001) / 1000;
        this.timeStr = "准备:";
        this.isAtt = false;
        this.hasShownImpatientEmote = false;

        if (!GuideMgr.Instance.IsFirstFight())
        {
            timerOwner.Once(ImpatientEmoteDelaySeconds, this.TryShowImpatientEmote);
        }

        if (!GuideMgr.Instance.IsFirstFight())
        {
            timerOwner.Loop(1, this.time, this.OnChangeTime);
        }
        else
        {
            // this.timeStr = "准备";
        }
        this.OnChangeTime();

        // this.topView.OnStartAttack();
        // this.InitData();
    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        StopOwnedTimers();

    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        StopOwnedTimers();
        timerOwner = TimeManager.Instance;
        // this.time = 6;
        this.time = PlayerMgr.Instance.GetGlobalVal(1000002) / 1000;
        this.timeStr = "战斗:";
        this.isAtt = true;


        // 确保倍速显示正确
        this.UpdateSpeedText();

        timerOwner.Loop(1, this.time, this.OnChangeTime);
        this.OnChangeTime();
        // this.topView.OnStartAttack();
        // this.InitData();
    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        StopOwnedTimers();


    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.OnChangeFightMoney();
        this.pauseBtn.gameObject.SetActive(!GuideMgr.Instance.IsFirstFight());
        // 显示倍速按钮并更新显示
        if (this.speedBtn != null)
        {
            this.speedBtn.gameObject.SetActive(!GuideMgr.Instance.IsFirstFight());
            this.UpdateSpeedText();
        }
    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        StopOwnedTimers();

    }

    private void TryShowImpatientEmote()
    {
        if (!this || !this.isShow || !this.isActiveAndEnabled) return;
        // 仅在准备阶段且仍未进入战斗时触发一次
        if (this.isAtt || this.hasShownImpatientEmote || this.mapData == null || this.mapData.isPause)
        {
            return;
        }
        this.hasShownImpatientEmote = true;
        EnemyMgr.Instance?.OnShowEmote(EFightEmoteType.Impatient);
    }
}
