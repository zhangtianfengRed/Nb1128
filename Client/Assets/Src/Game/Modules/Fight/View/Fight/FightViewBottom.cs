using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

/// <summary>
/// 
/// 长工
/// 2023-09-08 10:42
/// </summary>
public class FightViewBottom : BaseFightView
{
    private TouchBallView ballView;
    //
    private Button buyBtn;
    private Button fightBtn;

    // 敲鼓UI（运行时克隆 fightBtn，避免改Prefab结构）
    private Button drumBtn;
    private TextMeshProUGUI drumTxt;
    private TextMeshProUGUI drumBuffTxt;
    private Image comboRing;
    private RectTransform drumRt;
    private int lastComboTier;

    public override void Init()
    {
        this.ui = this.transform.Find("bottom").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.up * 300;

        // this.equipsData = EquipMgr.Instance.data;

        Transform box = this.ui.transform.Find("box");

        Button btn;
        btn = this.ui.transform.Find("btnBox/buyBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnBuyBtn);
        this.buyBtn = btn;
        btn = this.ui.transform.Find("btnBox/fightBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnFightBtn);
        this.fightBtn = btn;

        // 敲鼓功能临时屏蔽：仅开关开启时才创建入口
        if (DrumMgr.Instance != null && DrumMgr.Instance.IsEnabled())
        {
            this.TryCreateDrumUI();
        }

        // this.buyBtn.gameObject.SetActive(false);
        // this.AddView();
    }
    /// <summary>
    /// 
    /// </summary>
    private void AddView()
    {
        string url = UIMgr.URL_UI + "Fight/Card/FightCardUI";
        this.ballView = UIMgr.Instance.AddPrefab<TouchBallView>(url, this.ui.transform.Find("box").gameObject);

    }
    public override void Show()
    {
        RemoveOwnedEvents();
        base.Show();
        this.ballView?.Show();
        // FightStatisticsMgr.Instance.ChangeFightMoney += this.OnChangeFightMoney;
        FightUIMgr.Instance.ChangeBuyMoney += this.OnChangeBuyMoney;
        FightUIMgr.Instance.StartReady += this.OnStartReady;
        GuideMgr.Instance.ChangeGuide += this.OnChangeGuide;

        if (DrumMgr.Instance != null && DrumMgr.Instance.IsEnabled())
        {
            DrumMgr.Instance.ChangeTimes += this.RefreshDrumUI;
            DrumMgr.Instance.GainBuff += this.OnGainDrumBuff;
            DrumMgr.Instance.ComboChange += this.OnComboChange;
        }
        this.RefreshDrumUI();

    }
    public override void Hide()
    {
        base.Hide();
        RemoveOwnedEvents();
        this.ballView?.Hide();
    }

    private void OnDestroy() => RemoveOwnedEvents();

    private void RemoveOwnedEvents()
    {
        // FightUIMgr.Instance.ChangeExp -= this.OnChangeExp;
        // FightStatisticsMgr.Instance.ChangeFightMoney -= this.OnChangeFightMoney;
        FightUIMgr.Instance.ChangeBuyMoney -= this.OnChangeBuyMoney;
        FightUIMgr.Instance.StartReady -= this.OnStartReady;
        GuideMgr.Instance.ChangeGuide -= this.OnChangeGuide;

        if (DrumMgr.Instance != null)
        {
            DrumMgr.Instance.ChangeTimes -= this.RefreshDrumUI;
            DrumMgr.Instance.GainBuff -= this.OnGainDrumBuff;
            DrumMgr.Instance.ComboChange -= this.OnComboChange;
        }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnBuyBtn()
    {
        // SoliderRef soliderRef = SoliderMgr.Instance.GetRandomSoliderRef();
        // FightBgItemData bgItemData = EnemyMgr.Instance.GetCellItemData(ERoleCamp.A, soliderRef);
        // if (bgItemData == null)
        // {
        //     return;
        // }

        int point = this.mapData.fightUIData.buyChoiceNumsRef.point;
        if (!FightStatisticsMgr.Instance.HasFightMoney(point, true))
        {
            return;
        }
        FightStatisticsMgr.Instance.OnChangeFightMoney(-point);
        TouchBallMgr.Instance.OnRefreshItem();

        // FightUIMgr.Instance.OnChangeBuyMoney();
        // SoliderMgr.Instance.OnAddSolider(bgItemData, soliderRef);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeBuyMoney()
    {
        this.buyBtn.transform.Find("needTxt").GetComponent<TextMeshProUGUI>().text = this.mapData.fightUIData.buyChoiceNumsRef.point.ToString();
    }
    private void OnFightBtn()
    {
        FightMgr.Instance.OnStopArrange();
    }

    private void TryCreateDrumUI()
    {
        if (this.fightBtn == null) return;
        if (this.drumBtn != null) return;

        Transform parent = this.fightBtn.transform.parent;
        if (parent == null) return;

        GameObject go = Object.Instantiate(this.fightBtn.gameObject, parent);
        go.name = "drumBtn";
        this.drumBtn = go.GetComponent<Button>();
        this.drumRt = go.GetComponent<RectTransform>();

        if (this.drumBtn != null)
        {
            this.drumBtn.onClick.RemoveAllListeners();
            this.drumBtn.onClick.AddListener(this.OnDrumBtn);
        }

        // 摆放：fightBtn 居中，drumBtn 放右侧
        if (this.drumRt != null)
        {
            Vector2 p = this.drumRt.anchoredPosition;
            this.drumRt.anchoredPosition = new Vector2(p.x + 420f, p.y);
        }

        this.drumTxt = go.GetComponentInChildren<TextMeshProUGUI>(true);
        if (this.drumTxt != null)
        {
            this.drumTxt.text = "敲鼓";
        }

        // buff展示文本（放在 bottom/box 下，避免改Prefab）
        Transform box = this.ui.transform.Find("box");
        if (box != null)
        {
            GameObject txtGo = new GameObject("drumBuffTxt");
            txtGo.transform.SetParent(box, false);
            var rt = txtGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, 120);
            rt.sizeDelta = new Vector2(900, 80);

            this.drumBuffTxt = txtGo.AddComponent<TextMeshProUGUI>();
            this.drumBuffTxt.fontSize = 42;
            this.drumBuffTxt.alignment = TextAlignmentOptions.Center;
            this.drumBuffTxt.text = "";
        }

        // combo环（简单音游手感：敲击后环形倒计时）
        if (this.drumRt != null)
        {
            GameObject ringGo = new GameObject("comboRing");
            ringGo.transform.SetParent(this.drumRt, false);
            var rt = ringGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = this.drumRt.sizeDelta + new Vector2(30, 30);

            this.comboRing = ringGo.AddComponent<Image>();
            this.comboRing.raycastTarget = false;
            this.comboRing.color = new Color(1f, 1f, 1f, 0.0f);
            this.comboRing.type = Image.Type.Filled;
            this.comboRing.fillMethod = Image.FillMethod.Radial360;
            this.comboRing.fillOrigin = 2;
            this.comboRing.fillClockwise = true;
            this.comboRing.fillAmount = 0f;

            // 复用按钮的sprite做环（没素材也不会报错）
            var img = go.GetComponent<Image>();
            if (img != null) this.comboRing.sprite = img.sprite;
        }
    }

    private void OnDrumBtn()
    {
        // 战斗进行中、未暂停、次数>0 才可敲
        DrumBuffInstance inst = DrumMgr.Instance != null ? DrumMgr.Instance.TryHit() : null;
        if (inst == null)
        {
            // 失败反馈：轻微抖动 + fail音
            if (this.drumRt != null)
            {
                this.drumRt.DOKill();
                this.drumRt.DOPunchPosition(new Vector3(12, 0, 0), 0.18f, 10, 1f);
            }
            SoundMgr.Instance.Play(SoundId.ButFail);
            return;
        }

        // 成功敲击：按钮节奏反馈
        if (this.drumRt != null)
        {
            this.drumRt.DOKill();
            this.drumRt.DOPunchScale(new Vector3(0.15f, 0.15f, 0), 0.16f, 10, 1f);
        }

        this.RefreshDrumUI();
    }

    private void RefreshDrumUI()
    {
        if (this.drumBtn == null) return;
        if (DrumMgr.Instance == null || !DrumMgr.Instance.IsEnabled())
        {
            this.drumBtn.gameObject.SetActive(false);
            return;
        }

        int times = DrumMgr.Instance != null ? DrumMgr.Instance.GetCarryTimes() : 0;
        if (this.drumTxt != null)
        {
            this.drumTxt.text = $"敲鼓 x{times}";
        }
        this.drumBtn.interactable = (DrumMgr.Instance != null && DrumMgr.Instance.CanHit());
    }

    private void OnGainDrumBuff(DrumBuffInstance inst)
    {
        if (inst == null) return;

        // 展示本轮获得的BUFF（简化：展示最近一次）
        if (this.drumBuffTxt != null)
        {
            this.drumBuffTxt.DOKill();
            this.drumBuffTxt.text = $"本轮BUFF：{inst.name}";
            this.drumBuffTxt.alpha = 1f;
            this.drumBuffTxt.transform.localScale = Vector3.one;
            this.drumBuffTxt.transform.DOPunchScale(new Vector3(0.08f, 0.08f, 0), 0.18f, 8, 1f);
            this.drumBuffTxt.DOFade(0.15f, 1.8f).SetDelay(1.0f);
        }
    }

    private void OnComboChange(int combo, int tier)
    {
        // 音效：tier越高 pitch越高 + 不同音色（复用已有音效资源）
        int sfxId = (tier >= 3) ? 2002 : (tier >= 2 ? 1009 : 2001);
        float pitch = 1f + (tier - 1) * 0.08f + Random.Range(-0.03f, 0.03f);
        SoundMgr.Instance.PlaySfx(SoundMgr.Instance.GetRefById(sfxId), pitch);

        // 段位跃迁提示
        if (tier > 0 && tier != this.lastComboTier)
        {
            this.lastComboTier = tier;
            if (tier >= 3)
            {
                PromptMgr.Instance.ShowRollPrompt($"连击 {combo}！");
            }
        }

        // combo环：敲击后从满到0（在窗口时间内衰减）
        if (this.comboRing != null && DrumMgr.Instance != null)
        {
            float win = DrumMgr.Instance.GetComboWindowSeconds();
            this.comboRing.DOKill();
            this.comboRing.color = new Color(1f, 1f, 1f, 0.35f);
            this.comboRing.fillAmount = 1f;
            this.comboRing.DOFillAmount(0f, Mathf.Max(0.05f, win)).SetEase(Ease.Linear);
            this.comboRing.DOFade(0f, Mathf.Max(0.05f, win)).SetEase(Ease.Linear);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStartReady()
    {
        this.fightBtn.interactable = true;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnClose()
    {
        // 主动退出：与失败区分，不给任何奖励
        FightMgr.Instance.data.fightStatisticsDate.levelResult = 3;
        PanelOpen.FightBalance(EFightBalanceType.Out);

        // FightMgr.Instance.OnEndFight();
        // PanelMgr.Instance.HidePanel(PanelId.Fight);
        // PanelOpen.Main();
    }
    public override void OnStartNextLevelStep()
    {
        base.OnStartNextLevelStep();
        this.ballView?.OnStartNextLevelStep();
        // this.operateView.OnStartNextLevelStep();

    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();
        this.ballView?.OnStartArrange();

        this.buyBtn.interactable = true;
        this.fightBtn.gameObject.SetActive(!GuideMgr.Instance.IsFirstFight());

        this.RefreshDrumUI();

        // this.operateView.OnStartAttack();

    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        this.ballView?.OnStopArrange();
        this.buyBtn.interactable = false;
        this.fightBtn.gameObject.SetActive(false);
        this.RefreshDrumUI();
        // this.operateView.OnStopAttack();
    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();
        this.ballView?.OnStartAttack();
        this.RefreshDrumUI();

        // this.operateView.OnStartAttack();

    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        this.ballView?.OnStopAttack();
        this.RefreshDrumUI();
        // this.operateView.OnStopAttack();
    }
    // public override void OnLevelStepEnd()
    // {
    //     base.OnLevelStepEnd();
    //     this.ballView?.OnLevelStepEnd();
    //     // this.operateView.OnLevelStepEnd();

    // }

    public override void OnStartFight()
    {
        base.OnStartFight();
        this.ballView?.OnStartFight();
        this.OnChangeBuyMoney();
        this.lastComboTier = 0;
        if (this.drumBuffTxt != null)
        {
            this.drumBuffTxt.text = "";
            this.drumBuffTxt.alpha = 0f;
        }
        if (this.comboRing != null)
        {
            this.comboRing.color = new Color(1f, 1f, 1f, 0f);
            this.comboRing.fillAmount = 0f;
        }
        this.RefreshDrumUI();
        // this.OnChangeExp();
        // this.operateView.OnStartFight();

        // if (GuideMgr.Instance.IsFirstFight())
        // {
        //     this.mapData.fightUIData.maxExp = 7;
        // }

    }
    public override void OnEndFight()
    {
        base.OnEndFight();

        this.ballView?.OnEndFight();
        this.RefreshDrumUI();
        // this.operateView.OnEndFight();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeGuide(EGuideId id)
    {
        if (this && this.isShow && this.isActiveAndEnabled && this.fightBtn && id == EGuideId.ID_10005)
        {
            this.fightBtn.gameObject.SetActive(true);
            GuideMgr.Instance.OnStartGuideById(id, this.fightBtn.gameObject);
        }
    }

}