using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-12-02 11:24
/// </summary>
public class BaseLivingCenter : BaseFightCenter
{
    // 战斗内广告需要冻结战斗：记录“进入本次广告流程前是否已暂停”，用于正确恢复
    private bool hasAdPauseState = false;
    private bool wasPausedBeforeAdFlow = false;

    private void ShowBuffActivePopup(bool usedAdFreeTicket)
    {
        // 战斗内提示改为飘字，避免弹窗打断节奏
        // 使用广告券时提示“广告券-1，增益已生效”；未使用则提示“增益已生效”
        string msg = usedAdFreeTicket ? "广告券-1，增益已生效" : "增益已生效";
        PromptMgr.Instance.ShowRollPrompt(msg);
    }

    protected List<Solider> roles;
    //
    protected GameObject roleBox;
    protected List<List<Vector3>> wayPointss;
    //
    // private BaseHome car;
    protected int oldMonsterPointIndex;
    protected FightPlayerData playerData;

    public override void Init()
    {
        base.Init();

        this.roles = new List<Solider>();
        this.roleBox = this.transform.Find("Roles").gameObject;
        this.wayPointss = new List<List<Vector3>>();
    }
    private SoliderMgr subscribedRoleEventManager;

    public override void Show()
    {
        base.Show();
        if (this.subscribedRoleEventManager != null) return;

        var manager = SoliderMgr.Instance;
        this.subscribedRoleEventManager = manager;
        manager.UseCard += this.OnUseCard;
        manager.RemoveSolider += this.OnRemoveRole;
    }

    public override void Hide()
    {
        base.Hide();
        UnsubscribeRoleEvents();
    }

    protected virtual void OnDestroy()
    {
        UnsubscribeRoleEvents();
    }

