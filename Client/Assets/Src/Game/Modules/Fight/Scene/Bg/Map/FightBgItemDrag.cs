using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// z
/// 长工
/// 2025-11-09 10:33
/// </summary>
public class FightBgItemDrag : BaseUI, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    private const float InfoClickMoveTolerance = 18f;

    private bool isStop = false;
    protected bool isDrag = false;
    //
    private Vector3 initPos;
    //
    protected FightBgItem bgItem;
    private float moveChangeY = 10;
    private List<Vector3> initPoss;
    //共享
    private FightBgItemData shareBgItemData;
    private bool infoPointerTracking;
    private bool infoPointerIsTouch;
    private int infoPointerFingerId = -1;
    private Vector2 infoPointerDownPosition;
    private int lastInfoOpenFrame = -1;
    private readonly RaycastHit[] infoRaycastHits = new RaycastHit[32];

    /// <summary>
    /// 从“任意士兵”开始拖拽：任意士兵被拖拽即视为其所属地块（小队）被拖拽
    /// </summary>
    public bool TryBeginDragBySolider(Solider solider)
    {
        if (this.isStop)
        {
            return false;
        }
        if (solider == null || solider.Camp != ERoleCamp.A)
        {
            return false;
        }
        if (solider.ItemData == null || solider.ItemData.bgItemData == null)
        {
            return false;
        }

        var vec = solider.ItemData.bgItemData.XY;
        FightBgItem item = FightMgr.Instance.data.fightBgData.GetBgItemByXY(vec);
        if (item == null)
        {
            return false;
        }
        if (item.itemData == null || item.itemData.camp != ERoleCamp.A)
        {
            return false;
        }

        this.bgItem = item;

        this.initPoss.Clear();
        List<Solider> roles = this.bgItem.itemData.roles;
        if (roles == null || roles.Count == 0)
        {
            this.bgItem = null;
            return false;
        }
        this.initPos = this.bgItem.transform.position;
        foreach (var r in roles)
        {
            r.OnChangeOrder(FightEnum.OrdeDragRole);
            this.initPoss.Add(r.transform.position);
        }
        Debug.Log("----开始拖动(士兵起拖=>小队拖拽)");
        TileEffectTip.Hide();
        this.isDrag = true;
        FightRealtimeOverlayView.Instance?.ShowCounterRelationsForRoles(roles);
        return true;
    }

    public override void Init()
    {
        base.Init();
        // this.solider = this.transform.GetComponent<FightBgItem>();
        this.moveChangeY = PlayerMgr.Instance.GetGlobalVal(1000006) * GameConfig.Instance.uiSizeY;
        this.initPoss = new List<Vector3>();
        this.shareBgItemData = new FightBgItemData();
    }
    public override void Show()
    {
        base.Show();
        this.isStop = false;
        this.ResetInfoPointerTracking();
    }
    public override void Hide()
    {
        base.Hide();
        this.isStop = true;
        this.ResetInfoPointerTracking();
        TileEffectTip.Hide();
        FightRealtimeOverlayView.Instance?.HideCounterRelationsImmediate();
        this.OnResetRoles();
        this.OnReset();
    }
    public virtual void OnEndDrag(PointerEventData eventData)
    {
        if (!this.isDrag)
        {
            return;
        }

        Debug.Log("----拖动结束");
        // throw new System.NotImplementedException();
        Vector3 vector3 = this.GetMousePosition();
        // vector3.y += this.moveChangeY;
        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(vector3);
        RaycastHit hit;
        // if (Physics.Raycast(ray, out hit))
        // if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        // FightBgItem selectRole = null;

        FightBgItem solider = this.bgItem;
        bool flag = false;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
        {
            FightBgItem role = hit.collider.gameObject.GetComponent<FightBgItem>();
            if (role != null && role != solider && role.itemData.camp == ERoleCamp.A)
            {
                SoliderCenter soliderCenter = null;
                if (role.itemData.camp == ERoleCamp.A)
                {
                    soliderCenter = Object.FindObjectOfType<SoliderCenter>();
                }
                
                if ((solider.itemData.HasFinalStar && role.itemData.HasCard())
                    || (role.itemData.HasFinalStar && solider.itemData.HasCard()))
                {
                    PromptMgr.Instance.ShowRollPrompt("三星已是最终形态，无法放置在增益地块上");
                    this.OnResetRoles();
                    this.OnReset();
                    return;
                }
                if (soliderCenter != null && soliderCenter.TryMergeSquads(solider.itemData, role.itemData))
                {
                    this.OnReset();
                    return;
                }
                if (role.itemData.id == 0)
                {
                    // 拖放到空地块：先保存原地块，然后复制角色
                    FightBgItemData sourceBgItemData = solider.itemData; // 保存原地块引用
                    role.itemData.CopyAndReset(solider.itemData);
                    
                    // 更新新地块的颜色和触发逻辑
                    if (soliderCenter != null)
                    {
                        soliderCenter.CheckCardTriggerOnAddRolePublic(role.itemData);
                    }
                    
                    // 更新原地块的颜色（因为角色被移走了）
                    if (soliderCenter != null && sourceBgItemData != null)
                    {
                        soliderCenter.CheckCardTriggerOnAddRolePublic(sourceBgItemData);
                    }
                }
                else
                {
                    // 交换地块：保存原地块引用
                    FightBgItemData sourceBgItemData = solider.itemData;
                    this.shareBgItemData.Copy(solider.itemData);
                    solider.itemData.CopyAndUseRole(role.itemData);
                    role.itemData.CopyAndUseRole(this.shareBgItemData);
                    
                    // 更新新地块的颜色和触发逻辑
                    if (soliderCenter != null)
                    {
                        soliderCenter.CheckCardTriggerOnAddRolePublic(role.itemData);
                    }
                    
                    // 更新原地块的颜色（角色可能被移走或交换）
                    if (soliderCenter != null && sourceBgItemData != null)
                    {
                        soliderCenter.CheckCardTriggerOnAddRolePublic(sourceBgItemData);
                    }
                }
                SoundMgr.Instance.Play(SoundId.DragEnd_Solider);

                flag = true;
                // selectRole = role;
                // Debug.Log("命中物体2: " + hit.collider.gameObject.name + "== targetType=" + targetType);
            }
        }
        // if (selectRole == null)
        // {
        //     if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
        //     {
        //         FightBgItem item = hit.collider.gameObject.GetComponent<FightBgItem>();
        //         if (item != null && item.itemData.isEmpty == false && item.itemData.camp == ERoleCamp.A)
        //         {
        //             solider.ItemData.SetBgItemData(item.itemData);
        //             // selectRole = role;
        //             this.transform.position = item.itemData.GetPoint();
        //             // Debug.Log("命中物体2: " + hit.collider.gameObject.name);
        //             // return;
        //             flag = true;
        //         }

        //     }
        // }
        // else
        // {//合成
        // }
        if (!flag)
        // if (!Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.SoliderRangeALM))
        {
            // this.transform.position = this.initPos;
            this.OnResetRoles();
        }
        FightRealtimeOverlayView.Instance?.HideCounterRelationsDelayed();
        this.OnReset();
        // isDrag = false;
        // FunctionUtils.SetLayer(this.gameObject, FightEnum.Role);
        // solider.OnChangeOrder(this.transform.position.y);
        // solider.ItemData.currPos = this.transform.position;


        //开始拖动
        // if (UpCall != null)
        // {
        //     UpCall(transform, eventData);
        // }
    }

    public virtual void OnBeginDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();

        if (this.isStop)
        {
            return;
        }
        // this.ItemData.bgItemData
        // FunctionUtils.SetLayer(this.gameObject, FightEnum.DragRole);
        // this.transform.GetComponentInChildren<SortingGroup>().sortingOrder = 8000;
        // Vector3 vector3 = this.GetMousePosition();
        Vector3 vector3 = Input.mousePosition;

        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(vector3);
        RaycastHit hit;

        // 优先：命中士兵（士兵身上挂物理检测组件/Collider）
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.RoleLM))
        {
            Solider role = hit.collider != null ? hit.collider.GetComponentInParent<Solider>() : null;
            if (role != null && this.TryBeginDragBySolider(role))
            {
                return;
            }
        }

        // 兼容：仍可从地块起拖（老逻辑），避免某些场景没有士兵Collider导致无法操作
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
        {
            FightBgItem role = hit.collider.gameObject.GetComponent<FightBgItem>();
            if (role != null)
            {
                this.bgItem = role;
                // Debug.Log("命中物体2: " + hit.collider.gameObject.name + "== targetType=" + targetType);
            }
        }
        if (this.bgItem == null)
        {
            return;
        }
        if (this.bgItem.itemData.camp != ERoleCamp.A)
        {
            return;
        }

        this.initPoss.Clear();
        List<Solider> roles = this.bgItem.itemData.roles;
        if (roles.Count == 0)
        {
            return;
        }
        this.initPos = this.bgItem.transform.position;
        foreach (var item in roles)
        {
            item.OnChangeOrder(FightEnum.OrdeDragRole);
            this.initPoss.Add(item.transform.position);
        }
        Debug.Log("----开始拖动");
        TileEffectTip.Hide();
        isDrag = true;
        FightRealtimeOverlayView.Instance?.ShowCounterRelationsForRoles(roles);

        //开始拖动
        // startDragHorizontal = rect.horizontalNormalizedPosition;  //horizontalNormalizedPosition这个参数是scrollRect滑动期间变化的x坐标值，在（0， 1）之间
        // eventData.
        // this.startDragVec = Input.mousePosition;
    }

    public virtual void OnDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        if (!isDrag)
        {
            return;
        }
        // Vector3 vector3 = Input.mousePosition;

        Vector3 pos = this.GetMousePosition();
        // pos.z = 10;
        // pos = Camera.main.ScreenToWorldPoint( pos);

        pos = Vector3Utils.UIToScenesPoint(pos);

        // pos.z -= 0.1f;
        // pos.z = 0;
        // float scale = 10 / (pos.z + 10);
        // Vector3 newPos = new Vector3(
        //     pos.x * scale,
        //     pos.y * scale,
        //     0
        // );

        // this.transform.position = pos;
        pos -= this.initPos;
        List<Solider> roles = this.bgItem.itemData.roles;
        int length = roles.Count;
        for (int i = 0; i < length; i++)
        {
            roles[i].transform.position = pos + this.initPoss[i];
        }
        // if (MoveCall != null)
        // {
        //     MoveCall(transform, eventData);
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnResetRoles()
    {
        if (this.bgItem == null)
        {
            return;
        }
        List<Solider> roles = this.bgItem.itemData.roles;
        int length = roles.Count;
        Solider role;
        for (int i = 0; i < length; i++)
        {
            role = roles[i];
            role.transform.position = this.initPoss[i];
            role.OnChangeOrder();

        }

    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnReset()
    {
        if (!this.isDrag)
        {
            return;
        }
        this.isDrag = false;
        this.bgItem = null;
    }
    /// <summary>
    /// 
    /// </summary>
    protected Vector3 GetMousePosition()
    {
        Vector3 pos = Input.mousePosition;
        pos.y += this.moveChangeY;

        // pos.z = 10;
        // pos = Camera.main.ScreenToWorldPoint( pos);

        // pos = Vector3Utils.UIToScenesPoint(pos);
        return pos;
    }

    private void Update()
    {
        this.UpdateInfoPointerTracking();
    }

    private void UpdateInfoPointerTracking()
    {
        if (!this.CanOpenSoliderInfo())
        {
            this.ResetInfoPointerTracking();
            return;
        }

        if (Input.touchCount > 0)
        {
            this.UpdateTouchInfoPointer();
            return;
        }

        this.UpdateMouseInfoPointer();
    }

    private void UpdateMouseInfoPointer()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (this.IsBlockedByModalPanels())
            {
                this.ResetInfoPointerTracking();
                return;
            }

            this.TryBeginInfoPointerTracking(Input.mousePosition, isTouch: false, fingerId: -1);
        }

        if (!this.infoPointerTracking || this.infoPointerIsTouch)
        {
            return;
        }

        if (this.isDrag || this.IsInfoPointerMovedTooFar(Input.mousePosition))
        {
            this.ResetInfoPointerTracking();
            return;
        }

        if (Input.GetMouseButtonUp(0))
        {
            this.TryOpenInfoAtScreenPosition(Input.mousePosition, isTouch: false, fingerId: -1);
            this.ResetInfoPointerTracking();
        }
    }

    private void UpdateTouchInfoPointer()
    {
        if (!this.infoPointerTracking)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    if (this.IsBlockedByModalPanels())
                    {
                        this.ResetInfoPointerTracking();
                        continue;
                    }

                    this.TryBeginInfoPointerTracking(touch.position, isTouch: true, fingerId: touch.fingerId);
                    break;
                }
            }

            return;
        }

        if (!this.infoPointerIsTouch)
        {
            this.ResetInfoPointerTracking();
            return;
        }

        bool foundTouch = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId != this.infoPointerFingerId)
            {
                continue;
            }

            foundTouch = true;
            if (this.isDrag || touch.phase == TouchPhase.Canceled || this.IsInfoPointerMovedTooFar(touch.position))
            {
                this.ResetInfoPointerTracking();
                return;
            }

            if (this.IsBlockedByModalPanels())
            {
                this.ResetInfoPointerTracking();
                return;
            }

            if (touch.phase == TouchPhase.Ended)
            {
                this.TryOpenInfoAtScreenPosition(touch.position, isTouch: true, fingerId: touch.fingerId);
                this.ResetInfoPointerTracking();
                return;
            }

            break;
        }

        if (!foundTouch)
        {
            this.ResetInfoPointerTracking();
        }
    }

    private void TryBeginInfoPointerTracking(Vector2 screenPosition, bool isTouch, int fingerId)
    {
        if (this.isDrag)
        {
            return;
        }

        if (this.IsBlockedByModalPanels())
        {
            return;
        }

        // 点按带卡牌的效果地块时也要开始追踪：否则无士兵的广告格在松手时
        // 根本走不到 TryOpenInfoAtScreenPosition，地块效果提示永远弹不出来。
        Solider solider = this.GetPointedSoliderAndTile(screenPosition, out FightBgItem pointedTile);
        if (solider == null
            && (pointedTile == null || pointedTile.itemData == null || !pointedTile.itemData.HasCard()))
        {
            return;
        }

        this.infoPointerTracking = true;
        this.infoPointerIsTouch = isTouch;
        this.infoPointerFingerId = fingerId;
        this.infoPointerDownPosition = screenPosition;
    }

    private bool IsInfoPointerMovedTooFar(Vector2 currentPosition)
    {
        return (currentPosition - this.infoPointerDownPosition).sqrMagnitude > InfoClickMoveTolerance * InfoClickMoveTolerance;
    }

    private void TryOpenInfoAtScreenPosition(Vector2 screenPosition, bool isTouch, int fingerId)
    {
        if (Time.frameCount == this.lastInfoOpenFrame)
        {
            return;
        }

        if (this.IsBlockedByModalPanels())
        {
            return;
        }

        Solider solider = this.GetPointedSoliderAndTile(screenPosition, out FightBgItem pointedTile);
        if (solider == null)
        {
            if (pointedTile != null && pointedTile.itemData != null
                && pointedTile.itemData.HasCard() && pointedTile.itemData.cardRef != null)
            {
                if (Time.frameCount == this.lastInfoOpenFrame)
                {
                    return;
                }
                this.lastInfoOpenFrame = Time.frameCount;
                TileEffectTip.Show(pointedTile.transform.position, pointedTile.itemData.cardRef);
            }
            return;
        }

        TileEffectTip.Hide();

        SoliderInfoOpenArgs args = this.BuildOpenArgsForSolider(solider);
        if (args == null)
        {
            int soliderType = solider.ItemData != null && solider.ItemData.Ref != null ? solider.ItemData.Ref.soliderType : 0;
            Debug.LogWarning($"[FightBgItemDrag] Click soldier info skipped: cannot build open args. camp={solider.Camp}, soliderType={soliderType}.");
            return;
        }

        this.lastInfoOpenFrame = Time.frameCount;
        SoliderInfoOverlay.Show(args);
    }

    private bool CanOpenSoliderInfo()
    {
        // 单点查看详情在整个战斗期间（布阵+对战阶段）都开放；拖拽移动位置由拖拽链路自行控制，不受此开关影响。
        return !this.isStop
            && TouchBallMgr.Instance != null
            && TouchBallMgr.Instance.data != null;
    }

    private bool IsBlockedByModalPanels()
    {
        if (SoliderInfoOverlay.IsOpen())
        {
            return true;
        }

        if (PanelMgr.Instance == null)
        {
            return false;
        }

        return PanelMgr.Instance.HasPanel(PanelId.ThreeChoice)
            || PanelMgr.Instance.HasPanel(PanelId.RoundRecruit)
            || PanelMgr.Instance.HasPanel(PanelId.FightSeting)
            || PanelMgr.Instance.HasPanel(PanelId.FightBalance)
            || PanelMgr.Instance.HasPanel(PanelId.FightWin)
            || PanelMgr.Instance.HasPanel(PanelId.FightFail)
            || PanelMgr.Instance.HasPanel(PanelId.FightReword)
            || PanelMgr.Instance.HasPanel(PanelId.PropList)
            || PanelMgr.Instance.HasPanel(PanelId.GemSelect)
            || PanelMgr.Instance.HasPanel(PanelId.Bag)
            || PanelMgr.Instance.HasPanel(PanelId.GemWash)
            || PanelMgr.Instance.HasPanel(PanelId.GemSynth);
    }

    private Solider GetPointedSoliderAndTile(Vector2 screenPosition, out FightBgItem pointedTile)
    {
        pointedTile = null;
        if (GameUI.Instance == null || GameUI.Instance.mainCamera == null)
        {
            return null;
        }

        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(screenPosition);
        int hitCount = Physics.RaycastNonAlloc(ray, this.infoRaycastHits, Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        if (hitCount <= 0)
        {
            return null;
        }

        Solider nearestSolider = null;
        float nearestSoliderDistance = float.MaxValue;
        FightBgItem nearestBgItem = null;
        float nearestBgDistance = float.MaxValue;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = this.infoRaycastHits[i];
            Collider collider = hit.collider;
            if (collider == null)
            {
                continue;
            }

            Solider solider = collider.GetComponentInParent<Solider>();
            if (solider != null && hit.distance < nearestSoliderDistance)
            {
                nearestSolider = solider;
                nearestSoliderDistance = hit.distance;
            }

            FightBgItem bgItem = collider.GetComponent<FightBgItem>();
            if (bgItem == null)
            {
                bgItem = collider.GetComponentInParent<FightBgItem>();
            }

            if (bgItem != null && hit.distance < nearestBgDistance)
            {
                nearestBgItem = bgItem;
                nearestBgDistance = hit.distance;
            }
        }

        if (nearestSolider != null)
        {
            pointedTile = null;
            return nearestSolider;
        }

        // 地块上有士兵驻扎时，点按一律看士兵详情（用户决策）；
        // 效果提示只给"有卡牌但没有士兵"的空效果地块（pointedTile 带出，由调用方判断 HasCard）。
        pointedTile = nearestBgItem;
        if (nearestBgItem == null || nearestBgItem.itemData == null)
        {
            return null;
        }

        return this.GetFirstSoliderByCamp(nearestBgItem.itemData, nearestBgItem.itemData.camp);
    }

    private Solider GetFirstSoliderByCamp(FightBgItemData bgItemData, ERoleCamp camp)
    {
        if (bgItemData == null || bgItemData.roles == null || bgItemData.roles.Count == 0)
        {
            return null;
        }

        int count = bgItemData.roles.Count;
        for (int i = 0; i < count; i++)
        {
            Solider solider = bgItemData.roles[i];
            if (solider != null && solider.Camp == camp)
            {
                return solider;
            }
        }

        for (int i = 0; i < count; i++)
        {
            if (bgItemData.roles[i] != null)
            {
                return bgItemData.roles[i];
            }
        }

        return null;
    }

    private SoliderInfoOpenArgs BuildOpenArgsForSolider(Solider solider)
    {
        if (solider == null || solider.ItemData == null)
        {
            return null;
        }

        SoliderRef soliderRef = this.ResolveSoliderInfoRef(solider);
        if (soliderRef == null)
        {
            return null;
        }

        if (solider.Camp == ERoleCamp.A)
        {
            MainSoliderItemData itemData = this.GetSoliderInfoItemData(solider);
            if (itemData == null)
            {
                return null;
            }

            return SoliderInfoOpenArgsFactory.CreateFightReadOnly(itemData, solider.ItemData.Ref);
        }

        if (solider.Camp == ERoleCamp.B)
        {
            return SoliderInfoOpenArgsFactory.CreateEnemyReadOnly(solider.ItemData.Ref ?? soliderRef);
        }

        return null;
    }

    private SoliderRef ResolveSoliderInfoRef(Solider solider)
    {
        if (solider == null || solider.ItemData == null || SoliderMgr.Instance == null)
        {
            return null;
        }

        int soliderType = solider.ItemData.relationType;
        if (soliderType <= 0 && solider.ItemData.Ref != null)
        {
            soliderType = solider.ItemData.Ref.soliderType;
        }

        bool isEnemy = solider.Camp == ERoleCamp.B;
        if (isEnemy && this.TryGetEnemyPoolSoliderRef(soliderType, out SoliderRef enemyPoolRef))
        {
            return enemyPoolRef;
        }

        // 我方士兵直接信任 ItemData.Ref（即其部署等级的实际配置，level=0 的基础等级同样合法）；
        // 旧条件 Ref.level > 0 会把 0 级士兵误判为无效，导致点按详情参数构建失败、详情弹不出。
        if (!isEnemy && solider.ItemData.Ref != null)
        {
            return solider.ItemData.Ref;
        }

        if (solider.ItemData.Ref != null && solider.ItemData.Ref.level > 0)
        {
            return solider.ItemData.Ref;
        }

        int refId = solider.ItemData.RefId;
        if (refId > 0)
        {
            try
            {
                SoliderRef refById = SoliderMgr.Instance.GetSoliderRef(refId);
                if (refById != null && refById.level > 0)
                {
                    return refById;
                }
            }
            catch
            {
            }
        }

        if (isEnemy && this.TryGetEnemyPoolSoliderRef(soliderType, out enemyPoolRef))
        {
            return enemyPoolRef;
        }

        if (soliderType <= 0)
        {
            return null;
        }

        return null;
    }

    private bool TryGetEnemyPoolSoliderRef(int soliderType, out SoliderRef soliderRef)
    {
        soliderRef = null;
        if (soliderType <= 0
            || SoliderMgr.Instance == null
            || FightMgr.Instance == null
            || FightMgr.Instance.data == null
            || FightMgr.Instance.data.enemyData == null)
        {
            return false;
        }

        Dictionary<int, int> enemyTypeAndLvDic = FightMgr.Instance.data.enemyData.playerDataB != null
            ? FightMgr.Instance.data.enemyData.playerDataB.typeAndLvDic
            : null;
        if (enemyTypeAndLvDic == null || !enemyTypeAndLvDic.TryGetValue(soliderType, out int level) || level <= 0)
        {
            return false;
        }

        try
        {
            soliderRef = SoliderMgr.Instance.GetSoliderRefByTypeLv(soliderType, level);
        }
        catch
        {
            soliderRef = null;
        }

        return soliderRef != null;
    }

    private MainSoliderItemData GetSoliderInfoItemData(Solider solider)
    {
        if (solider == null
            || solider.ItemData == null
            || SoliderMgr.Instance == null
            || SoliderMgr.Instance.data == null
            || SoliderMgr.Instance.data.itemDatas == null)
        {
            return null;
        }

        int soliderType = solider.ItemData.Ref != null ? solider.ItemData.Ref.soliderType : solider.ItemData.relationType;
        if (soliderType <= 0)
        {
            return null;
        }

        SoliderMgr.Instance.data.itemDatas.TryGetValue(soliderType, out MainSoliderItemData itemData);
        return itemData;
    }

    private void ResetInfoPointerTracking()
    {
        this.infoPointerTracking = false;
        this.infoPointerIsTouch = false;
        this.infoPointerFingerId = -1;
        this.infoPointerDownPosition = Vector2.zero;
    }
}
