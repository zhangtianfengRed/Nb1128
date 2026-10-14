using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 3选1
/// 长工
/// 2024-09-27 10:05
/// </summary>
public class ThreeChoiceView : BaseView
{
    private static readonly Color TransparentBlockerColor = new Color(0f, 0f, 0f, 0f);

    //
    private MapData data;

    private ThreeChoiceItem[] items;

    //
    // private Transform box;
    // private Transform ChoiceBox;
    // private Transform BtnBox;
    // private ContactPinRole role;
    //
    private List<ThreeChoiceItemData> itemDatas;
    //
    // private ThreeChoiceItemData itemData;
    // private ThreeChoiceWeaponItem wqObj;
    //
    private int timeInterval = 15;
    // private int currTime = 0;
    //
    private TextMeshProUGUI refreshTimesTxt;
    private Image inputBlocker;
    // protected FightTopView topView;
    // protected TextMeshProUGUI moneyTxt;

    public override void Init()
    {
        base.Init();
        this.panelId = PanelId.ThreeChoice;
        this.EnsureInputBlocker();
        this.data = FightMgr.Instance.data;
        // this.items = new List<ThreeChoiceItem>();
        this.itemDatas = new List<ThreeChoiceItemData>();

        Button btn;
        // btn = this.transform.Find("bottom/ReadyBtn").GetComponentInChildren<Button>();
        // btn.onClick.AddListener(this.OnReady);
        // btn = this.transform.Find("bottom/BtnBox/OpenBtn").GetComponentInChildren<Button>();
        // btn.onClick.AddListener(this.OnOpenSocket);
        btn = this.transform.Find("bottom/BtnBox/RefreshBtn").GetComponentInChildren<Button>();
        btn.onClick.AddListener(this.OnRefresh);
        // btn = this.transform.Find("bottom/BtnBox/MergeBtn").GetComponentInChildren<Button>();
        // btn.onClick.AddListener(this.OnMerge);

        // this.gameObject.SetActive(false);

        // this.box = this.transform.Find("bottom/box");
        // this.ChoiceBox = this.transform.Find("bottom/ChoiceBox");
        // this.BtnBox = this.transform.Find("bottom/BtnBox");
        this.items = this.transform.Find("middle/ChoiceBox").GetComponentsInChildren<ThreeChoiceItem>();
        this.refreshTimesTxt = this.transform.Find("bottom/BtnBox/RefreshBtn").GetComponentInChildren<TextMeshProUGUI>();
        // this.moneyTxt = this.transform.Find("bottom/OtherBox/moneyBox/moneyTxt").GetComponent<TextMeshProUGUI>();
        this.InitRole();
        // this.InitItems();

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitRole()
    {

        //     string url = "Prefab/Fight/Role/FightRole1";
        //     ContactPinRole role = UIMgr.Instance.AddPrefab<ContactPinRole>(url, this.transform.Find("middle/Role").gameObject);
        //     // this.role = this.transform.GetComponentInChildren<ContactPinRole>();
        //     this.role = role;

        ThreeChoiceItem item;
        //     // Transform box = this.transform.Find("box/box");
        int length = this.items.Length;

        for (int i = 0; i < length; i++)
        {
            item = this.items[i];
            // this.items.Add(item);
            item.Init();
            this.itemDatas.Add(new ThreeChoiceItemData() { index = i });

        }

    }
    public override void Show()
    {
        base.Show();
        // this.role.Show();

        // FightStatisticsMgr.Instance.ChangeFightMoney += this.OnChangeFightMoney;
        ThreeChoiceMgr.Instance.BuyItem += this.OnBuyItem;
        // PlayerMgr.Instance.ChangeMoney += this.OnChangeMoneyRed;

        // this.OnShowMoney();
        // this.topView = FightTopView.GetView(this.transform.Find("top/Box").gameObject);
        // this.topView.Show();
        this.InitData();
        this.InitRefreshTimesTxt();
        // this.OnChangeFightMoney();
        // this.role.OnStartRotate();
        // this.OnChangeMoneyRed();
    }
    public override void Hide()
    {
        // if (!this.isShow)
        // {
        //     return;
        // }
        base.Hide();
        // this.role.Hide();
        ThreeChoiceMgr.Instance.BuyItem -= this.OnBuyItem;
        // FightStatisticsMgr.Instance.ChangeFightMoney -= this.OnChangeFightMoney;

        // PlayerMgr.Instance.ChangeMoney -= this.OnChangeMoneyRed;
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        this.OnChangeItems();
        // this.OnStart();
        // this.topView.SetTime(this.timeInterval, this.OnBuyEnd);

        // FightUIMgr.Instance.OnChangeReviveHp(this.data.enemyData.AHero.reviveHp, ERoleCamp.A);
        // FightUIMgr.Instance.OnChangeReviveHp(this.data.enemyData.BHero.reviveHp, ERoleCamp.B);

        // this.topView.InitData(this.data.enemyData.AHero, ERoleCamp.A);
        // this.topView.InitData(this.data.enemyData.BHero, ERoleCamp.B);

        // this.topView.OnStartAttack();


        // this.topView.OnStartNextLevelStep();
        // this.currTime = this.timeInterval;
        // TimeManager.Instance.Loop(1, timeInterval, this.OnChangeTime);
        // this.OnChangeTime();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitRefreshTimesTxt()
    {
        this.refreshTimesTxt.text = "Refresh(" + this.data.fightStatisticsDate.refreshTimes + ")";
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeTime()
    // {
    //     this.timeTxt.text = this.currTime.ToString();
    //     this.currTime--;
    //     if (this.currTime < 0)
    //     {
    //         this.OnBuyEnd();
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnBuyItem(ThreeChoiceItem item)
    {
        ThreeChoiceItemData itemData = item.itemData;
        // if (itemData.type == EChoiceType.Hero)
        // {
        //     HeroMgr.Instance.OnAddHeroRef(itemData.targetRef as HeroRef, item.transform.position);
        // }
        // else
        // {
        //     SkillMgr.Instance.OnChangeSkill(itemData.skillRef, true);
        //     ESkillType eSkillType = (ESkillType)itemData.skillRef.type;

        //     switch (eSkillType)
        //     {
        //         case ESkillType.ZJSP:
        //             int length = NumberUtils.GetRange(itemData.skillRef.para1, itemData.skillRef.para2 + 1);
        //             List<HeroRef> heroRefs = HeroMgr.Instance.GetRandomOtherHero(length);
        //             Vector3 pos = item.transform.position;
        //             // for (int i = 0; i < length; i++)
        //             // {
        //             //     HeroMgr.Instance.OnAddHeroRef(heroRefs[i], pos);
        //             // }
        //             HeroMgr.Instance.OnAddHeroRefs(heroRefs, pos);

        //             // HeroMgr.Instance.OnReplace(this.data.enemyData.heroDatas, skillRef.para2, skillRef.para1);
        //             break;
        //         case ESkillType.BuyHero:
        //             PanelOpen.ThreeChoiceHero();
        //             break;
        //         default:
        //             HeroMgr.Instance.OnArrangeHeros();
        //             break;
        //     }
        // }

        this.OnBuyEnd();
        // this.data.enemyData.OnChangeHeroData()
        // int price = itemData.price;
        // if (!FightStatisticsMgr.Instance.HasIntegral(price, true))
        // {
        //     return;
        // }
        // FightStatisticsMgr.Instance.OnChangeIntegral(-price);
        // this.itemData = itemData;
        // this.OnStop();
        // this.ChoiceBox.gameObject.SetActive(false);
        // this.role.OnStopRotate();

        // this.OnAddWeapon();

        // Transform oldIcon = item.GetIcon();
        // Debug.Log((oldIcon as RectTransform).rect.size);
        // GameObject iconObj = GameObject.Instantiate(oldIcon.gameObject, GameUI.Instance.tip.transform);
        // iconObj.transform.position = oldIcon.position;
        // iconObj.transform.localScale = (oldIcon.lossyScale.x / iconObj.transform.parent.lossyScale.x) * Vector3.one;
        // Vector3 toPos = FightMgr.Instance.data.enemyData.weaponData.nextWeaponPos.position;
        // toPos = Vector3Utils.ScenesToUIPoint(toPos);
        // iconObj.transform.DOScale(Vector3.zero, 1);
        // iconObj.transform.DOMove(toPos, 1).OnComplete(() =>
        // {
        //     GameObject.Destroy(iconObj);
        // this.OnBuyEnd();
        // });
        // IconImage.ShowView(itemData.iconUrl, item.GetIconPos(), FightMgr.Instance.data.enemyData.weaponData.nextWeaponPos, this.OnAddWeapon);
        // if (this.data.fightStatisticsDate.isWeapon)
        // {
        //     this.data.fightStatisticsDate.isWeapon = false;
        //     InitData();
        // }
        // else
        // {
        // this.OnClose();
        // }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeItems()
    {
        // if (NumberUtils.GetSuccessProbability(500))
        // {
        //     ThreeChoiceMgr.Instance.OnChangeItemDatasByType(itemDatas, EChoiceType.Hero);
        // }
        // else
        // {
        //     if (NumberUtils.GetSuccessProbability(200))
        //     {
        //         ThreeChoiceMgr.Instance.OnChangeItemDatasByType(itemDatas, EChoiceType.Poker);
        //     }
        //     else
        //     {
        //         ThreeChoiceMgr.Instance.OnChangeItemDatasByType(itemDatas, EChoiceType.Skill);
        //     }
        // }
        // if (this.data.fightStatisticsDate.isWeapon)
        // {
        ThreeChoiceMgr.Instance.OnChangeItemDatasByType(itemDatas, EChoiceType.Skill);
        // }
        // else
        // {
        //     ThreeChoiceMgr.Instance.OnChangeItemDatas(itemDatas);
        // }
        int length = this.itemDatas.Count;

        for (int i = 0; i < length; i++)
        {
            this.items[i].Show(this.itemDatas[i]);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnBuyEnd()
    {
        // if (this.wqObj != null)
        // {
        //     this.wqObj.Hide();
        //     this.wqObj = null;
        // }
        // ThreeChoiceMgr.Instance.OnAddWeapon(itemData);
        // if (itemData.type == EChoiceType.Weapon)
        // {
        //     WeaponMgr.Instance.OnAddWeaponById(itemData.Ref.weaponId);
        // }
        // else if (itemData.type == EChoiceType.Frontweapon)
        // {
        //     FrontWeaponMgr.Instance.OnAddWeaponById(itemData.Ref.weaponId);
        // }
        // CompoundMgr.Instance.OnIssuingCards(10);
        // if (FightUIMgr.Instance.OnCheckExpUp())
        // {
        //     this.OnChangeItems();
        //     return;
        // }

        this.OnClose();

        // FightMgr.Instance.OnLevelStepEnd();
        // PanelOpen.Fight();
    }
    protected override void OnClose()
    {
        base.OnClose();
        // FightMgr.Instance.OnLevelStepEnd();

        // FightMgr.Instance.OnStartNextLevelStep();
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnAddWeapon()
    // {
    //     if (itemData.type == EChoiceType.Weapon)
    //     {
    //         WeaponMgr.Instance.OnAddWeaponById(itemData.Ref.weaponId);
    //     }
    //     else if (itemData.type == EChoiceType.Frontweapon)
    //     {
    //         FrontWeaponMgr.Instance.OnAddWeaponById(itemData.Ref.weaponId);
    //     }
    //     CompoundMgr.Instance.OnIssuingCards(10);

    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnReroll()
    // {
    //     // int price = 1;
    //     // if (!FightStatisticsMgr.Instance.HasIntegral(price, true))
    //     // {
    //     //     return;
    //     // }
    //     // FightStatisticsMgr.Instance.OnChangeIntegral(-price);

    //     // if (!PlayerMgr.Instance.HasMoney(price))
    //     // {
    //     //     return;
    //     // }
    //     // PlayerMgr.Instance.UpdataMoney(-price);

    //      this.OnChangeItems();
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeMoneyRed()
    // {
    //     Text text = this.transform.Find("box/top/box").GetComponentInChildren<Text>();
    //     text.text = NumberUtils.FormatNumber(PlayerMgr.Instance.vo.Money);
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnReady()
    {
        // this.topView.OnStopAttack();
        // TimeManager.Instance.RemoveTask(this.OnChangeTime);
        this.OnBuyEnd();
    }
    /// <summary>
    /// 刷新
    /// </summary>
    private void OnRefresh()
    {
        int val = 1;
        if (!FightStatisticsMgr.Instance.HasRefreshTimes(val, true))
        {
            return;
        }
        // FightStatisticsMgr.Instance.OnChangeRefreshTimes(-val);
        this.InitData();
        this.InitRefreshTimesTxt();
    }
    /// <summary>
    /// 开孔
    /// </summary>
    private void OnOpenSocket()
    {
        int val = 20;
        if (!FightStatisticsMgr.Instance.HasFightMoney(val))
        {
            return;
        }
        FightStatisticsMgr.Instance.OnChangeFightMoney(-val);

        // this.role.OnOpenSocket();
    }
    /// <summary>
    /// 合成
    /// </summary>
    private void OnMerge()
    {
        int val = 10;
        if (!FightStatisticsMgr.Instance.HasFightMoney(val))
        {
            return;
        }
        // FightStatisticsMgr.Instance.OnChangeFightMoney(100);

        bool flag;
        bool flag2 = false;
        // HeroWeaponItemData itemData;
        // int length = this.role.itemData.wItemDatas.Count - 1;
        // for (int i = length; i > 0; i--)
        // {
        //     itemData = this.role.itemData.wItemDatas[i];
        //     flag = this.OnCheckSynthesis(itemData);
        //     if (flag)
        //     {
        //         // i = this.role.itemData.wItemDatas.IndexOf(itemData);
        //         i = this.role.itemData.wItemDatas.Count;
        //         flag2 = true;
        //     }
        // }
        // for (int i = 0; i < length; i++)
        // {
        //     itemData = this.role.itemData.wItemDatas[i];
        //     flag = this.OnCheckSynthesis(itemData);
        //     if (flag)
        //     {
        //         length = this.role.itemData.wItemDatas.Count - 1;
        //         flag2 = true;
        //     }
        // }
        if (!flag2)
        {
            PromptMgr.Instance.ShowRollPrompt("没有相同品质的武器");
        }
        else
        {
            FightStatisticsMgr.Instance.OnChangeFightMoney(-val);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeFightMoney()
    // {
    //     this.moneyTxt.text = FightMgr.Instance.data.fightStatisticsDate.money.ToString();
    // }
    /// <summary>
    /// 
    /// </summary>
    private void OnShowMoney()
    {
        Transform moneyBoxParent = this.transform.Find("box/top/moneyBox");
        Transform moneyBox = FightMgr.Instance.data.fightStatisticsDate.moneyBox;
        moneyBox.SetParent(moneyBoxParent);
        // moneyBox.localPosition = Vector3.zero;
    }

    private void EnsureInputBlocker()
    {
        if (this.inputBlocker == null)
        {
            Transform existing = this.transform.Find("__InputBlocker");
            if (existing != null)
            {
                this.inputBlocker = existing.GetComponent<Image>();
            }
        }

        if (this.inputBlocker == null)
        {
            GameObject blockerObj = new GameObject("__InputBlocker", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            blockerObj.transform.SetParent(this.transform, false);
            this.inputBlocker = blockerObj.GetComponent<Image>();
        }

        if (this.inputBlocker == null)
        {
            return;
        }

        RectTransform rect = this.inputBlocker.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
        rect.localPosition = Vector3.zero;
        this.inputBlocker.color = TransparentBlockerColor;
        this.inputBlocker.raycastTarget = true;
        this.inputBlocker.transform.SetSiblingIndex(0);
    }
}
