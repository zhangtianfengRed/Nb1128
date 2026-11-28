using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-04 11:14
/// </summary>
public class SoliderCenter : BaseLivingCenter
{
    private struct RoundSkillSummonAnimItem
    {
        public Solider role;
        public Vector3 fromPos;
    }

    private bool waitingRecruitChoice;
    private bool mergeHintShown;
    private bool mergePlanning;
    private float nextMergeRefresh;
    private const float MergeRefreshInterval = .15f;
    private HashSet<Solider> mergeReadyUnits = new HashSet<Solider>();
    private HashSet<Solider> mergeReadyCandidates = new HashSet<Solider>();

    private static SoliderRef GetMergeRef(FightBgItemData source, FightBgItemData target)
    {
        if (source == null || target == null || source == target || source.camp != ERoleCamp.A || target.camp != ERoleCamp.A
            || source.roles.Count == 0 || target.roles.Count == 0)
            return null;

        SoliderRef row = source.roles[0]?.ItemData?.Ref;
        if (row == null || row.isHero || row.quality < 1 || row.quality > 2)
            return null;
        int count = SoliderData.GetCellCapacity(row, source.camp);
        if (source.roles.Count != count || target.roles.Count != count
            || source.roleDatas.Count != count || target.roleDatas.Count != count)
            return null;
        for (int i = 0; i < count; i++)
        {
            if (!IsMergeMember(source.roles[i], row) || !IsMergeMember(target.roles[i], row))
                return null;
        }

        SoliderRef next = SoliderMgr.Instance.GetNextSoliderRef(target.roles[0].ItemData.Ref);
        if (next == null)
            return null;
        int keep = SoliderData.GetCellCapacity(next, target.camp);
        if (keep > count)
            return null;
        if (!SoliderData.IsStarSingleton(next, target.camp))
        {
            // The second-star squad preserves each surviving soldier's permanent level.
            for (int i = 1; i < keep; i++)
            {
                if (SoliderMgr.Instance.GetNextSoliderRef(target.roles[i].ItemData.Ref) == null)
                    return null;
            }
        }
        return next;
    }

    private static bool IsMergeMember(Solider unit, SoliderRef row)
    {
        SoliderRef member = unit?.ItemData?.Ref;
        return member != null && unit.State != EFightRoleState.Die && member.soliderType == row.soliderType
            && member.quality == row.quality;
    }

    private static bool CanMergeToward(FightBgItemData source, FightBgItemData target)
    {
        SoliderRef next = GetMergeRef(source, target);
        return next != null && (next.quality < 3 || !target.HasCard());
    }

    private void Update()
    {
        if (!this.isShow || !this.mergePlanning || Time.unscaledTime < this.nextMergeRefresh)
            return;

        this.nextMergeRefresh = Time.unscaledTime + MergeRefreshInterval;
        this.RefreshMergeReadyUnits();
    }

    private void RefreshMergeReadyUnits()
    {
        List<FightBgItemData> cells = this.mapData?.fightBgData?.itemDatasA;
        if (!this.mergePlanning || !this.isShow || cells == null)
            return;

        this.mergeReadyCandidates.Clear();
        for (int i = 0; i < cells.Count; i++)
        {
            FightBgItemData first = cells[i];
            if (first == null || first.roles.Count == 0)
                continue;
            for (int j = i + 1; j < cells.Count; j++)
            {
                FightBgItemData second = cells[j];
                if (!CanMergeToward(first, second) && !CanMergeToward(second, first))
                    continue;
                AddSquadMembers(first, this.mergeReadyCandidates);
                AddSquadMembers(second, this.mergeReadyCandidates);
            }
        }

        foreach (Solider unit in this.mergeReadyUnits)
            if (unit != null && !this.mergeReadyCandidates.Contains(unit))
                unit.SetMergeReadyGlow(false);
        foreach (Solider unit in this.mergeReadyCandidates)
            // Summon animation can temporarily disable a unit and reset its renderer.
            // The renderer ignores repeat requests with the same material.
            if (unit != null && unit.isActiveAndEnabled)
                unit.SetMergeReadyGlow(true);

        HashSet<Solider> previous = this.mergeReadyUnits;
        this.mergeReadyUnits = this.mergeReadyCandidates;
        this.mergeReadyCandidates = previous;
        this.mergeReadyCandidates.Clear();
        if (!this.mergeHintShown && this.mergeReadyUnits.Count > 0)
        {
            this.mergeHintShown = true;
            PromptMgr.Instance.ShowRollPrompt("拖动同兵种、同星级的两支满编小队合成升星");
        }
    }