    private void UnsubscribeRoleEvents()
    {
        var manager = this.subscribedRoleEventManager;
        if (manager == null) return;

        this.subscribedRoleEventManager = null;
        manager.UseCard -= this.OnUseCard;
        manager.RemoveSolider -= this.OnRemoveRole;
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnUseCard(FightBgItemData bgItemData)
    {
        if (bgItemData.roles.Count == 0)
        {
            // 没有角色时，需要继续处理下一个卡牌，避免流程卡死
            FightBgMgr.Instance.OnStartNextCard();
            return;
        }
        CardRef cardRef;
        cardRef = bgItemData.cardRef;
        
        // 检查是否可以触发（广告触发需要已激活）
        if (!bgItemData.CanTrigger())
        {
            // 无法触发时，需要继续处理下一个卡牌，避免流程卡死
            FightBgMgr.Instance.OnStartNextCard();
            return; // 无法触发，直接返回
        }
        
        // 可以触发，执行卡牌效果
        List<Solider> roles = bgItemData.roles;
        SkillRef skillRef;
        ESkillType skillType;
        skillRef = SkillMgr.Instance.GetRef(cardRef.skillID);
        skillType = (ESkillType)skillRef.type;
        SoliderRef soliderRef;
        int num;
        List<SoliderData> datas = null;
        List<Solider> newRoles = null;
        switch (skillType)
        {
            case ESkillType.NewRandomSolider://新随机兵
                // soliderRef = SoliderMgr.Instance.GetRandomSoliderRefNoType(bgItemData.id, playerData.typeAndLvDic);
                soliderRef = bgItemData.summonRef;
                if (soliderRef == null)
                {
                    FightBgMgr.Instance.OnStartNextCard();
                    return;
                }
                datas = this.AddRoles(soliderRef, bgItemData.camp, soliderRef.unitNum);
                // newRoles = this.AddRoles(datas);
                // StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));

                break;
            case ESkillType.SoliderUpgrade://兵升级
                foreach (Solider unit in roles)
                {
                    unit.ItemData.OnAddSkillRef(skillRef);
                    this.mapData.skillData.OnUserSkillBySoliderData(unit.ItemData, skillRef);
                    unit.ItemData.UpdataAttribute();
                    unit.UpdataAttribute();
                    unit.AddEffect(skillRef.para7);
                }
                FightBgMgr.Instance.OnStartNextCard();
                SoundMgr.Instance.Play(SoundId.FightSoliderUp);

                break;
            case ESkillType.SoliderNumAdd:
                soliderRef = roles[0].ItemData.Ref;
                num = Mathf.CeilToInt(skillRef.para1 * soliderRef.unitCastNum);
                datas = this.AddRoles(soliderRef, bgItemData, num);
                // newRoles = this.AddRoles(datas);
                // StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));

                break;
            case ESkillType.SoliderNumMultiple:
                soliderRef = roles[0].ItemData.Ref;
                num = Mathf.CeilToInt(bgItemData.pointIndex * skillRef.para1 / 1000f * soliderRef.unitCastNum);
                datas = this.AddRoles(soliderRef, bgItemData, num);
                // newRoles = this.AddRoles(datas);
                // StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));

                break;
            case ESkillType.NewFixedSolider:// 新指定兵种
                int soliderType = cardRef.targetID;
                soliderRef = SoliderMgr.Instance.GetSoliderRefByTypeLv(soliderType, this.playerData.typeAndLvDic[soliderType]);
                num = Mathf.CeilToInt(skillRef.para1 * soliderRef.unitCastNum);
                datas = this.AddRoles(soliderRef, bgItemData.camp, num);
                // newRoles = this.AddRoles(datas);
                // StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));

                break;
            case ESkillType.SoliderMultiple:
                // FightBgMgr.Instance.OnStartNextCard();
                foreach (var item in roles)
                {
                    item.ItemData.OnAddSkillRef(skillRef);
                    this.mapData.skillData.OnUserSkillBySoliderData(item.ItemData, skillRef);
                    item.AddEffect(skillRef.para7);
                    item.OnChangeBody();
                }
                SoundMgr.Instance.Play(SoundId.FightSoliderUp);
                FightBgMgr.Instance.OnStartNextCard();

                break;
            case ESkillType.CampAura:
                // 根据targetType决定兵种类型
                int targetSoliderType = 0;
                ESkillTargetType targetType = (ESkillTargetType)cardRef.targetType;
                
                if (targetType == ESkillTargetType.Default) // targetType为0，根据地块上的兵种触发
                {
                    // 从地块上的第一个兵种获取兵种类型
                    if (bgItemData.roles != null && bgItemData.roles.Count > 0)
                    {
                        targetSoliderType = bgItemData.roles[0].ItemData.relationType;
                    }
                    else
                    {
                        // 如果地块上没有兵种，无法触发，直接返回
                        FightBgMgr.Instance.OnStartNextCard();
                        break;
                    }
                }
                else if (cardRef.targetType == 3) // targetType为3，根据targetID选择兵种触发
                {
                    targetSoliderType = cardRef.targetID;
                }
                else
                {
                    // 其他targetType暂不支持，直接返回
                    FightBgMgr.Instance.OnStartNextCard();
                    break;
                }
                
                // 添加阵营光环到技能数据（使用确定的兵种类型）
                this.mapData.skillData.AddCampAura(skillRef, targetSoliderType);
                
                // 对在场指定兵种应用光环（逻辑与SoliderMultiple相同）
                foreach (var item in this.roles)
                {
                    // 检查兵种类型是否匹配
                    if (item.ItemData.relationType == targetSoliderType && !item.ItemData.IsFinalStar)
                    {
                        item.ItemData.OnAddSkillRef(skillRef);
                        this.mapData.skillData.OnUserSkillBySoliderData(item.ItemData, skillRef);
                        item.AddEffect(skillRef.para7);
                        item.OnChangeBody();
                    }
                }
                SoundMgr.Instance.Play(SoundId.FightSoliderUp);
                FightBgMgr.Instance.OnStartNextCard();

                break;
            default:
                FightBgMgr.Instance.OnStartNextCard();

                break;
        }
        if (datas != null)
        {
            newRoles = this.AddRoles(datas);
            StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));
        }
        
