using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-11-04 16:29
/// </summary>
public class MainViewTop : BaseMainView
{
    // private MoneyHead moneyHead;
    private TextMeshProUGUI goldTxt;
    private TextMeshProUGUI scoreTxt;
    private TextMeshProUGUI nameTxt;
    private TextMeshProUGUI ticketTxt; // 免广告券数量
    private PlayerMgr playerEventOwner;
    private PropMgr propEventOwner;

    // 头像区域五连点打开 GM
    // 注意：不要用 DOUYIN_MINIGAME/WECHAT_MINIGAME 在编译期直接剔除这段逻辑，
    // 因为 Editor 下可能也会配置这些宏用于打包，导致“Editor 里永远点不出 GM”。
    private int headClickCount = 0;
    private float headLastClickTime = -999f;
    private const int HeadClickNeedCount = 5;
    private const float HeadClickIntervalMaxSeconds = 1.2f; // 超过该间隔则重置计数（防误触/长时间累计）

    public override void Init()
    {
        this.ui = this.transform.Find("top").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.down * 300;

        // this.moneyHead = MoneyHead.GetView(this.ui);
        Transform box = this.ui.transform.Find("MoneyBox");
        this.goldTxt = box.Find("Gold/txt").GetComponent<TextMeshProUGUI>();
        this.scoreTxt = this.ui.transform.Find("ScoreBox/txt").GetComponent<TextMeshProUGUI>();
        this.nameTxt = this.ui.transform.Find("HeadBox/txt").GetComponent<TextMeshProUGUI>();

        // 头像区域：五连点打开 GM（不需要在界面上显式露出 GM 按钮）
        Transform headBox = this.ui.transform.Find("HeadBox");
        if (headBox != null)
        {
            Button headBtn = headBox.GetComponent<Button>();
            if (headBtn == null)
            {
                headBtn = headBox.gameObject.AddComponent<Button>();
            }
            headBtn.onClick.RemoveListener(this.OnHeadBoxClick);
            headBtn.onClick.AddListener(this.OnHeadBoxClick);
        }

        this.data.moneyTF = box.Find("Gold/icon");
        this.data.scoreTF = this.ui.transform.Find("ScoreBox/icon");

        // 添加金币栏点击事件 - 寻找Gold节点下的add按钮
        Transform goldNode = box.Find("Gold");
        Transform addBtnTrans = goldNode?.Find("add");
        if (addBtnTrans != null)
        {
            Button addBtn = addBtnTrans.GetComponent<Button>();
            if (addBtn == null)
            {
                // 如果没有Button组件，添加一个
                addBtn = addBtnTrans.gameObject.AddComponent<Button>();
            }
            addBtn.onClick.AddListener(this.OnGoldClick);
        }
        else
        {
            Debug.LogWarning("[MainViewTop] 未找到Gold节点下的add按钮");
        }

        // 免广告券数量显示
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



    }
    public override void Show()
    {
        base.Show();
        // this.InitData();
        // this.moneyHead.Show();
        // MoneyHead.GetView(this.ui.transform.Find("moneyBox").gameObject);

        this.ReleaseCallbacks();
        this.playerEventOwner = PlayerMgr.Instance;
        this.propEventOwner = PropMgr.Instance;
        this.playerEventOwner.ChangeMoney += this.OnChangeMoney;
        this.playerEventOwner.ChangeScore += this.OnChangeScore;
        this.propEventOwner.ChangePropRed += this.UpdateTicketCount;

        this.OnChangeMoney();
        this.OnChangeScore();
        this.OnChangeHead();
        this.UpdateTicketCount();
    }
    public override void Hide()
    {
        base.Hide();
        // this.moneyHead.Hide();
        this.ReleaseCallbacks();

    }
    public void ReleaseCallbacks()
    {
        if (this.playerEventOwner != null)
        {
            this.playerEventOwner.ChangeMoney -= this.OnChangeMoney;
            this.playerEventOwner.ChangeScore -= this.OnChangeScore;
        }
        if (this.propEventOwner != null) this.propEventOwner.ChangePropRed -= this.UpdateTicketCount;
        this.playerEventOwner = null;
        this.propEventOwner = null;
    }

