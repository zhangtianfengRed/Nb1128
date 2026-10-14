using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 怪物
/// 长工
/// 2023-09-15 15:28
/// </summary>
public class MonsterCenter : BaseLivingCenter
{
    private const int GLOBAL_AI_WEIGHT_COUNTER = 1000038;      // 克制权重（千分比）
    private const int GLOBAL_AI_WEIGHT_STATS = 1000039;        // 属性折算权重（千分比）
    private const int GLOBAL_AI_FORMATION_FRONT = 1000040;     // 阵型前排系数（千分比，近战）
    private const int GLOBAL_AI_FORMATION_MIDDLE = 1000041;    // 阵型中排系数（千分比，近战）
    private const int GLOBAL_AI_FORMATION_BACK = 1000042;      // 阵型后排系数（千分比，近战）
    private const int GLOBAL_AI_TIE_JITTER = 1000043;          // 同分随机抖动（千分比）
    private const int GLOBAL_AI_HERO_VALUE_MULTIPLIER = 1000044; // 英雄单位价值倍率（千分比，3000=3x）
    private const int GLOBAL_AI_INIT_UNIT_POWER_TOLERANCE = 1000047; // 初始化单位战力容差（千分比）
    // private List<Solider> roles;
    // private Dictionary<string, BaseMonster> roles;
    //
    // private Transform roleBox;
    //路点
    // private List<List<Vector3>> wayPointss;
    //
    // private BaseHome car;
    // private int oldMonsterPointIndex;

    public override void Init()
    {
        base.Init();
        this.playerData = this.mapData.enemyData.playerDataB;

    }
    /// <summary>
    /// 
    /// </summary>
    // private void InitWayPointss()
    // {
    //     // this.carPoint = this.transform.parent.Find("Car/Car1/attPoint").position;
    //     this.wayPointss.Clear();
    //     Transform pointss = this.transform.Find("Points");
    //     for (int i = 0; i < pointss.childCount; i++)
    //     {
    //         // this.wayPoints.Add(pointss.GetChild(i).position);
    //         this.wayPointss.Add(new List<Vector3>());
    //         Transform points = pointss.GetChild(i);
    //         for (int j = 0; j < points.childCount; j++)
    //         {
    //             this.wayPointss[i].Add(points.GetChild(j).position);
    //         }
    //     }
    //     this.oldMonsterPointIndex = 0;
    // }