        // 卡牌触发后，标记为已使用并重置颜色
        bgItemData.isUseCard = true;
        this.UpdateBgItemTriggerState(bgItemData);
    }
    /// <summary>
    /// 触发广告流程
    /// </summary>
    protected virtual void OnTriggerAd(FightBgItemData bgItemData)
    {
        // 如果之前已经看过广告，直接激活，不需要再看广告
        if (bgItemData.hasWatchedAd)
        {
            bgItemData.isActivated = true;
            // 更新颜色显示（增益已激活，可以触发）
            this.UpdateBgItemTriggerState(bgItemData);
            return;
        }
        
        int confirmSetting = PlayerMgr.Instance.GetGlobalVal(1000023);
        
        if (confirmSetting == 1)
        {
            // 进入广告流程：先暂停战斗（避免战斗倒计时继续走）
            if (FightAdHelper.IsInFight() && !this.hasAdPauseState)
            {
                this.hasAdPauseState = true;
                this.wasPausedBeforeAdFlow = FightAdHelper.PauseFightForAd();
            }

            // 需要弹出确认按钮
            PopupData popupData = new PopupData();
            popupData.tlile = "观看广告";
            popupData.doc = "观看广告激活增益效果";
            popupData.cancelStr = "取消";
            popupData.cancelHandler = () =>
            {
                // 取消：恢复战斗到"广告前"状态
                if (FightAdHelper.IsInFight() && this.hasAdPauseState)
                {
                    FightAdHelper.ResumeFightAfterAd(this.wasPausedBeforeAdFlow);
                    this.hasAdPauseState = false;
                }
            };
            
            // 统一使用 ok 按钮，根据是否有免广告券显示不同文字和执行不同逻辑
            if (FightAdHelper.IsInFight() && FightAdHelper.HasAdFreeTicket())
            {
                // 有免广告券：ok 按钮显示"使用广告券"，点击后使用免广告券（与加速功能保持一致）
                popupData.okStr = "<sprite name=\"GUI/Icon/Com/img_icon_gyj\">使用广告券";
                popupData.okHandler = () =>
                {
                    if (FightAdHelper.UseAdFreeTicket())
                    {
                        // 使用免广告券成功，视为看广告成功
                        bgItemData.isActivated = true;
                        bgItemData.hasWatchedAd = true;
                        this.UpdateBgItemTriggerState(bgItemData);
                        if (PopupView.ins != null)
                        {
                            PopupView.ins.Hide();
                        }
                        // 增益生效弹窗（免广告券-1）
                        this.ShowBuffActivePopup(true);

                        // 免广告券流程结束：恢复战斗
                        if (FightAdHelper.IsInFight() && this.hasAdPauseState)
                        {
                            FightAdHelper.ResumeFightAfterAd(this.wasPausedBeforeAdFlow);
                            this.hasAdPauseState = false;
                        }
                    }
                    else
                    {
                        PromptMgr.Instance.ShowRollPrompt("免广告券不足");
                    }
                };
            }
            else
            {
                // 没有免广告券：ok 按钮显示"观看广告"，点击后播放广告
                popupData.okStr = "<sprite name=\"GUI/Icon/Com/img_icon_ad\">观看广告";
                popupData.rewardedSlot = AdMgr.AdBizSlot.FightBuff;
                popupData.okHandler = () =>
                {
                    // 确认后播放广告，在ShowAd回调中关闭弹窗
                    // 注意：OnOK会在okHandler执行后自动Hide，但我们可以在ShowAd回调中确保关闭
                    this.ShowAd(bgItemData, PopupView.ins);
                };
            }
            
            PopupView.ShowView(popupData);
        }
        else
        {
            // 直接播放广告/免广告券：同样需要先暂停战斗
            if (FightAdHelper.IsInFight() && !this.hasAdPauseState)
            {
                this.hasAdPauseState = true;
                this.wasPausedBeforeAdFlow = FightAdHelper.PauseFightForAd();
            }

            // 直接播放广告或使用免广告券
            this.ShowAd(bgItemData, null);
        }
    }
    /// <summary>
    /// 显示广告
    /// </summary>
    protected virtual void ShowAd(FightBgItemData bgItemData, PopupView popupView = null)
    {
        // 在战斗中，如果没有弹窗，优先使用免广告券
        if (FightAdHelper.IsInFight() && popupView == null && FightAdHelper.HasAdFreeTicket())
        {
            // 使用免广告券
            if (FightAdHelper.UseAdFreeTicket())
            {
                // 使用免广告券成功，视为看广告成功
                bgItemData.isActivated = true;
                bgItemData.hasWatchedAd = true;
                this.UpdateBgItemTriggerState(bgItemData);
                // 增益生效弹窗（免广告券-1）
                this.ShowBuffActivePopup(true);

                // 免广告券流程结束：恢复战斗
                if (FightAdHelper.IsInFight() && this.hasAdPauseState)
                {
                    FightAdHelper.ResumeFightAfterAd(this.wasPausedBeforeAdFlow);
                    this.hasAdPauseState = false;
                }
                return;
            }
        }
        
        // 没有免广告券或不在战斗中，播放广告
        AdMgr.Instance.ShowRewardedAd(
            AdMgr.AdBizSlot.FightBuff,
            () =>
            {
                try
                {
                    // 广告播放成功，激活增益并标记已看过广告
                    bgItemData.isActivated = true;
                    bgItemData.hasWatchedAd = true; // 标记已看过广告
                    // 关闭弹窗（如果有）
                    if (popupView != null)
                    {
                        popupView.Hide();
                    }
                    else if (PopupView.ins != null)
                    {
                        PopupView.ins.Hide();
                    }
                    // 更新颜色显示（增益已激活，可以触发）
                    this.UpdateBgItemTriggerState(bgItemData);
                    // 增益生效弹窗（正常看广告）
                    this.ShowBuffActivePopup(false);
                }
                finally
                {
                    // 广告流程结束：恢复战斗
                    if (FightAdHelper.IsInFight() && this.hasAdPauseState)
                    {
                        FightAdHelper.ResumeFightAfterAd(this.wasPausedBeforeAdFlow);
                        this.hasAdPauseState = false;
                    }
                }
            },
            (error) =>
            {
                try
                {
                    // 广告播放失败，不激活增益
                    Debug.Log($"广告播放失败，增益未激活: {error}");
                    // 失败改为飘字提示（避免战斗中弹窗打断）
                    PromptMgr.Instance.ShowRollPrompt("广告观看失败");
                    // 关闭弹窗（如果有）
                    if (popupView != null)
                    {
                        popupView.Hide();
                    }
                    else if (PopupView.ins != null)
                    {
                        PopupView.ins.Hide();
                    }
                    // 更新颜色显示（增益未激活，不能触发）
                    this.UpdateBgItemTriggerState(bgItemData);
                }
                finally
                {
                    // 广告流程结束：恢复战斗
                    if (FightAdHelper.IsInFight() && this.hasAdPauseState)
                    {
                        FightAdHelper.ResumeFightAfterAd(this.wasPausedBeforeAdFlow);
                        this.hasAdPauseState = false;
                    }
                }
            }
        );
    }
    /// <summary>
    /// 更新地块的触发状态颜色（仅更新己方阵营）
    /// 调用UpdateTriggerStateColor来根据地块状态决定显示的颜色
    /// </summary>
    protected virtual void UpdateBgItemTriggerState(FightBgItemData bgItemData)
    {
        // 不显示敌方阵营的激活状态
        if (bgItemData == null || bgItemData.camp != ERoleCamp.A)
        {
            return;
        }
        // 找到对应的FightBgItem并更新颜色
        if (this.mapData == null || this.mapData.fightBgData == null)
        {
            return;
        }
        // 根据阵营和坐标查找对应的地块
        FightBgItem bgItem = this.mapData.fightBgData.GetBgItemByXY(bgItemData.XY);
        if (bgItem != null)
        {
            // 调用UpdateTriggerStateColor来根据地块状态决定颜色（会检查是否有卡牌、是否已使用、是否可以触发）
            bgItem.UpdateTriggerStateColor();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    // protected void InitWayPointss()
    // {
    //     // this.carPoint = this.transform.parent.Find("Car/Car1/attPoint").position;
    //     this.wayPointss.Clear();
    //     Transform pointss = this.transform.Find("Points");
    //     int len;
    //     for (int i = 0; i < pointss.childCount; i++)
    //     {
    //         // this.wayPointss.Add(pointss.GetChild(i).position);
    //         this.wayPointss.Add(new List<Vector3>());
    //         Transform points = pointss.GetChild(i);
    //         len = points.childCount;
    //         for (int j = 0; j < len; j++)
    //         {
    //             this.wayPointss[i].Add(points.GetChild(j).position);
    //         }
    //     }
    //     this.oldMonsterPointIndex = 0;
    // }
    /// <summary>
    /// 
    /// </summary>
    private IEnumerator OnMoveRoles(List<Solider> roles, Vector3 startPos)
    {
        if (roles == null)
        {
            yield break;
        }
        FightBgMgr.Instance.NotifySummonBatchLaunched();
        foreach (var item in roles)
        {
            item.gameObject.SetActive(false);
        }
        Parabola2D parabola;
        int length = roles.Count - 1;
        Solider role;
        // 本批召唤的小兵全部同时起飞（不再逐只间隔等待），整段召唤动画时长即单次抛物线时长；
        // 仍由最后一只的落地回调驱动下一张卡牌结算，卡牌链路节奏不变。
        for (int i = 0; i < length; i++)
        {
            role = roles[i];
            role.gameObject.SetActive(true);
            role.transform.position = startPos;
            parabola = role.gameObject.AddComponent<Parabola2D>();
            parabola.OnStart(role.ItemData.currPos);
        }
        role = roles[length];
        role.gameObject.SetActive(true);
        role.transform.position = startPos;
        parabola = role.gameObject.AddComponent<Parabola2D>();
        SoundMgr.Instance.Play(SoundId.NewSoliderMove);

        parabola.OnStart(role.ItemData.currPos, () =>
        {
            FightBgMgr.Instance.NotifySummonBatchLanded();
            FightBgMgr.Instance.OnStartNextCard();
            // time = PlayerMgr.Instance.GetGlobalVal(1000014) / 1000f;
            // TimeManager.Instance.Once(time, FightBgMgr.Instance.OnStartNextCard);
        });


    }
    /// <summary>
    /// 改变标签
    /// </summary>
    protected void OnChangeTags()
    {
        foreach (var item in this.roles)
        {
            item.ItemData.UpdataAttribute();
            item.OnChangeTag();
        }
    }
    private List<SoliderData> AddRoles(SoliderRef soliderRef, ERoleCamp camp, int unitNum)
    {
        FightBgItemData bgItemData;

        bgItemData = FightBgMgr.Instance.GetCellItemData(camp);
        return this.AddRoles(soliderRef, bgItemData, unitNum);
    }
    private List<SoliderData> AddRoles(SoliderRef soliderRef, FightBgItemData bgItemData, int unitNum)
    {
        if (bgItemData == null)
        {
            return null;
        }
        List<SoliderData> datas = new List<SoliderData>();
        ERoleCamp camp = bgItemData.camp;
        SoliderData data;

        // bgItemData = FightBgMgr.Instance.GetCellItemData(camp);
        // soliderRef = SoliderMgr.Instance.GetRandomSoliderRef();
        // bgItemData.maxNum = soliderRef.maxNum;
        bgItemData.SetRef(soliderRef);
        for (int j = 0; j < unitNum; j++)
        {
            if (bgItemData.IsFull())
            {
                bgItemData = FightBgMgr.Instance.GetCellItemData(camp);
                if (bgItemData == null)
                {
                    break;
                }
                bgItemData.SetRef(soliderRef);
            }
            data = this.GetSoliderData(soliderRef, camp);
            data.SetBgItemData(bgItemData);
            // int index = this.GetPosIndex();
            // this.oldMonsterPointIndex = index;
            // Vector3 vector3 = this.wayPointss[NumberUtils.GetRange(this.wayPointss.Count)][index];
            // data.currPos = vector3;
            datas.Add(data);
            bgItemData.AddRoleData(data);
            EnemyMgr.Instance.OnAddData(data);
        }
        return datas;
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual SoliderData GetSoliderData(SoliderRef soliderRef, ERoleCamp camp)
    {
        var data = new SoliderData { camp = camp };
        data.SetRef(soliderRef);
        return data;
    }
    /// <summary>
    /// 
    /// </summary>
    private List<Solider> AddRoles(List<SoliderData> datas)
    {
        if (datas == null) return null;
        List<Solider> roles = new List<Solider>();
        foreach (var item in datas)
        {
            roles.Add(this.AddRole(item));
        }
        return roles;
    }
    public bool TrySpawnBattleReinforcement(FightBgItemData cell, SoliderRef reference)
    {
        if (this.roleBox == null || reference == null || reference.isHero || reference.quality >= 3
            || cell == null || cell.HasUnspentCard || cell.roleDatas.Count != 0 || cell.roles.Count != 0)
            return false;

        var data = new SoliderData
        {
            camp = cell.camp,
            isKillReinforcement = true,
            linkUrl = cell.camp == ERoleCamp.A ? reference.link : reference.link01
        };
        data.SetRef(reference);
        Solider unit = null;
        try
        {
            unit = this.AddRoleByUrl(data.linkUrl, this.roleBox, data);
            if (unit == null)
                return false;
            unit.transform.position = data.currPos = cell.pointss[0][0];
            unit.Show();
            unit.OnStartFight();
        }
        catch (System.Exception error)
        {
            if (unit != null)
                this.OnRemoveRole(unit);
            Debug.LogWarning("[BaseLivingCenter] Reinforcement cancelled: " + error.Message);
            return false;
        }

        cell.SetRef(reference);
        data.SetBgItemData(cell);
        cell.AddRoleData(data);
        cell.AddRole(unit);
        cell.pointIndex = 1;
        this.roles.Add(unit);
        EnemyMgr.Instance.OnAddData(data);
        return true;
    }

    protected virtual Solider AddRole(SoliderData soliderData)
    {
        if (soliderData == null)
        {
            Debug.LogError($"[{this.GetType().Name}.AddRole] soliderData is null");
            return null;
        }
        if (this.roleBox == null)
        {
            Debug.LogError($"[{this.GetType().Name}.AddRole] roleBox is null. tf={this.transform.name}");
            return null;
        }
        if (soliderData.bgItemData == null)
        {
            int refId = 0;
            try { refId = soliderData.Ref != null ? soliderData.Ref.id : 0; } catch { refId = 0; }
            Debug.LogError($"[{this.GetType().Name}.AddRole] bgItemData is null. refId={refId} linkUrl={(soliderData.linkUrl ?? "<null>")}");
            return null;
        }

        string url = soliderData.linkUrl;
        if (string.IsNullOrEmpty(url))
        {
            int refId = 0;
            try { refId = soliderData.Ref != null ? soliderData.Ref.id : 0; } catch { refId = 0; }
            Debug.LogError($"[{this.GetType().Name}.AddRole] linkUrl is empty. refId={refId}");
            return null;
        }

        Solider role = this.AddRoleByUrl(url, this.roleBox, soliderData);
        if (role == null)
        {
            Debug.LogError($"[{this.GetType().Name}.AddRole] AddRoleByUrl returned null. url={url}");
            return null;
        }

        role.transform.position = soliderData.currPos = soliderData.bgItemData.GetPoint();
        role.Show();
        soliderData.bgItemData.AddRole(role);
        soliderData.bgItemData.RefreshRolesLayout();

        //    DragHandler dragHandler = role.AddComponent<DragHandler>();
        // role.AddComponent<LivingDrag>();
        // role.Init();

        this.roles.Add(role);
        return role;
    }
    /// <summary>
    /// 角色被拖放到地块后，检查卡牌触发条件和广告逻辑（公开方法，供拖放系统调用）
    /// </summary>
    public virtual void CheckCardTriggerOnAddRolePublic(FightBgItemData bgItemData)
    {
        this.CheckCardTriggerOnAddRole(bgItemData);
    }
    /// <summary>
    /// 角色被拖放到地块后，检查卡牌触发条件和广告逻辑
    /// </summary>
    protected virtual void CheckCardTriggerOnAddRole(FightBgItemData bgItemData)
    {
        if (bgItemData == null)
        {
            return;
        }
        
        if (!bgItemData.HasCard())
        {
            // 没有卡牌，只更新颜色（清除之前的颜色状态）
            this.UpdateBgItemTriggerState(bgItemData);
            return;
        }
        
        // 检查是否有角色在地块上
        if (bgItemData.roles == null || bgItemData.roles.Count == 0)
        {
            // 角色被移走了，更新颜色显示（基于当前状态：没有角色，不能触发）
            // 注意：不重置isActivated状态，如果已经看过广告，即使移开士兵也不应该显示未解锁状态
            this.UpdateBgItemTriggerState(bgItemData);
            return;
        }
        
        // 有角色在地块上，更新颜色显示
        this.UpdateBgItemTriggerState(bgItemData);
        
        CardRef cardRef2 = bgItemData.cardRef;
        ECardTriggerType triggerType2 = (ECardTriggerType)cardRef2.triggerType;
        
        // 如果是广告触发且尚未激活，则立即触发广告流程
        if (triggerType2 == ECardTriggerType.Ad && !bgItemData.isActivated)
        {
            this.OnTriggerAd(bgItemData);
        }
    }

    protected Solider AddRoleByUrl(string url, GameObject parent, SoliderData data)
    {
        // url = UIMgr.URL_UI + "Fight/Role/Bat01 1";
        string tag = data.attType == EAttackType.Remote ? nameof(RemoteSolider) : nameof(CombatSolider);
        string poolKey = FightPoolMgr.MakeKey(url, tag);
        Transform parentTf = parent != null ? parent.transform : null;
        GameObject obj = FightPoolMgr.Instance.Spawn(poolKey, url, parentTf, FightPoolCategory.Role);
        if (obj == null) return null;
        Solider role;
        if (data.attType == EAttackType.Remote)
        {
            role = obj.GetComponent<RemoteSolider>();
            if (role == null) role = obj.AddComponent<RemoteSolider>();
            // Debug.Log("远程怪");
        }
        // else if (data.attType == EAttackType.BOSS)
        // {
        //     monsters = obj.AddComponent<BossMonster>();
        // }
        else
        {
            role = obj.GetComponent<CombatSolider>();
            if (role == null) role = obj.AddComponent<CombatSolider>();
        }
        try
        {
            role.Init(data);
        }
        catch
        {
            FightPoolMgr.Instance.Despawn(obj);
            throw;
        }
        return role;
    }
    /// <summary>
    /// 
    /// </summary>
    protected void OnAddCards(ERoleCamp camp)
    {
        // 局内地块 Buff 固定为 3 张；上一轮败方由 EnemyData 额外获得 1 张。
        int length = EnemyData.BaseGroundBuffCount;
        // 上一轮被攻击防御塔的一方，本轮多获得 1 张地块 Buff 卡。
        length += this.mapData.enemyData.GetNextRoundGroundBuffBonus(camp);
        // int max = PlayerMgr.Instance.GetGlobalVal(1000004);
        // int currNum = this.mapData.enemyData.cardDatasB.Count;
        // if (currNum + length >= max)
        // {
        //     length = max - currNum;
        //     if (length == 0)
        //     {
        //         return;
        //     }
        // }
        CardRef[] Refs = this.mapData.enemyData.GetCardList(length, playerData.typeAndLvDic, playerData.threeChoiceIds);
        
        // 获取额外卡牌（从指定范围中选择）- 只在玩家方生成
        CardRef[] extraRefs = new CardRef[0];
        if (camp == ERoleCamp.A)
        {
            extraRefs = this.mapData.enemyData.GetExtraCardList(playerData.typeAndLvDic);
        }
        
        // 合并正常卡牌和额外卡牌
        CardRef[] allRefs = new CardRef[Refs.Length + extraRefs.Length];
        System.Array.Copy(Refs, 0, allRefs, 0, Refs.Length);
        System.Array.Copy(extraRefs, 0, allRefs, Refs.Length, extraRefs.Length);
        
        // ChoiceRef choiceRef;
        CardRef cardRef;
        FightBgItemData bgItemData;
        for (int i = 0; i < allRefs.Length; i++)
        {
            bgItemData = FightBgMgr.Instance.GetCellItemDataNoRole(camp);
            if (bgItemData == null)
            {
                break;
            }
            // choiceRef = ThreeChoiceMgr.Instance.GetChoiceRefByTime(this.mapData.enemyData.choiceNums);
            // cardRef = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);
            cardRef = allRefs[i];
            bgItemData.SetCardRef(cardRef);
            ESkillType skillType;
            SkillRef skillRef;
            skillRef = SkillMgr.Instance.GetRef(cardRef.skillID);
            skillType = (ESkillType)skillRef.type;
            switch (skillType)
            {
                case ESkillType.NewRandomSolider://新随机兵

                    SoliderRef soliderRef = SoliderMgr.Instance.GetRandomSoliderRefNoType(bgItemData.id, playerData.newSoliderWeightRefs);
                    bgItemData.summonRef = soliderRef;
                    bgItemData.SetIcon(soliderRef.icon, soliderRef.soliderType);
                    playerData.OnChangeNewSoliderWeight(soliderRef);

                    // datas = this.AddRoles(soliderRef, bgItemData.camp, soliderRef.unitNum);
                    // newRoles = this.AddRoles(datas);
                    // StartCoroutine(this.OnMoveRoles(newRoles, bgItemData.pos));

                    break;
                default:
                    // bgItemData.SetIcon(cardRef.icon);
                    break;
            }

            // bgItemData.cardRef = cardRef;
        }

        // CardRef[] Refs = this.mapData.enemyData.GetCardList(length);
        // this.mapData.enemyData.OnAddCards(this.mapData.enemyData.cardDatasB, Refs);
    }

    /// <summary>
    /// 
    /// </summary>
    protected List<SoliderRef> OnAddPets(ERoleCamp camp, int length)
    {
        List<SoliderRef> refs = SoliderMgr.Instance.GetRandomSoliderRef(length, this.playerData.typeAndLvDic);
        this.AddPetsByRefs(camp, refs);
        return refs;
        // int length = this.mapData.enemyData.choiceNumsRef.petNum;

        // FightBgItemData bgItemData;
        // SoliderRef soliderRef;
        // SoliderData data;

        // for (int i = 0; i < length; i++)
        // {
        // bgItemData = FightBgMgr.Instance.GetCellItemData(camp);
        // soliderRef = SoliderMgr.Instance.GetRandomSoliderRef();
        // this.AddMonster(soliderRef);
        // this.AddRoles(soliderRef, camp);
        // for (int j = 0; j < soliderRef.unitNum; j++)
        // {
        //     data = new SoliderData();
        //     // data.originPos = new Vector3();
        //     data.SetRef(soliderRef);
        //     data.camp = camp;
        //     // bgItemData.AddRole()
        //     data.SetBgItemData(bgItemData);
        //     // int index = this.GetPosIndex();
        //     // this.oldMonsterPointIndex = index;
        //     // Vector3 vector3 = this.wayPointss[NumberUtils.GetRange(this.wayPointss.Count)][index];
        //     // data.currPos = vector3;
        //     EnemyMgr.Instance.OnAddData(data);
        // }
        // }
    }

    protected void AddPetsByRefs(ERoleCamp camp, List<SoliderRef> refs)
    {
        if (refs == null || refs.Count == 0) return;
        foreach (var item in refs)
        {
            if (item == null) continue;
            this.AddRoles(item, camp, item.unitNum);
        }
    }

    /// <summary>
    /// 初始化单位战力口径：sum(max(combatPower,0) * max(unitNum,1))
    /// </summary>
    protected int CalcInitUnitCombatPower(List<SoliderRef> refs)
    {
        if (refs == null || refs.Count == 0) return 0;
        int total = 0;
        for (int i = 0; i < refs.Count; i++)
        {
            SoliderRef r = refs[i];
            if (r == null) continue;
            int cp = r.combatPower;
            if (cp < 0) cp = 0;
            int num = r.unitNum > 0 ? r.unitNum : 1;
            total += cp * num;
        }
        return total;
    }
    protected void OnResetRoles(List<SoliderData> soliderDatas)
    {
        if (soliderDatas == null)
        {
            Debug.LogError($"[{this.GetType().Name}.OnResetRoles] soliderDatas is null");
            return;
        }
        for (int idx = 0; idx < soliderDatas.Count; idx++)
        {
            SoliderData itemData = soliderDatas[idx];
            if (itemData == null)
            {
                Debug.LogError($"[{this.GetType().Name}.OnResetRoles] itemData is null. idx={idx} count={soliderDatas.Count}");
                continue;
            }
            try
            {
                itemData.OnReset();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[{this.GetType().Name}.OnResetRoles] itemData.OnReset failed idx={idx} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
                continue;
            }

            try
            {
                if (this.mapData == null || this.mapData.skillData == null)
                {
                    Debug.LogError($"[{this.GetType().Name}.OnResetRoles] mapData/skillData is null idx={idx}");
                }
                else
                {
                    this.mapData.skillData.OnUserSkillsBySoliderData(itemData, itemData.skillRefs);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[{this.GetType().Name}.OnResetRoles] ApplySkills failed idx={idx} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            }

            try
            {
                Solider role = this.AddRole(itemData);
                if (role == null)
                {
                    int refId = 0;
                    try { refId = itemData.Ref != null ? itemData.Ref.id : 0; } catch { refId = 0; }
                    Debug.LogError($"[{this.GetType().Name}.OnResetRoles] AddRole returned null idx={idx} refId={refId} linkUrl={(itemData.linkUrl ?? "<null>")} bgItemNull={(itemData.bgItemData == null)}");
                }
            }
            catch (System.Exception e)
            {
                int refId = 0;
                try { refId = itemData.Ref != null ? itemData.Ref.id : 0; } catch { refId = 0; }
                Debug.LogError(
                    $"[{this.GetType().Name}.OnResetRoles] AddRole failed idx={idx} refId={refId} linkUrl={(itemData.linkUrl ?? "<null>")} bgItemNull={(itemData.bgItemData == null)}\n" +
                    $"ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
                );
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnRemoveRole(Solider role)
    {
        // role.ItemData.bgItemData.RemoveRole(role);
        this.roles.Remove(role);
        // 注意：BaseUI.Hide 仅设置 isShow=false，并不会 SetActive(false) 或销毁对象。
        // 因此仅调用 role.Hide() 会导致“尸体/对象”在场景中继续可见（表现为停留时间远超预期）。
        // 这里在回收时通过对象池回收并失活，确保死亡后按预期消失。
        role.Hide();
        if (role != null && role.gameObject != null)
        {
            FightPoolMgr.Instance.Despawn(role.gameObject);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    protected void OnRemoveRoles()
    {
        // this.transform.DOKill();
        // this.transform.position = Vector3.zero;

        foreach (var item in this.roles)
        {
            item.Hide();
            // 注意：BaseUI.Hide 不会 SetActive(false)，批量回收时也需要显式失活，
            // 否则会出现“尸体/对象”长时间不消失（尤其是在死亡后延迟回收触发前就切阶段/停战时）。
            if (item != null && item.gameObject != null)
            {
                FightPoolMgr.Instance.Despawn(item.gameObject);
            }
        }
        this.roles.Clear();

        // this.mapData.campA.Hide();
        // this.mapData.campA = null;
    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();
        // this.OnAddPets();
        // this.OnResetRoles();

        // bool flag = SoliderMgr.Instance.OnCheckTag(ERoleCamp.A);
        // if (flag)
        // {
        //     this.OnChangeTags();
        // }

        // foreach (var item in this.roles)
        // {
        //     item.OnStartFight();
        // }

    }

    public override void OnStartAttack()
    {
        base.OnStartAttack();
        foreach (var item in this.roles)
        {
            if (item.State != EFightRoleState.Die)
                item.OnStartFight();
        }
    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        // EnemyMgr.Instance.OnChangeLevelStep();
        this.OnRemoveRoles();

        // foreach (var item in this.roles)
        // {
        //     item.OnStopFight();
        // }
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        StopAllCoroutines();

        // this.RemoveMonsters();
    }

}