    private static void AddSquadMembers(FightBgItemData cell, HashSet<Solider> members)
    {
        foreach (Solider unit in cell.roles)
            members.Add(unit);
    }

    private void StopMergePlanning()
    {
        this.mergePlanning = false;
        foreach (Solider unit in this.mergeReadyUnits)
            if (unit != null)
                unit.SetMergeReadyGlow(false);
        this.mergeReadyUnits.Clear();
        this.mergeReadyCandidates.Clear();
    }

    private void OnDisable()
    {
        this.StopMergePlanning();
    }

    public bool TryMergeSquads(FightBgItemData source, FightBgItemData target)
    {
        SoliderRef next = GetMergeRef(source, target);
        if (next == null)
            return false;
        if (next.quality == 3 && target.HasCard())
        {
            PromptMgr.Instance.ShowRollPrompt("三星已是最终形态，无法放置在增益地块上");
            source.RefreshRolesLayout();
            return true;
        }

        var targetRoles = new List<Solider>(target.roles);
        int keep = SoliderData.GetCellCapacity(next, target.camp);
        List<SoliderData> roster = this.mapData.enemyData.soliderDatasA;
        var staged = new List<Solider>(keep);
        var rosterIndices = new int[keep];
        try
        {
            if (this.roleBox == null || target.pointss.Count < keep || target.pointss[keep - 1].Count < keep)
                throw new System.InvalidOperationException("The promoted squad has no valid layout.");
            for (int i = 0; i < keep; i++)
            {
                SoliderData previous = targetRoles[i].ItemData;
                rosterIndices[i] = roster.IndexOf(previous);
                if (rosterIndices[i] < 0)
                    throw new System.InvalidOperationException("A promotion candidate is missing from the roster.");

                SoliderRef promoted = SoliderMgr.Instance.GetNextSoliderRef(previous.Ref);
                var data = new SoliderData
                {
                    camp = previous.camp,
                    seriesVal = previous.seriesVal,
                    synergyVal = previous.synergyVal,
                    isKillReinforcement = previous.isKillReinforcement,
                    linkUrl = promoted.link
                };
                data.SetRef(promoted);
                data.FusionSkillPending = data.IsFinalStar;
                if (!data.IsFinalStar)
                {
                    data.skillRefs.AddRange(previous.skillRefs);
                    this.mapData.skillData.OnUserSkillsBySoliderData(data, data.skillRefs);
                }
                data.UpdataAttribute();
                Solider unit = this.AddRoleByUrl(data.linkUrl, this.roleBox, data);
                if (unit == null)
                    throw new System.InvalidOperationException("Missing promoted prefab: " + data.linkUrl);
                staged.Add(unit);
                unit.transform.position = data.currPos = target.pointss[keep - 1][i];
                unit.Show();
            }
        }
        catch (System.Exception error)
        {
            foreach (Solider unit in staged)
                this.OnRemoveRole(unit);
            Debug.LogWarning("[SoliderCenter] Squad promotion cancelled: " + error.Message);
            PromptMgr.Instance.ShowRollPrompt("暂时无法升星，部队已保留");
            source.RefreshRolesLayout();
            return true;
        }

        for (int i = 0; i < keep; i++)
            roster[rosterIndices[i]] = staged[i].ItemData;
        foreach (Solider unit in new List<Solider>(source.roles))
            this.RemoveMergeUnit(source, unit);
        foreach (Solider unit in targetRoles)
            this.RemoveMergeUnit(target, unit);

        source.id = 0;
        source.soliderRef = null;
        source.pointIndex = 0;
        target.pointIndex = 0;
        target.SetRef(next);
        foreach (Solider unit in staged)
        {
            unit.ItemData.SetBgItemData(target);
            target.AddRoleData(unit.ItemData);
            target.AddRole(unit);
            this.roles.Add(unit);
        }
        target.RefreshRolesLayout();
        this.CheckCardTriggerOnAddRolePublic(source);
        this.CheckCardTriggerOnAddRolePublic(target);
        this.RefreshMergeReadyUnits();
        FightMgr.Instance.affixMgr?.RebuildUnlockAffixRuntimeAndTriggerNew();
        SoundMgr.Instance.Play(SoundId.FightSoliderUp);
        return true;
    }