    private void OnDisable() { this.ReleaseCallbacks(); }
    private void OnDestroy() { this.ReleaseCallbacks(); }
    public override void Dispose()
    {
        this.ReleaseCallbacks();
        base.Dispose();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeMoney()
    {
        if (this == null || this.playerEventOwner == null || !this.isActiveAndEnabled) return;
        this.goldTxt.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Money);
    }
    private void OnChangeScore()
    {
        if (this == null || this.playerEventOwner == null || !this.isActiveAndEnabled) return;
        this.scoreTxt.text = "积分 " + NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Score);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeHead()
    {
        this.nameTxt.text = PlayerMgr.Instance.vo.Name;


    }
    /// <summary>
    /// 更新免广告券数量显示
    /// </summary>
    private void UpdateTicketCount()
    {
        if (this == null || this.propEventOwner == null || !this.isActiveAndEnabled) return;
        if (this.ticketTxt != null)
        {
            this.ticketTxt.text = FightAdHelper.GetAdFreeTicketCount().ToString();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        this.ui.transform.Find("playerBox/Box/txt").GetComponent<TextMeshProUGUI>().text = PlayerMgr.Instance.vo.Name;
    }
    /// <summary>
    /// 金币栏点击事件
    /// </summary>
    private void OnGoldClick()
    {
        this.ShowGoldAdPopup();
    }

    /// <summary>
    /// 头像区域点击：五连点打开 GM
    /// </summary>
    private void OnHeadBoxClick()
    {
        // 统一走平台开闸（Editor 放行；抖音/微信容器禁用；纯 WebGL 允许）
        if (!PlatformFeatureGate.IsGMEnabled()) return;

        float now = Time.unscaledTime;
        if (now - this.headLastClickTime > HeadClickIntervalMaxSeconds)
        {
            this.headClickCount = 0;
        }
        this.headLastClickTime = now;
        this.headClickCount++;

        if (this.headClickCount >= HeadClickNeedCount)
        {
            this.headClickCount = 0;
            PanelOpen.GM();
        }
    }
    /// <summary>
    /// 显示金币广告弹窗
    /// </summary>
    private void ShowGoldAdPopup()
    {
        // 主界面“观看广告二次确认”弹窗：恢复旧计算规则（非固定值）
        int goldAmount = this.CalculateGoldReward();
        
        PopupData data = new PopupData();
        data.tlile = "提示";
        data.doc = $"观看广告可以获得 <sprite name=\"GUI/Icon/Com/Gold\"><color=#8FE46B>x{NumberUtils.FormatNumber(goldAmount)}</color>金币";
        data.rewardedSlot = AdMgr.AdBizSlot.MainGetGold;
        data.okStr = "<sprite name=\"GUI/Icon/Com/img_icon_ad\">观看广告";
        // 主界面广告二次确认：不显示 allBtn
        data.allStr = "";
        // “我再想想”通过 closeBtn 显示
        data.cancelStr = "我再想想";
        
        // 确定按钮：观看广告
        data.okHandler = () => {
            this.WatchGoldAd(goldAmount);
        };
        
        data.allHandler = null;
        
        PopupView.ShowView(data);
    }
    /// <summary>
    /// 计算金币奖励数量
    /// 公式：总金币数量 = 参数1 × (1 + 参数2 / 10000 × 卡牌等级)
    /// </summary>
    private int CalculateGoldReward()
    {
        // 获取参数
        int param1 = PlayerMgr.Instance.GetGlobalVal(1000021);
        int param2 = PlayerMgr.Instance.GetGlobalVal(1000022);
        
        // 获取所有卡牌等级和
        int totalCardLevel = this.GetTotalCardLevel();
        
        // 计算金币：参数1 × (1 + 参数2 / 10000 × 卡牌等级)
        float multiplier = 1f + (param2 / 10000f) * totalCardLevel;
        int goldAmount = (int)(param1 * multiplier);
        
        return goldAmount;
    }
    /// <summary>
    /// 获取所有卡牌的等级和
    /// </summary>
    private int GetTotalCardLevel()
    {
        int totalLevel = 0;
        
        if (SoliderMgr.Instance != null && SoliderMgr.Instance.data != null && SoliderMgr.Instance.data.itemDatas != null)
        {
            foreach (var itemData in SoliderMgr.Instance.data.itemDatas.Values)
            {
                if (itemData != null && itemData.currRef != null)
                {
                    totalLevel += itemData.currRef.level;
                }
            }
        }
        
        return totalLevel;
    }
    /// <summary>
    /// 观看金币广告
    /// </summary>
    private void WatchGoldAd(int goldAmount)
    {
        AdMgr.Instance.ShowRewardedAd(
            AdMgr.AdBizSlot.MainGetGold,
            () => {
                // 广告观看成功，发放金币
                PlayerMgr.Instance.UpdataMoney(goldAmount);
                
                // 弹出获得物品弹窗（金币 ItemId=EPlayerResourseType.Gold）
                PopupData successData = new PopupData();
                successData.okStr = "确定";
                successData.gainItems = new System.Collections.Generic.List<PopupData.ItemStack>()
                {
                    new PopupData.ItemStack((int)EPlayerResourseType.Gold, goldAmount)
                };
                PopupRewardView.ShowView(successData);
            },
            (error) => {
                // 广告观看失败
                PopupData failData = new PopupData();
                failData.doc = "广告观看失败，请稍后重试";
                failData.okStr = "确定";
                PopupView.ShowView(failData);
            }
        );
    }
}