    public override void Show()
    {
        base.Show();
        // EnemyMgr.Instance.RemoveMonster += this.OnRemoveRole;
        // EnemyMgr.Instance.StartBrush += this.OnStartBrush;
        // SoliderMgr.Instance.RemoveSolider += this.OnRemoveRole;
    }
    public override void Hide()
    {
        base.Hide();
        // EnemyMgr.Instance.RemoveMonster -= this.OnRemoveRole;
        // EnemyMgr.Instance.StartBrush -= this.OnStartBrush;

        this.OnRemoveRoles();


    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnRemoveRole(Solider role)
    {
        if (role.Camp == ERoleCamp.A) return;
        base.OnRemoveRole(role);

    }
    protected override void OnUseCard(FightBgItemData val)
    {
        if (val.camp == ERoleCamp.A) return;
        base.OnUseCard(val);
    }
    // protected override SoliderData GetSoliderData(SoliderRef soliderRef)
    // {
    //     SoliderData data = base.GetSoliderData(soliderRef);
    //     data.linkUrl = soliderRef.link01;
    //     return data;
    // }
    protected override Solider AddRole(SoliderData soliderData)
    {
        soliderData.linkUrl = soliderData.Ref.link01;
        return base.AddRole(soliderData);
    }

    // private void OnStartBrush()
    // {
    //     Dictionary<int, CardItemData> cardRefsB = this.mapData.enemyData.cardDatasB;
    //     CardItemData itemData = null;
    //     bool flag = false;
    //     foreach (var item in cardRefsB.Values)
    //     {
    //         if (!this.CanUseCard(item.Ref, this.roles))
    //         {
    //             continue;
    //         }
    //         flag = true;
    //         this.OnUseCard(item.Ref, this.roles);
    //         itemData = item;
    //         break;
    //     }
    //     if (flag)
    //     {
    //         itemData.OnChangeNum(-1);
    //         if (itemData.num == 0)
    //         {
    //             cardRefsB.Remove(itemData.id);
    //         }
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnUseCard(CardRef cardRef, List<Solider> roles)
    // {
    //     SkillRef skillRef;
    //     ESkillType skillType;
    //     skillRef = SkillMgr.Instance.GetRef(cardRef.skillID);
    //     skillType = (ESkillType)skillRef.type;
    //     if (skillType == ESkillType.NewSolider)
    //     {
    //         SoliderRef soliderRef = SoliderMgr.Instance.GetRandomSoliderRef();
    //         this.AddRole(soliderRef);

    //     }
    //     else
    //     {
    //         List<Solider> roles2 = SoliderMgr.Instance.GetUpSoliders(roles);
    //         if (skillType == ESkillType.SoliderUpgrade)
    //         {
    //             roles2 = SoliderMgr.Instance.GetUpSoliders(roles);
    //         }
    //         else
    //         {
    //             roles2 = SoliderMgr.Instance.GetOtherSoliders(roles, cardRef);
    //         }
    //         Solider role = NumberUtils.GetRange(roles2);
    //         SoliderData ItemData = role.ItemData;
    //         this.mapData.skillData.OnUserSkillBySoliderData(ItemData, skillRef);
    //         if (skillType == ESkillType.SoliderUpgrade)
    //         {
    //             this.OnRemoveRole(role);
    //             role = null;
    //             role = this.AddRole(ItemData);

    //             if (role.ItemData.Ref.seriesType != 0 || role.ItemData.Ref.synergy)
    //             {
    //                 bool flag = SoliderMgr.Instance.OnCheckTag(ERoleCamp.A);
    //                 if (flag)
    //                 {
    //                     this.OnChangeTags();
    //                 }
    //             }

    //         }
    //         else
    //         {
    //             this.mapData.skillData.OnUserCardBySolider(role, cardRef);
    //         }
    //     }


    // }
    /// <summary>
    /// 
    /// </summary>
    // private bool CanUseCard(CardRef building, List<Solider> roles)
    // {
    //     SkillRef skillRef = SkillMgr.Instance.GetRef(building.skillID);
    //     ESkillType skillType = (ESkillType)skillRef.type;
    //     bool flag = false;
    //     switch (skillType)
    //     {
    //         case ESkillType.NewSolider:
    //             flag = true;
    //             break;
    //         case ESkillType.SoliderUpgrade:
    //             foreach (var item in roles)
    //             {
    //                 if (item.State == EFightRoleState.Die)
    //                 {
    //                     continue;
    //                 }
    //                 if (SoliderMgr.Instance.CanUpSolider(item.ItemData.Ref))
    //                 {
    //                     flag = true;
    //                     break;
    //                 }
    //             }
    //             break;
    //         default:
    //             foreach (var item in roles)
    //             {
    //                 if (item.State == EFightRoleState.Die)
    //                 {
    //                     continue;
    //                 }
    //                 if (TouchBallMgr.Instance.CanUseCard(building, item))
    //                 {
    //                     flag = true;
    //                     break;
    //                 }

    //             }

    //             break;
    //     }
    //     return flag;
    // }
    /// <summary>
    /// 
    /// </summary>
    IEnumerator OnBrushBatchs(SoliderRef monsterRef, int num)
    {
        // for (int j = 0; j < num; j++)
        // {
        //     this.AddMonster(monsterRef);
        yield return new WaitForEndOfFrame();
        // yield return new WaitForSeconds(cd);
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnRefresh()
    {
        // this.OnBuyRole();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnSyntheticRole()
    {
        // Dictionary<int, CardItemData> cardDatas = DictionaryUtils.GetRandomList this.mapData.enemyData.cardDatasB;
        List<Solider> soliders = this.roles;
        // int length = soliders.Count;
        // SoliderData itemData;
        // Dictionary<int, CardItemData> cardDatas
        string key;
        Dictionary<string, List<Solider>> itemDataDiss = new Dictionary<string, List<Solider>>();
        foreach (var item in soliders)
        {
            if (!SoliderMgr.Instance.CanUpSolider(item.ItemData.Ref))
            {
                continue;
            }
            key = item.ItemData.Ref.id + "-" + item.ItemData.Ref.level;
            if (!itemDataDiss.ContainsKey(key))
            {
                itemDataDiss[key] = new List<Solider>();
            }
            itemDataDiss[key].Add(item);
        }
        List<string> ids = new List<string>();
        foreach (var item in itemDataDiss.Keys)
        {
            if (itemDataDiss[item].Count < 2)
            {
                continue;
            }
            ids.Add(item);
        }
        if (ids.Count == 0)
        {
            return;
        }
        int idIndex = NumberUtils.GetRange(ids.Count);
        key = ids[idIndex];
        soliders = itemDataDiss[key];
        int[] idIndexs = NumberUtils.GetRangeArr(ids.Count, 2);
        Solider upItem, synthesizedItem;
        if (NumberUtils.GetSuccessProbability())
        {
            upItem = soliders[idIndexs[0]];
            synthesizedItem = soliders[idIndexs[1]];
        }
        else
        {
            upItem = soliders[idIndexs[1]];
            synthesizedItem = soliders[idIndexs[0]];
        }
        SoliderData upItemData = upItem.ItemData;
        // EnemyMgr.Instance.OnRemoveData(upItem.ItemData);
        this.OnRemoveRole(upItem);
        EnemyMgr.Instance.OnRemoveData(synthesizedItem.ItemData);
        this.OnRemoveRole(synthesizedItem);

        this.mapData.skillData.OnUpgradeSoliderData(upItemData);
        // upItemData.bgItemData.isEmpty = true;
        this.AddRole(upItemData);
    }
    public override void OnEnterLevelResult(bool flag)
    {
        base.OnEnterLevelResult(flag);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnAddPets()
    // {
    //     int length = this.mapData.enemyData.choiceNumsRef.petNum;
    //     SoliderRef soliderRef;
    //     for (int i = 0; i < length; i++)
    //     {
    //         soliderRef = SoliderMgr.Instance.GetRandomSoliderRef();
    //         this.AddRole(soliderRef);
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnResetRoles()
    // {
    //     foreach (var itemData in this.mapData.enemyData.soliderDatasB)
    //     {
    //         this.AddRole(itemData);
    //     }
    // }
    /// <summary>
    /// 改变标签
    /// </summary>
    // private void OnChangeTags()
    // {
    //     foreach (var item in this.roles)
    //     {
    //         item.ItemData.UpdataAttribute();
    //         item.OnChangeTag();
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    private IEnumerator OnChoiceCard(float time)
    {
        if (time > 0f)
        {
            yield return new WaitForSeconds(time);
        }
        List<FightBgItemData> itemDatas = this.mapData.fightBgData.itemDatasB;
        List<FightBgItemData> bgTargets = new List<FightBgItemData>();
        List<FightBgItemData> bgRoles = new List<FightBgItemData>();
        foreach (var item in itemDatas)
        {
            if (item.IsEmpty())
            {
                bgRoles.Add(item);
            }
            else
            {
                // 目标格使用“所有空闲格”（含无卡格），无卡格的 buff 收益自动视为 0
                bgTargets.Add(item);
            }

        }
        int cardLen = bgTargets.Count;
        int roleLen = bgRoles.Count;
        if (cardLen == 0 || roleLen == 0)
        {
            yield break;
        }

        MonsterArrangeConfig config = this.BuildArrangeConfig();
        MonsterArrangeGreedyPlanner planner = new MonsterArrangeGreedyPlanner(this.mapData, config);
        List<MonsterArrangeMove> plans = planner.BuildPlan(bgRoles, bgTargets);
        if (plans == null || plans.Count == 0)
        {
            yield break;
        }

        foreach (var plan in plans)
        {
            if (plan == null || plan.sourceCell == null || plan.targetCell == null)
            {
                continue;
            }
            if (!plan.sourceCell.IsEmpty())
            {
                continue;
            }
            if (plan.targetCell.IsEmpty())
            {
                continue;
            }

            plan.targetCell.CopyAndReset(plan.sourceCell);
            if (plan.virtualSplitCount > 0)
            {
                Debug.Log($"[MonsterArrangeAI] virtualSplit={plan.virtualSplitCount}, score={plan.score:F2}, source=({plan.sourceCell.XY.x},{plan.sourceCell.XY.y}), target=({plan.targetCell.XY.x},{plan.targetCell.XY.y})");
            }
            if (time > 0f)
            {
                yield return new WaitForSeconds(time);
            }
        }
    }
    private MonsterArrangeConfig BuildArrangeConfig()
    {
        MonsterArrangeConfig cfg = new MonsterArrangeConfig();
        cfg.weightCounter = this.GetGlobalPermilleOrDefault(GLOBAL_AI_WEIGHT_COUNTER, 200);
        cfg.weightStats = this.GetGlobalPermilleOrDefault(GLOBAL_AI_WEIGHT_STATS, 800);
        cfg.formationFront = this.GetGlobalPermilleOrDefault(GLOBAL_AI_FORMATION_FRONT, 100);
        cfg.formationMiddle = this.GetGlobalPermilleOrDefault(GLOBAL_AI_FORMATION_MIDDLE, 0);
        cfg.formationBack = this.GetGlobalPermilleOrDefault(GLOBAL_AI_FORMATION_BACK, -300);
        cfg.heroValueMultiplier = this.GetGlobalPermilleOrDefault(GLOBAL_AI_HERO_VALUE_MULTIPLIER, 3000);
        cfg.tieJitterPermille = this.GetGlobalIntOrDefault(GLOBAL_AI_TIE_JITTER, 5);
        return cfg;
    }
    private int GetGlobalIntOrDefault(int id, int defaultVal)
    {
        if (PlayerMgr.Instance == null)
        {
            return defaultVal;
        }
        try
        {
            return PlayerMgr.Instance.GetGlobalVal(id);
        }
        catch
        {
            return defaultVal;
        }
    }
    private float GetGlobalPermilleOrDefault(int id, int defaultPermille)
    {
        int val = this.GetGlobalIntOrDefault(id, defaultPermille);
        return val / 1000f;
    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();

        // 微信小游戏无行号：这里做关键判空与兜底，避免 choiceNumsRef/PlayerMgr 等偶发为空导致整轮布阵中断
        if (this.mapData == null)
        {
            Debug.LogError("[MonsterCenter.OnStartArrange] mapData is null");
            return;
        }
        if (this.mapData.enemyData == null)
        {
            Debug.LogError("[MonsterCenter.OnStartArrange] enemyData is null");
            return;
        }

        int petNum = 0;
        if (this.mapData.enemyData.choiceNumsRef == null)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] choiceNumsRef is null. choiceNums={this.mapData.enemyData.choiceNums}");
            petNum = 0;
        }
        else
        {
            petNum = this.mapData.enemyData.choiceNumsRef.petNum;
        }

        try { this.OnAddPetsByPlayerSnapshot(ERoleCamp.B, petNum); }
        catch (System.Exception e)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] step=OnAddPets failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try { this.OnResetRoles(this.mapData.enemyData.soliderDatasB); }
        catch (System.Exception e)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] step=OnResetRoles failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try { this.OnAddCards(ERoleCamp.B); }
        catch (System.Exception e)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] step=OnAddCards failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        // this.time = 6;
        float time = 0f;
        try
        {
            if (PlayerMgr.Instance == null)
            {
                Debug.LogError("[MonsterCenter.OnStartArrange] PlayerMgr.Instance is null");
                time = 0f;
            }
            else
            {
                time = PlayerMgr.Instance.GetGlobalVal(1000013) / 1000f;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] GetGlobalVal(1000013) failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            time = 0f;
        }