    private void RemoveMergeUnit(FightBgItemData cell, Solider unit)
    {
        SoliderData data = unit.ItemData;
        this.OnRemoveRole(unit);
        cell.roleDatas.Remove(data);
        EnemyMgr.Instance.OnRemoveData(data);
    }

    // RoundSkill 召唤动画队列：用于“多个士兵依次跳出”，避免同时播放导致视觉/落点错乱
    private readonly System.Collections.Generic.List<RoundSkillSummonAnimItem> pendingRoundSkillSummonAnims =
        new System.Collections.Generic.List<RoundSkillSummonAnimItem>(16);
    private Coroutine roundSkillSummonAnimRoutine;

    public override void Init()
    {
        base.Init();
        this.playerData = this.mapData.enemyData.playerDataA;

    }

    private SoliderMgr subscribedSoliderMgr;

    public override void Show()
    {
        base.Show();
        if (this.subscribedSoliderMgr != null) return;

        var manager = SoliderMgr.Instance;
        this.subscribedSoliderMgr = manager;
        manager.AddSoliderByPos += this.OnAddSoliderByPos;
        manager.AddSolider += this.OnAddSolider;
        manager.AddSoliders += this.OnAddRoles;
        manager.UpdataSoliderBySkill += this.OnUpdataSoliderBySkill;
        manager.UpdataSolider += this.OnUpdataSolider;
    }

    public override void Hide()
    {
        this.StopMergePlanning();
        base.Hide();
        UnsubscribeSoliderEvents();
        this.OnRemoveRoles();
    }

    protected override void OnDestroy()
    {
        this.StopMergePlanning();
        UnsubscribeSoliderEvents();
        base.OnDestroy();
    }

