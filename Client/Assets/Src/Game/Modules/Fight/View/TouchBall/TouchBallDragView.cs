using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 弹力球拖动
/// 长工
/// 2025-05-01 16:03
/// </summary>
public class TouchBallDragView : BaseFightCenter
{
    //
    protected Dictionary<int, BaseTouchBallDragItem> items;
    protected TouchBallData data;
    protected Transform ui;
    protected Transform buildBox;
    private Transform buildUpBox;
    // private Transform GridBox;
    // private Transform heroBox;
    private BaseTouchBallDragItem moveItem;
    protected BaseTouchBallDragItem selectItem;
    protected FightBgItem selectRole;
    private bool isMove;
    protected bool moveItemCanInMap;//移动物件可以放在地图里面
    private bool moveItemInMap;//物件在地图里面
    // private TextMeshProUGUI buildNeedTxt;//
    // private TextMeshProUGUI ballNeedTxt;//
    //
    private float moveChangeX = 10;
    private float moveChangeY = 10;
    private float moveGridX = 1;
    private float moveGridY = 1;
    // private ContactFilter2D contactFilter = new ContactFilter2D();
    // private Collider2D[] overlaps = new Collider2D[8]; // 假设最多有10个重叠的碰撞体
    // private Button buyBuildBtn;
    // private Button buyBallBtn;
    protected List<FightBgItem> touchItems;

    public override void Init()
    {
        base.Init();
        this.data = TouchBallMgr.Instance.data;
        this.items = this.data.pendingItems;

        this.ui = this.transform.Find("middle");
        this.buildBox = ui.Find("buildBox");
        this.buildUpBox = ui.Find("buildUpBox");
        // this.heroBox = this.transform.Find("HeroBox");
        // this.GridBox = this.transform.Find("GridBox");
        // Button btn;
        // btn = ui.Find("btnBox/BuyBuildBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnRefreshByBtn);
        // this.buyBuildBtn = btn;
        // this.meetEffect = btn.transform.Find("meetEffect").gameObject;
        // this.buildNeedTxt = btn.transform.Find("needTxt").GetComponent<TextMeshProUGUI>();

        // btn = ui.Find("btnBox/BuyBallBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnBuyBallBtn);
        // this.buyBallBtn = btn;

        // this.startBtn = btn;
        // this.ballNeedTxt = btn.transform.Find("needTxt").GetComponent<TextMeshProUGUI>();

        // this.moveChangeX = PlayerMgr.Instance.GetGlobalVal(1000004) * GameConfig.Instance.uiSizeY;
        this.moveChangeY = PlayerMgr.Instance.GetGlobalVal(1000006) * GameConfig.Instance.uiSizeY;
        // this.moveGridX = PlayerMgr.Instance.GetGlobalVal(1000006) * GameConfig.Instance.uiSizeY;
        // this.moveGridY = PlayerMgr.Instance.GetGlobalVal(1000007) * GameConfig.Instance.uiSizeY;
        // this.InitMoveItem();
        this.touchItems = new List<FightBgItem>();
    }
    /// <summary>
    /// 
    /// </summary>
    // private void InitMoveItem()
    // {
    //     string url = UIMgr.URL_UI + "Fight/Card/FightCardItemUI";
    //     this.moveItem = UIMgr.Instance.AddPrefab<TouchBallMoveItem>(url, this.buildUpBox.gameObject);
    //     this.moveItem.Hide();
    // }