        try { StartCoroutine(this.OnChoiceCard(time)); }
        catch (System.Exception e)
        {
            Debug.LogError($"[MonsterCenter.OnStartArrange] StartCoroutine(OnChoiceCard) failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        // TimeManager.Instance.Loop(time, this.OnStartBrush);

        // float time = PlayerMgr.Instance.GetGlobalVal(1000012) / 1000f;
        // TimeManager.Instance.Loop(time, this.OnRefresh);
        // time = PlayerMgr.Instance.GetGlobalVal(1000010) / 1000f;
        // TimeManager.Instance.Loop(time, this.OnSyntheticRole);

        // this.OnResetRoles();
        // this.OnAddCards();
        // this.OnAddPets();

        // bool flag = SoliderMgr.Instance.OnCheckTag(ERoleCamp.B);
        // if (flag)
        // {
        //     this.OnChangeTags();
        // }

        // this.topView.OnStartAttack();
        // this.InitData();
    }

    private void OnAddPetsByPlayerSnapshot(ERoleCamp camp, int length)
    {
        if (length <= 0) return;
        if (camp != ERoleCamp.B)
        {
            this.OnAddPets(camp, length);
            return;
        }

        int targetPower = 0;
        int targetRefCount = 0;
        if (this.mapData != null && this.mapData.enemyData != null)
        {
            targetPower = this.mapData.enemyData.GetCachedRoundPlayerInitUnitCombatPower();
            targetRefCount = this.mapData.enemyData.GetCachedRoundPlayerInitUnitRefCount();
        }

        // 玩家方快照不可用时，回退旧逻辑。
        if (targetPower <= 0 || targetRefCount <= 0)
        {
            this.OnAddPets(camp, length);
            return;
        }

        int tolerancePermille = this.GetGlobalIntOrDefault(GLOBAL_AI_INIT_UNIT_POWER_TOLERANCE, 0);
        if (tolerancePermille < 0) tolerancePermille = 0;

        List<SoliderRef> refs = this.RollInitRefsNearTargetPower(length, targetPower, tolerancePermille);
        if (refs == null || refs.Count == 0)
        {
            this.OnAddPets(camp, length);
            return;
        }
        this.AddPetsByRefs(camp, refs);
    }

    private List<SoliderRef> RollInitRefsNearTargetPower(int length, int targetPower, int tolerancePermille)
    {
        int maxTry = Mathf.Max(20, length * 12);
        if (tolerancePermille < 0) tolerancePermille = 0;
        float toleranceFactor = 1f + tolerancePermille / 1000f;
        int minPower = Mathf.Max(0, Mathf.FloorToInt(targetPower / toleranceFactor));
        int maxPower = Mathf.CeilToInt(targetPower * toleranceFactor);

        List<SoliderRef> best = null;
        int bestGap = int.MaxValue;

        for (int i = 0; i < maxTry; i++)
        {
            List<SoliderRef> refs = SoliderMgr.Instance.GetRandomSoliderRef(length, this.playerData.typeAndLvDic);
            if (refs == null || refs.Count == 0) continue;

            int power = this.CalcInitUnitCombatPower(refs);
            int gap = Mathf.Abs(power - targetPower);
            if (best == null || gap < bestGap)
            {
                best = refs;
                bestGap = gap;
            }

            if (power >= minPower && power <= maxPower)
            {
                return refs;
            }
        }

        return best;
    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        // TimeManager.Instance.RemoveLoop(this.OnStartBrush);
        // TimeManager.Instance.RemoveLoop(this.OnRefresh);
        // TimeManager.Instance.RemoveLoop(this.OnSyntheticRole);

    }

    public override void OnStartAttack()
    {
        base.OnStartAttack();


        // foreach (var item in this.roles)
        // {
        //     if (item.State != EFightRoleState.Die)
        //         item.OnStartFight();
        // }

    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();

        // this.OnRemoveRoles();

        // TimeManager.Instance.RemoveLoop(this.OnBrushBatchs2);
        // this.RemoveCamp();
        // EnemyMgr.Instance.OnChangeLevelStep();

        // foreach (var item in this.roles)
        // {
        //     if (item.State != EFightRoleState.Die)
        //         item.OnStopFight();
        // }
    }
    // public override void OnLevelStepEnd()
    // {
    //     base.OnLevelStepEnd();

    // }
    public override void OnStartFight()
    {
        base.OnStartFight();

        // this.InitWayPointss();
    }

    public override void OnEndFight()
    {
        base.OnEndFight();

        // TimeManager.Instance.RemoveLoop(this.OnStartBrush);
        // TimeManager.Instance.RemoveLoop(this.OnRefresh);
        // TimeManager.Instance.RemoveLoop(this.OnSyntheticRole);

    }

}