    private void UnsubscribeSoliderEvents()
    {
        var manager = this.subscribedSoliderMgr;
        if (manager == null) return;

        this.subscribedSoliderMgr = null;
        manager.AddSoliderByPos -= this.OnAddSoliderByPos;
        manager.AddSolider -= this.OnAddSolider;
        manager.AddSoliders -= this.OnAddRoles;
        manager.UpdataSoliderBySkill -= this.OnUpdataSoliderBySkill;
        manager.UpdataSolider -= this.OnUpdataSolider;
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnRemoveRole(Solider role)
    {
        if (role.Camp == ERoleCamp.B) return;
        if (this.mergeReadyUnits.Remove(role))
            role.SetMergeReadyGlow(false);
        this.nextMergeRefresh = 0f;
        base.OnRemoveRole(role);
    }
    public override void CheckCardTriggerOnAddRolePublic(FightBgItemData bgItemData)
    {
        base.CheckCardTriggerOnAddRolePublic(bgItemData);
        this.nextMergeRefresh = 0f;
    }
    protected override void OnUseCard(FightBgItemData val)
    {
        if (val.camp == ERoleCamp.B) return;
        base.OnUseCard(val);
    }
    protected override Solider AddRole(SoliderData soliderData)
    {
        soliderData.linkUrl = soliderData.Ref.link;
        Solider unit = base.AddRole(soliderData);
        if (unit != null && !soliderData.Ref.isHero && soliderData.Ref.quality < 3
            && soliderData.bgItemData.roles.Count == soliderData.maxNum)
            this.nextMergeRefresh = 0f;
        return unit;
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnAddRoles(SoliderRef soliderRef, int num, Vector3 pos)
    {
        // SoliderData soliderData;
        // int index;
        // int bornPoint = soliderRef.bornPoint - 1;
        // int[] indexs = this.GetPosIndexs(bornPoint, num);
        // Solider role;
        // for (int i = 0; i < num; i++)
        // {
        //     soliderData = new SoliderData();
        //     soliderData.SetRef(soliderRef);

        //     index = indexs[i];
        //     // role = this.AddSoliderByUrl(soliderData.Ref.link, this.monsterBox, soliderData);
        //     Vector3 vector3 = this.wayPointss[index];

        //     role = this.AddSolider(soliderData, pos, vector3);
        //     // vector3.x += this.mapData.enemyData.GetMapPosX();
        //     // role.transform.position = vector3;
        //     // role.Show();

        //     // this.roles.Add(role);
        // }

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnUpdataSoliderBySkill(Solider solider, SkillRef skillRef)
    {
        // SoliderData soliderData = solider.ItemData;
        // this.OnRemoveSolider(solider);
        // Solider role = this.OnAddSolider(soliderData);
        Solider role = this.OnUpdataSolider2(solider);
        if (role.ItemData.Ref.seriesType != 0 || role.ItemData.Ref.synergy)
        {
            bool flag = SoliderMgr.Instance.OnCheckTag(ERoleCamp.A);
            if (flag)
            {
                this.OnChangeTags();
            }
        }
        role.AddEffect(skillRef.para7);
    }
    private void OnUpdataSolider(Solider solider)
    {
        Solider role = this.OnUpdataSolider2(solider);

    }
    private Solider OnUpdataSolider2(Solider solider)
    {
        SoliderData soliderData = solider.ItemData;
        this.OnRemoveRole(solider);
        soliderData.SetRef(SoliderMgr.Instance.GetNextSoliderRef(soliderData.Ref));
        Solider role = this.AddRole(soliderData);
        return role;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddSolider(SoliderData soliderData)
    {
        // FightBgItemData bgItemData = EnemyMgr.Instance.GetCellItemData(ERoleCamp.A);
        // Vector3 pos = soliderData.bgItemData.pos;
        // 注意：不要在这里提前调用 GetPoint()，否则 BaseLivingCenter.AddRole 里还会再调用一次，
        // 会导致 pointIndex 增加两次，从而出现“落点不正确，拖动一次才正确”的问题。
        Solider role = this.AddRole(soliderData);

        // RoundSkill 召唤表现：立刻播放“抛物线落点”动画（不再依赖重建流程）
        if (role != null && soliderData.isRoundSkillSummon)
        {
            Vector3 fromPos = soliderData.roundSkillFromPos;
            soliderData.isRoundSkillSummon = false;
            Vector3 endPos = (role.ItemData != null) ? role.ItemData.currPos : role.transform.position;
            if (!IsFinite(fromPos) || fromPos.sqrMagnitude < 0.0001f)
            {
                // 兜底：若 UI 投影失败导致起点异常（常见为原点），从目标点上方起跳，避免“飞到地图外/原点”。
                fromPos = endPos + new Vector3(0f, 2f, 0f);
            }

            // 多个召唤会在一帧内连续触发 OnAddSolider：这里入队，统一按顺序播放，避免“多个士兵一起跳出来”。
            pendingRoundSkillSummonAnims.Add(new RoundSkillSummonAnimItem { role = role, fromPos = fromPos });

            // 未轮到播放动画前不要露出来（需求：未播放动画的士兵不应直接出现在目标位置）
            role.gameObject.SetActive(false);
            if (roundSkillSummonAnimRoutine == null)
            {
                roundSkillSummonAnimRoutine = StartCoroutine(PlayRoundSkillSummonAnimQueue());
            }
        }
    }

    private static bool IsFinite(Vector3 v)
    {
        return !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                 float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));
    }

    private System.Collections.IEnumerator PlayRoundSkillSummonAnimQueue()
    {
        // 与 BaseLivingCenter.OnMoveRoles 完全一致的节奏：
        // - 先把所有待出兵角色隐藏
        // - 依次激活并从起点飞到落点
        // - 每个间隔使用 global:1000017（秒）
        float time = 0.05f;
        try { time = PlayerMgr.Instance.GetGlobalVal(1000017) / 1000f; } catch { }
        if (time < 0.02f) time = 0.02f;
        // 用户决策：本批召唤小兵改为整队同时起飞、编队落地（不再逐只错峰，
        // 逐只落点分散在相邻格上的观感差）；保留 1000017 读取仅作最小起飞间隔下限备用。
        bool flyTogether = true;
        if (!flyTogether && time < 0.02f) time = 0.02f;

        // 关键：先等一帧再起飞。召唤是同一帧内逐只入队的：若不等待，队列在第 1 只入队时
        // 就同步执行完毕（此时列表只有它自己），每只兵各自起一条协程，并按“加兵过程中的
        // 中间站位方案”（1 人/2 人方案）记录抛物线目标点；待本批加完 RefreshRolesLayout
        // 重排成一横排后，抛物线落地仍会把兵吸附回旧目标点，最终 3 只分别停在
        // 1/2/3 人三种方案的点上，表现为“挤成一坨、不成排”。
        // 等一帧后同批加兵与最终重排均已完成，此时再读 currPos 即为最终一横排点位。
        yield return null;

        for (int i = 0; i < pendingRoundSkillSummonAnims.Count; i++)
        {
            var r = pendingRoundSkillSummonAnims[i].role;
            if (r != null) r.gameObject.SetActive(false);
        }

        int length = pendingRoundSkillSummonAnims.Count;
        for (int i = 0; i < length; i++)
        {
            var item = pendingRoundSkillSummonAnims[i];
            var role = item.role;
            if (role == null) continue;

            Vector3 endPos = role.ItemData != null ? role.ItemData.currPos : role.transform.position;
            Vector3 startPos = item.fromPos;
            startPos.z = endPos.z;

            role.gameObject.SetActive(true);
            role.transform.position = startPos;

            var parabola = role.gameObject.GetComponent<Parabola2D>();
            if (parabola == null) parabola = role.gameObject.AddComponent<Parabola2D>();

            // 整队同时起飞：全部同帧发射；最后一只仍挂落地回调（仅表现用，不驱动 OnStartNextCard）
            if (i == length - 1)
            {
                parabola.OnStart(endPos);
                SoundMgr.Instance.Play(SoundId.NewSoliderMove);
            }
            else
            {
                parabola.OnStart(endPos);
                if (!flyTogether)
                {
                    yield return new WaitForSecondsRealtime(time);
                    SoundMgr.Instance.Play(SoundId.NewSoliderMove);
                }
            }
        }

        // 兜底：若播放期间仍有后续召唤追加入队（超出本次 length 快照），不能把已隐藏的
        // 它们直接丢弃（会隐身到下轮重建）；此处直接落到各自最终点位并激活。
        // 只能从 length 起遍历：已起飞的兵绝不能在此改位置——抛物线初速度在 OnStart 时
        // 已按起跳点算好，同帧把它们挪到落点会让抛物线从落点再飞一整段“起跳点→落点”
        // 位移（表现为兵飞过地块后又瞬移回地块上，不在地块上正常落地）。
        for (int i = length; i < pendingRoundSkillSummonAnims.Count; i++)
        {
            var leftoverRole = pendingRoundSkillSummonAnims[i].role;
            if (leftoverRole == null) continue;
            leftoverRole.gameObject.SetActive(true);
            if (leftoverRole.ItemData != null)
            {
                leftoverRole.transform.position = leftoverRole.ItemData.currPos;
            }
        }
        pendingRoundSkillSummonAnims.Clear();
        roundSkillSummonAnimRoutine = null;
    }


    /// <summary>
    /// 
    /// </summary>
    private void OnAddSoliderByPos(SoliderData soliderData, Vector3 pos)
    {
        // string url = "Prefab/Fight/Role/Role01";
        pos.z = 0;
        soliderData.currPos = pos;
        this.AddRole(soliderData);
        // string url = soliderData.Ref.link;
        // Solider role = this.AddSoliderByUrl(url, this.monsterBox, soliderData);
        // pos.z = 0;
        // role.transform.position = pos;
        // role.Show();

        // role.transform.SetParent(GameUI.Instance.sceneUI.transform);
        // FunctionUtils.SetLayerContainsChildren(role.transform, FightEnum.UI);
        // monsters.transform.localScale *= 100F;

        // Transform body = role.transform.Find("body");
        // Vector3 bodyPos = body.localPosition;
        // bodyPos.z += 5;
        // body.localPosition = bodyPos;
        // role.transform.DOMove(vector3, 1).OnComplete(() =>
        // {
        //     role.transform.SetParent(this.monsterBox.transform);
        //     // monsters.transform.localScale /= 100F;
        //     FunctionUtils.SetLayerContainsChildren(role.transform, FightEnum.Role);
        //     // vector3.x += this.mapData.enemyData.GetMapPosX();
        //     // vector3.z = this.wayPoints[0].z;
        //     role.transform.position = vector3;

        //     bodyPos.z -= 5;
        //     body.localPosition = bodyPos;

        //     role.Show();
        // });
        // this.roles.Add(role);

        // if (!this.mapData.enemyData.isStartBrushingMonsters)
        // {
        //     this.mapData.enemyData.isStartBrushingMonsters = true;
        //     EnemyMgr.Instance.OnStartBrush();
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    // private Solider AddSolider(SoliderData soliderData, Vector3 from, Vector3 to)
    // {
    //     Solider role = this.AddSoliderByUrl(soliderData.Ref.link, this.roleBox, soliderData);

    //     from.z += 1;//防止阴影看不到
    //     to.z += 1;
    //     role.transform.position = from;

    //     role.transform.SetParent(GameUI.Instance.sceneUI.transform);
    //     FunctionUtils.SetLayerContainsChildren(role.transform, FightEnum.UI);
    //     // monsters.transform.localScale *= 100F;

    //     role.OnChangeOrder(to.y);
    //     Transform body = role.transform.Find("body");
    //     Vector3 bodyPos = body.localPosition;
    //     bodyPos.z += 5;
    //     body.localPosition = bodyPos;
    //     role.transform.DOMove(to, 1).OnComplete(() =>
    //     {
    //         role.transform.SetParent(this.roleBox.transform);
    //         // monsters.transform.localScale /= 100F;
    //         FunctionUtils.SetLayerContainsChildren(role.transform, FightEnum.Role);
    //         // to.x += this.mapData.enemyData.GetMapPosX();
    //         to.z -= 1;
    //         // vector3.z = this.wayPoints[0].z;
    //         role.transform.position = to;

    //         bodyPos.z -= 5;
    //         body.localPosition = bodyPos;
    //         // this.OnChangeOrder(pos.y);
    //         role.Show();
    //     });
    //     this.roles.Add(role);
    //     return role;
    // }
    // private int[] GetPosIndexs(int type, int num)
    // {
    //     int[] indexs = NumberUtils.GetRangeArr(this.wayPointss[type].Count, num);
    //     // while (oldMonsterPointIndex == index)
    //     // {
    //     //     index = NumberUtils.GetRange(0, this.wayPoints.Count);
    //     // }
    //     // int index = this.oldMonsterPointIndex;
    //     // this.oldMonsterPointIndex++;
    //     // if (this.oldMonsterPointIndex >= this.wayPoints.Count)
    //     // {
    //     //     this.oldMonsterPointIndex = 0;
    //     // }
    //     return indexs;
    // }
    private int GetPosIndex()
    {
        // int index = NumberUtils.GetRange(0, this.wayPoints.Count);
        // while (oldMonsterPointIndex == index)
        // {
        //     index = NumberUtils.GetRange(0, this.wayPoints.Count);
        // }
        // int index = this.oldMonsterPointIndex;
        this.oldMonsterPointIndex++;
        if (this.oldMonsterPointIndex >= this.wayPointss.Count)
        {
            this.oldMonsterPointIndex = 0;
        }
        return this.oldMonsterPointIndex;
    }


    /// <summary>
    /// 
    /// </summary>
    private void OnStartBrush()
    {

        // if (this.mapData.campA != null)
        // {
        //     this.mapData.campA.ItemData.SetRef(SoliderMgr.Instance.data.homeBaseRef);
        //     return;
        // }
        // CampData data = new CampData();
        // data.SetRef(SoliderMgr.Instance.data.homeBaseData.currRef);
        // GameObject obj = UIMgr.Instance.AddPrefab(data.Ref.link, this.transform.parent.Find("Home").gameObject);
        // BaseCamp camp = obj.AddComponent<CampA>();
        // camp.Init(data);
        // this.mapData.campA = camp;
        // SoliderRef soliderRef = SoliderMgr.Instance.GetRandomSolider();

        // this.AddMonster(soliderRef);

    }


    // public override void OnEnterLevelResult(bool flag)
    // {
    //     base.OnEnterLevelResult(flag);
    // }

    /// <summary>
    /// 
    /// </summary>
    // public override void OnStartNextLevelStep()
    // {
    //     base.OnStartNextLevelStep();

    //     // this.OnMove();
    //     // this.RemoveMonsters();

    // }
    public override void OnStartArrange()
    {
        base.OnStartArrange();

        var initRefs = this.OnAddPets(ERoleCamp.A, this.mapData.enemyData.choiceNumsRef.petNum);
        this.CacheRoundInitUnitSnapshot(initRefs);
        this.OnResetRoles(this.mapData.enemyData.soliderDatasA);
        this.OnAddCards(ERoleCamp.A);
        this.mergePlanning = true;
        this.nextMergeRefresh = 0f;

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

    public void ContinueStartArrangeAfterRecruit()
    {
        // 防重入：招募完成后只继续一次
        if (!waitingRecruitChoice) return;
        waitingRecruitChoice = false;

        // RoundSkill 在 OnStartArrange 阶段插入招募后，会在这里继续“本轮布阵”流程。
        // 此时 soliderDatasA 里可能已经新增了若干 SoliderData（来自 RoundSkill 召唤）。
        // 为避免同一格子 pointIndex/roles 在重建时累积导致 GetPoint 越界，这里先把格子点位索引重置。
        try
        {
            var list = this.mapData != null && this.mapData.fightBgData != null ? this.mapData.fightBgData.itemDatasA : null;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    var bg = list[i];
                    if (bg == null) continue;
                    bg.pointIndex = 0;
                    if (bg.roles != null) bg.roles.Clear();
                }
            }
        }
        catch { }

        var initRefs = this.OnAddPets(ERoleCamp.A, this.mapData.enemyData.choiceNumsRef.petNum);
        this.CacheRoundInitUnitSnapshot(initRefs);
        this.OnResetRolesWithRoundSkillAnim(this.mapData.enemyData.soliderDatasA);
        this.OnAddCards(ERoleCamp.A);

        // RoundSkill 会导致 OnAddCards 延后执行（不再发生在 FightBgCenter.OnStartArrange 之前），
        // 因此需要在这里手动刷新一次地格卡牌显示，否则玩家首回合会“看不到地格增益”。
        try
        {
            var bgData = this.mapData != null ? this.mapData.fightBgData : null;
            if (bgData != null)
            {
                if (bgData.itemsA != null)
                {
                    for (int i = 0; i < bgData.itemsA.Count; i++)
                    {
                        var it = bgData.itemsA[i];
                        if (it != null) it.OnShowItem();
                    }
                }
                // FightBgData 仅存 itemsA（B侧不需要拖拽/显示逻辑），因此这里不刷新 itemsB
            }
        }
        catch { }
    }

    private void OnResetRolesWithRoundSkillAnim(System.Collections.Generic.List<SoliderData> soliderDatas)
    {
        if (soliderDatas == null) return;

        var animList = new System.Collections.Generic.List<RoundSkillSummonAnimItem>(8);
        foreach (var itemData in soliderDatas)
        {
            if (itemData == null) continue;
            itemData.OnReset();
            this.mapData.skillData.OnUserSkillsBySoliderData(itemData, itemData.skillRefs);
            Solider role = this.AddRole(itemData);

            if (itemData.isRoundSkillSummon && role != null)
            {
                animList.Add(new RoundSkillSummonAnimItem { role = role, fromPos = itemData.roundSkillFromPos });
                itemData.isRoundSkillSummon = false;
            }
        }

        if (animList.Count > 0)
        {
            StartCoroutine(PlayRoundSkillSummonAnim(animList));
        }
    }

    private System.Collections.IEnumerator PlayRoundSkillSummonAnim(System.Collections.Generic.List<RoundSkillSummonAnimItem> list)
    {
        if (list == null || list.Count == 0) yield break;

        float interval = 0.05f;
        try { interval = PlayerMgr.Instance.GetGlobalVal(1000017) / 1000f; } catch { }
        if (interval < 0.02f) interval = 0.02f;

        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            var role = item.role;
            var fromPos = item.fromPos;
            if (role == null) continue;

            Vector3 endPos = role.ItemData != null ? role.ItemData.currPos : role.transform.position;
            fromPos.z = endPos.z;

            role.gameObject.SetActive(false);
            yield return null;
            role.gameObject.SetActive(true);
            role.transform.position = fromPos;

            var parabola = role.gameObject.GetComponent<Parabola2D>();
            if (parabola == null) parabola = role.gameObject.AddComponent<Parabola2D>();
            parabola.OnStart(endPos);
            SoundMgr.Instance.Play(SoundId.NewSoliderMove);

            yield return new WaitForSecondsRealtime(interval);
        }
    }

    private void CacheRoundInitUnitSnapshot(System.Collections.Generic.List<SoliderRef> refs)
    {
        if (this.mapData == null || this.mapData.enemyData == null) return;
        int combatPower = this.CalcInitUnitCombatPower(refs);
        int refCount = refs != null ? refs.Count : 0;
        this.mapData.enemyData.CacheRoundPlayerInitUnitSnapshot(combatPower, refCount);
    }
    public override void OnStopArrange()
    {
        this.StopMergePlanning();
        base.OnStopArrange();

        // EnemyMgr.Instance.OnChangeLevelStep();

        // foreach (var item in this.roles.Values)
        // {
        //     item.OnEndFight();
        // }
    }

    public override void OnStartAttack()
    {
        this.StopMergePlanning();
        base.OnStartAttack();
        // foreach (var item in this.roles)
        // {
        //     item.OnStartFight();
        // }
    }
    public override void OnStopAttack()
    {
        base.OnStopAttack();
        // EnemyMgr.Instance.OnChangeLevelStep();
        // this.OnRemoveRoles();

        // foreach (var item in this.roles)
        // {
        //     item.OnStopFight();
        // }
    }
    // public override void OnLevelStepEnd()
    // {
    //     base.OnLevelStepEnd();

    // }
    public override void OnStartFight()
    {
        this.StopMergePlanning();
        this.mergeHintShown = false;
        base.OnStartFight();

        // this.InitWayPointss();
        // this.OnStartBrush();
        // this.mapData.campA.Show();

    }

    public override void OnEndFight()
    {
        this.StopMergePlanning();
        base.OnEndFight();
        // StopAllCoroutines();

    }
}