    public override void Show()
    {
        base.Show();
        TouchBallMgr.Instance.PointerDown += this.OnChangeDown;
        TouchBallMgr.Instance.RefreshItem += this.OnAddItems;
        // FightStatisticsMgr.Instance.ChangeIntegral += this.OnChangeIntegral;
    }
    public override void Hide()
    {
        base.Hide();
        TouchBallMgr.Instance.PointerDown -= this.OnChangeDown;
        // FightStatisticsMgr.Instance.ChangeIntegral -= this.OnChangeIntegral;
        TouchBallMgr.Instance.RefreshItem -= this.OnAddItems;


    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeDown(BaseTouchBallDragItem item)
    {
        if (!this.data.isCanDrag) return;
        if (this.isMove == true)
        {
            return;
        }
        // if (this.isMoveGrid && item.ItemData.gridState != EHeroGridState.Unlock)
        // {
        //     return;
        // }
        // if (item.ItemData.isUse)
        // {
        //     this.OnNuUserRoleItem(item);
        //     // item.ItemData.ClearUse();
        // }
        // if (item.ItemData.gridState == EDragItemState.Pending)
        // {
        //     this.items.Remove(item);
        // }
        // else if (item.ItemData.gridState == EDragItemState.Map)
        // {
        //     this.data.useItems.Remove(item);
        // }
        item.OnDrag();
        // this.selectItem = item;
        // this.selectItem.gameObject.SetActive(false);
        // this.selectItem.Hide();
        // this.moveItem
        // this.selectItem = this.items[index];
        // this.moveItem.SetItemData(item.ItemData);
        // this.moveItem.OnStart(item.transform.position);
        this.moveItem = item;
        this.selectItem = item;
        this.isMove = true;
        // item.SetParent(this.buildUpBox);

        // Debug.Log("拖动");

        // TouchBallMgr.Instance.OnChangeBallSpeed(0.1f);
        // FightMgr.Instance.OnFightTimeSpeed(0.1f);

        // this.monsters.SetState(index, EThreeConsumptionsCellState.Down);
        // bool flag = item.ItemData.gridState == EHeroGridState.Unlock;
        // this.OnChangeDragBox(flag);

    }
    void Update()
    {
        // this.UpdateFish
        if (this.isMove)
        {
            Vector3 vector3 = Input.mousePosition;

            Vector3 pos = vector3;

            // if (this.moveItem.ItemData.gridState == EDragItemState.Pending)
            {
                // pos.x -= this.moveChangeX * GameConfig.Instance.uiSizeY;
                // pos.y += this.moveChangeY;
            }

            // pos.x -= pos.x % this.moveGridX;
            // pos.y -= pos.y % this.moveGridY;
            pos = Vector3Utils.UIToScenesPoint(pos);
            // this.moveItem.OnChangePos(pos);
            (this.moveItem.transform).position = pos;
            this.OnCheckMove(vector3);
            // this.moveItem.transform.localPosition = vector3;
            // Input.GetTouch
            // Debug.Log(Input.GetMouseButton(0));

            // if (Input.GetMouseButtonUp(0))
            if (!Input.GetMouseButton(0))
            {
                this.OnChangeUseItem(pos);
                this.ClearMove();
                this.OnRefreshItemsPos();
            }
        }
    }
    private void ClearMove()
    {
        if (!this.isMove)
        {
            return;
        }
        // this.monsters.SetState(this.selectItem.itemData.index, EThreeConsumptionsCellState.Default);
        // this.moveItem.OnHoming();
        this.isMove = false;
        if (this.moveItem != null)
        {
            // this.moveItem.SetParent(this.buildBox);
            this.moveItem.OnDown();
            // this.moveItem.Hide();
        }
        // if (this.selectItem != null)
        // {
        //     this.selectItem.OnDown();
        // }
        TouchBallMgr.Instance.OnChangeBallSpeed(1);
        // FightMgr.Instance.OnFightTimeSpeed(1);

        // this.selectItem.Show();
        // this.selectItem = null;
        // this.selectMoveItems.Clear();
        // this.isMoveSuccess = false;
        // SeaMgr.Instance.OnChangeStopCamerasNum(false);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCheckMove(Vector3 vector3)
    {
        BaseTouchBallDragItem currItem = this.moveItem;
        // Collider2D[] colliderA = currItem.c2D;

        // 获取碰撞体A的位置和尺寸
        // Vector2 center = colliderA.bounds.center;
        // Vector2 size = colliderA.size;
        // float angle = colliderA.transform.eulerAngles.z; // 2D旋转角度

        bool flag = false;
        // bool flag2 = false;
        // 检测与colliderA重叠的所有碰撞体

        // Collider2D map1 = this.ui.Find("Map/bg/img").GetComponent<Collider2D>();
        // Collider2D map1 = this.data.soliderRangeTF.GetComponent<Collider2D>();
        // Collider2D[] overlaps = this.ui.Find("Map/bg").GetComponentsInChildren<Collider2D>();
        // Collider2D[] overlaps2 = this.ui.Find("Map/bg2").GetComponentsInChildren<Collider2D>();
        // overlaps.AddRange(overlaps2);
        // overlaps.AddRange(this.ui.Find("Map/bg2").GetComponentsInChildren<Collider2D>());
        // ContactFilter2D contactFilter = this.contactFilter;
        // Collider2D[] overlaps = this.overlaps; // 假设最多有10个重叠的碰撞体
        // this.selectItem = null;
        // BaseTouchBallDragItem item = null;

        // item = null;
        // int count;

        // int count = colliderA.OverlapCollider(this.contactFilter, this.overlaps);
        // int colliderLen = colliderA.Length;
        // for (int k = 0; k < colliderLen; k++)
        // {
        //     count = colliderA[k].OverlapCollider(this.contactFilter, this.overlaps);
        //     for (int i = 0; i < count; i++)
        //     {
        //         if (overlaps[i].gameObject.layer == FightEnum.SoliderRangeA)//墙
        //         {
        //             // Debug.Log("墙！");
        //             flag = true;
        //             break;
        //         }
        //     }
        // }
        // Debug.Log("移动位置: " + vector3);
        // this.selectRole = null;
        // ECardTargetType targetType = (ECardTargetType)currItem.ItemData.Ref.targetType;

        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(vector3);
        RaycastHit hit;
        // RaycastHit hit2;
        // if (Physics.Raycast(ray, out hit))
        // if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
        {
            FightBgItem role = hit.collider.gameObject.GetComponent<FightBgItem>();
            if (role != null && role.itemData.camp == ERoleCamp.A)
            {
                this.selectRole = role;
                flag = true;
            }
            //     // Debug.Log("命中物体1: " + hit.collider.gameObject.name + "== targetType=" + targetType);

            //     if (targetType == ECardTargetType.Default)
            //     {

            //     }
            //     else
            //     {
            //         // Vector2 worldPos = Camera.main.ScreenToWorldPoint(vector3);
            //         // RaycastHit2D hit2 = Physics2D.Raycast(worldPos, Vector2.zero, 0, FightEnum.RoleLM);
            //         // if (hit2.collider != null)
            //         // {
            //         //     Debug.Log($"✓ 2D射线命中: {hit2.collider.name}");
            //         //     Debug.Log($"命中点: {hit2.point}");
            //         //     Debug.Log($"碰撞体类型: {hit2.collider.GetType()}");
            //         //     flag = true;
            //         // }
            //         // else
            //         // {
            //         //     Debug.Log("✗ 2D射线没有命中");
            //         // }


            //     }
        }

        // else
        // {
        //     // Debug.Log("没有命中物体: ");
        // }
        // if (!flag)
        // {
        //     if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.RoleLM))
        //     {
        //         Solider role = hit.collider.gameObject.GetComponent<Solider>();
        //         if (role != null && role.Camp == ERoleCamp.A)
        //         {
        //             flag = true;
        //             this.selectRole = role;
        //             // Debug.Log("命中物体2: " + hit.collider.gameObject.name + "== targetType=" + targetType);
        //         }
        //     }
        // }

        // Vector2 worldPos = Camera.main.ScreenToWorldPoint(vector3);
        // RaycastHit2D hit = Physics2D.Raycast(worldPos, Vector2.zero, 0, FightEnum.SoliderRangeALM);

        // if (hit.collider != null)
        // {
        //     Debug.Log($"✓ 2D射线命中: {hit.collider.name}");
        //     Debug.Log($"命中点: {hit.point}");
        //     Debug.Log($"碰撞体类型: {hit.collider.GetType()}");
        //     flag = true;
        // }
        // else
        // {
        //     Debug.Log("✗ 2D射线没有命中");
        // }
        foreach (var item in this.touchItems)
        {
            item.OnChangeBgColor(ETouchBallTouchState.Default);
        }
        this.touchItems.Clear();
        this.moveItemInMap = flag;
        if (flag)
        {
            this.selectRole.OnChangeBgColor(ETouchBallTouchState.Touch);
            this.touchItems.Add(this.selectRole);

            List<Vector2Int> indexs = currItem.ItemData.indexs;
            int length = indexs.Count;
            FightBgItem bgItem;
            for (int i = 0; i < length; i++)
            {
                bgItem = this.mapData.fightBgData.GetBgItemByXY(this.selectRole.itemData, indexs[i]);
                if (bgItem != null)
                {
                    bgItem.OnChangeBgColor(ETouchBallTouchState.Touch);
                    // SoliderMgr.Instance.OnAddSolider(bgItemData);
                    this.touchItems.Add(bgItem);
                }
            }

            // Debug.Log("释放==" + this.selectItem.ItemData.Ref.name);
        }

    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnChangeUseItem(Vector3 vector3)
    {
        if (this.moveItemInMap)
        {
            BaseTouchBallDragItem currItem = this.moveItem;
            // ECardTargetType targetType = (ECardTargetType)this.moveItem.ItemData.Ref.targetType;
            // if (targetType == ECardTargetType.Default)
            // {
            //     Vector3 vector3 = Input.mousePosition;
            if (this.selectRole)
            {
                // Vector3 pos = Vector3Utils.UIToScenesPoint(vector3);
                SoliderMgr.Instance.OnAddSolider(this.selectRole.itemData);
                List<Vector2Int> indexs = currItem.ItemData.indexs;
                int length = indexs.Count;
                FightBgItemData bgItemData;
                for (int i = 0; i < length; i++)
                {
                    bgItemData = this.mapData.fightBgData.GetBgItemDataByXY(this.selectRole.itemData, indexs[i]);
                    if (bgItemData != null)
                    {
                        SoliderMgr.Instance.OnAddSolider(bgItemData);
                    }
                }

            }
            foreach (var item in this.touchItems)
            {
                item.OnChangeBgColor(ETouchBallTouchState.Default);
            }

            // }
            // else
            // {
            //     PromptMgr.Instance.ShowRollPrompt("Successfully used");
            // }
            // CardRef building = this.moveItem.ItemData.Ref;
            // SkillRef skillRef = SkillMgr.Instance.GetRef(building.skillID);
            // ESkillType skillType = (ESkillType)skillRef.type;
            // bool flag = false;
            // switch (skillType)
            // {
            //     case ESkillType.Egg:
            //         flag = true;
            //         // Vector3 vector3 = Input.mousePosition;
            //         // vector3.y += this.moveChangeY;
            //         // Vector3 pos = Vector3Utils.UIToScenesPoint(vector3);
            //         Vector3 pos = vector3;
            //         SoliderMgr.Instance.OnAddSolider(this.moveItem.ItemData.Ref, pos, ERoleCamp.A);
            //         break;
            //     case ESkillType.Upgrade:
            //         if (SoliderMgr.Instance.CanUpSolider(this.selectRole.ItemData.Ref))
            //         {
            //             this.mapData.skillData.OnUserSkillBySoliderData(this.selectRole.ItemData, skillRef);
            //             SoliderMgr.Instance.OnUpdataSolider(this.selectRole, skillRef);
            //             flag = true;
            //         }
            //         break;
            //     default:
            //         if (TouchBallMgr.Instance.CanUseCard(building, this.selectRole))
            //         {
            //             this.mapData.skillData.OnUserSkillBySoliderData(this.selectRole.ItemData, skillRef);
            //             this.mapData.skillData.OnUserCardBySolider(this.selectRole, building);
            //             flag = true;
            //         }
            //         break;
            // }

            // this.moveItem = null;
            // if (flag)
            {
                // PromptMgr.Instance.ShowRollPrompt(building.des);
                // this.selectItem.ItemData.cardItemData.OnChangeNum(-1);
                // if (this.selectItem.ItemData.cardItemData.num == 0)
                {
                    this.RemoveItem(this.selectItem);
                    this.selectItem = null;
                }
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnRefreshItemsPos()
    {
        // return;
        int gridw = 0;
        int len = this.items.Count;
        if (len == 0)
        {
            return;
        }
        int maxW = GameConfig.Instance.uiWidth - 40;
        // BaseTouchBallDragItem item;
        int space = 0;
        foreach (var item in this.items.Values)
        {
            item.transform.SetAsLastSibling();
            gridw += item.GetW();
        }
        // for (int i = 0; i < len; i++)
        // {
        //     item = this.items[i];
        //     item.transform.SetAsLastSibling();
        //     gridw += item.GetW();
        // }
        if (len > 1)
        {

            // space = (int)((maxW - gridw) / (len - 1) * GameConfig.Instance.uiSizeY);
            space = (int)((maxW - gridw) / (len - 1));
        }
        // Debug.Log("space=" + space + "gridw=" + gridw);
        // if (space < 0)
        // {
        //     space = 0;
        // }
        // else 
        if (space > 100)
        {
            space = 100;
        }
        float startX = 0;
        if (space >= 0)
        {
            startX = maxW - gridw - space * (len - 1);
        }
        // int allW = 0;
        float lastW = 0;
        float lastx = (startX - maxW) / 2f;
        // for (int i = 0; i < len; i++)
        foreach (var item in this.items.Values)
        {
            // item = this.items[i];
            // allW += item.GetW() + space;

            // item.transform.localPosition = new Vector3((lastW + item.GetW()) / 2 + lastx, 0, 0);
            item.SetPos(new Vector2((lastW + item.GetW()) / 2 + lastx, 0));
            lastW = item.GetW();
            lastx = item.transform.localPosition.x + space;
        }
        // lastx -= space;
        // Debug.Log("lastx=" + lastx);

        // Vector3 pos = this.buildBox.localPosition;
        // pos.x = -(gridw + space * (len - 1)) / 2 - 140;
        // this.buildBox.localPosition = pos;

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRefreshByBtn()
    {
        // int val = this.data.GetBuildPrice();
        // if (!FightStatisticsMgr.Instance.HasIntegral(val, true))
        // {
        //     SoundMgr.Instance.Play(SoundId.ButFail);
        //     return;
        // }
        // this.OnRefreshItems();

        // this.data.buildBuyNum++;
        // this.OnChangeBuildMoney();

        // FightStatisticsMgr.Instance.OnChangeIntegral(-val);

        // this.OnChangeRefreshMeetEffect();
    }

    protected virtual void OnAddItems()
    {
        this.RemoveItems();

        // int length = this.mapData.enemyData.choiceNumsRef.maxNum;
        // int max = PlayerMgr.Instance.GetGlobalVal(1000004);
        // if (this.items.Count + length >= max)
        // {
        //     length = max - this.items.Count;
        //     if (length == 0)
        //     {
        //         return;
        //     }
        // }
        // BaseTouchBallDragItem item;
        // TouchBallDragItemData itemData;
        // TouchBallDragItemData[] itemDatas = new TouchBallDragItemData[length];
        // CardRef[] Refs = this.mapData.enemyData.GetCardList(length);
        // this.mapData.enemyData.OnAddCards(this.mapData.enemyData.cardDatasA, Refs);

        // string url;
        // Dictionary<int, CardItemData> cardRefsB
        // this.data.cubeTimes++;
        // CubeRef cubeRef = FightDragMgr.Instance.GetRefByTimes(this.data.cubeTimes);

        // int index = 0;
        // if (this.data.choiceNumsRef.cards != null)
        // {
        //     index = this.data.choiceNumsRef.cards.Length;
        //     for (int i = 0; i < index; i++)
        //     {
        //         itemData = new TouchBallDragItemData();
        //         ChoiceRef choiceRef = ThreeChoiceMgr.Instance.GetRef(this.data.choiceNumsRef.cards[i]);
        //         itemData.SetRef(TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId));
        //         itemDatas[i] = itemData;
        //     }
        // }
        // int length = 3;

        this.OnRefreshItems();
        this.OnRefreshItemsPos();

    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnRefreshItems()
    {
        int length;
        int index = this.items.Count;
        // length = this.mapData.enemyData.cardDatasA.Count - index;
        string url;
        // url = UIMgr.URL_UI + "Fight/Card/FightCardItemUI";
        length = 3;
        BaseTouchBallDragItem item;
        TouchBallDragItemData itemData;
        // foreach (var cardData in this.mapData.enemyData.cardDatasA.Values)

        for (int i = 0; i < length; i++)
        {
            // if (this.items.ContainsKey(cardData.id))
            // {
            //     item = this.items[cardData.id];
            //     item.OnChangeNum();
            // }
            // else
            index = this.items.Count;
            {
                itemData = new TouchBallDragItemData();
                itemData.SetGridType(TouchBallMgr.Instance.GetGridItemDataType());
                itemData.id = index + 1;
                // itemData.SetItemData(cardData);
                url = TouchBallEnum.GetHeroUrlByType(itemData.gridType);

                item = UIMgr.Instance.AddPrefab<BaseTouchBallDragItem>(url, this.buildBox.gameObject);
                item.name = "build" + (this.items.Count);
                this.items.Add(itemData.id, item);
                item.SetItemData(itemData);
            }
        }
    }
    /// <summary>
    /// 改变积分
    /// </summary>
    // protected virtual void OnChangeIntegral()
    // {
    //     int needBallVal = this.data.GetBallPrice();
    //     int needBuildVal = this.data.GetBuildPrice();
    //     this.ballNeedTxt.color = FightStatisticsMgr.Instance.HasIntegral(needBallVal, false) ? Color.green : Color.red;
    //     this.buildNeedTxt.color = FightStatisticsMgr.Instance.HasIntegral(needBuildVal, false) ? Color.green : Color.red;
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnChangeBallMoney()
    // {
    //     this.ballNeedTxt.text = "" + this.data.GetBallPrice();
    // }
    // private void OnChangeBuildMoney()
    // {
    //     this.buildNeedTxt.text = "" + this.data.GetBuildPrice();
    // }
    protected void RemoveItems()
    {
        foreach (var item in this.items.Values)
        {
            item.Hide();
            // item.Dispose();
        }
        this.items.Clear();
    }
    protected void RemoveItem(BaseTouchBallDragItem item)
    {
        int id = item.ItemData.id;
        this.items.Remove(id);
        this.mapData.enemyData.cardDatasA.Remove(id);
        item.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnBuyBallBtn()
    {
        // int val = this.data.GetBallPrice();
        // if (!FightStatisticsMgr.Instance.HasIntegral(val, true))
        // {
        //     SoundMgr.Instance.Play(SoundId.ButFail);
        //     return;
        // }


        // TouchBallMgr.Instance.OnAddBall(this.ballNeedTxt.transform.position);

        // this.data.ballBuyNum++;
        // this.OnChangeBallMoney();

        // FightStatisticsMgr.Instance.OnChangeIntegral(-val);
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnShake()
    {
        // if (FightStatisticsMgr.Instance.HasIntegral(this.data.GetBallPrice(), false))
        // {
        //     this.buyBallBtn.transform.DOShakeRotation(0.5F, 20, 20, 30);
        // }
        // if (FightStatisticsMgr.Instance.HasIntegral(this.data.GetBuildPrice(), false))
        // {
        //     this.buyBuildBtn.transform.DOShakeRotation(0.5F, 20, 10, 30);
        // }
        if (this.items.Count == 0)
        {
            return;
        }
        BaseTouchBallDragItem item = this.items[NumberUtils.GetRange(0, this.items.Count)];
        item.DOShake();
        // foreach (var item in this.items)
        // {
        //     item.DOShake();
        // }
    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();

        this.OnAddItems();
        this.data.isCanDrag = true;

    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        this.data.isCanDrag = false;
        this.ClearMove();
        this.OnRefreshItemsPos();
    }
    public override void OnStartAttack()
    {
        base.OnStartAttack();

    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();


    }
    public override void OnStartFight()
    {
        base.OnStartFight();

        // this.OnBuyBallBtn();
        // TouchBallMgr.Instance.OnAddBall(Vector3.zero);

        // this.OnChangeBallMoney();
        // this.OnChangeBuildMoney();
        // this.OnChangeIntegral();

        // TimeManager.Instance.Loop(2f, OnShake);
    }
    public override void OnEndFight()
    {
        base.OnEndFight();

        if (this.isMove)
        {
            this.moveItem.Hide();
            this.moveItem = null;
        }
        this.ClearMove();
        this.RemoveItems();
        TimeManager.Instance.RemoveLoop(this.OnShake);
    }

}