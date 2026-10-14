using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RoundSkill：回合选择技能（在每轮 OnStartArrange 时触发）。
/// - 配置表使用 RoundSkillRef（tb_round_skill_ref）
/// - 招募通过 RoundSummonSolider 技能落地（skillRef.para1=unitRefId, para2=count）
/// </summary>
public class RoundSkillMgr
{
    // 敌方 AI 选择延迟（毫秒）：使用 Global 表配置（tb_global_ref.json）
    private const int GLOBAL_AI_PICK_DELAY_MS = 1000011;
    // 本局战斗 RoundSkill 刷新次数（默认 3）：使用 Global 表配置（tb_global_ref.json）
    private const int GLOBAL_ROUND_SKILL_REFRESH_TIMES = 1000036;
    // 与 Monster 布阵一致的 AI 评分参数（tb_global_ref）
    private const int GLOBAL_AI_WEIGHT_COUNTER = 1000038;      // 克制权重（千分比）
    private const int GLOBAL_AI_TIE_JITTER = 1000043;          // 同分随机抖动（千分比）
    private const int GLOBAL_AI_HERO_VALUE_MULTIPLIER = 1000044; // 英雄单位价值倍率（千分比，3000=3x）
    private const int GLOBAL_AI_HP_JITTER_K = 1000045;         // 额外扰动系数（千分比）
    private const int GLOBAL_AI_HP_JITTER_MAX = 1000046;       // 额外扰动上限（千分比）
    // 第一回合选择界面延迟显示（秒）
    private const float FIRST_ROUND_UI_DELAY_SECONDS = 1f;

    private readonly HashSet<int> doneRounds = new HashSet<int>();
    private RoundSkillSession session;

    public MapData data;

    // 第一回合“延迟打开 RoundRecruit UI”的定时任务回调（必须可移除，避免跨战斗残留）。
    private TimeTaskDelegate firstRoundOpenUITask;

    // 本局战斗剩余刷新次数：成功观看激励视频（或使用免广告券）后才消耗
    private int refreshRemain;
    public int RefreshRemain => refreshRemain;

    private void CancelFirstRoundOpenUITask()
    {
        if (firstRoundOpenUITask == null) return;
        TimeManager.Instance.RemoveLoop(firstRoundOpenUITask);
        firstRoundOpenUITask = null;
    }

    public void Reset()
    {
        CancelFirstRoundOpenUITask();
        doneRounds.Clear();
        RoundSkillContext.Current = null;
        session = null;

        // 每局战斗重置刷新次数
        try
        {
            refreshRemain = PlayerMgr.Instance != null ? PlayerMgr.Instance.GetGlobalVal(GLOBAL_ROUND_SKILL_REFRESH_TIMES) : 3;
        }
        catch
        {
            refreshRemain = 3;
        }
    }

    private RoundSkillRef GetRefForRound(int round)
    {
        Dictionary<int, RoundSkillRef> refs = null;
        try { refs = RefMgr.Instance.GetRoundSkillRefs(); } catch { refs = null; }
        if (refs == null) return null;

        foreach (var kv in refs)
        {
            if (kv.Value != null && kv.Value.round == round)
            {
                return kv.Value;
            }
        }
        return null;
    }


    /// <summary>
    /// 新手关卡特殊处理：不出现任何选择界面（并且不触发 RoundSkill 逻辑）。
    /// 判定规则（兜底）：
    /// - 引导中（GuideMgr.data.isGuide=true 且未跳过引导）；
    /// </summary>
    private static bool IsNewbieFight(MapData mapData)
    {
        try
        {
            if (GuideMgr.Instance != null && GuideMgr.Instance.data != null && GuideMgr.Instance.data.isGuide)
            {
                // 若 GM 选择跳过引导，则不视为新手段
                if (GMMgr.Instance == null || GMMgr.Instance.data == null || !GMMgr.Instance.data.isSkipGuide)
                {
                    return true;
                }
            }
        }
        catch { }

        return false;
    }

    public bool TryStartForRound(SoliderCenter soliderCenter)
    {
        // 新回合开始前先取消上一次可能残留的“延迟弹窗”
        CancelFirstRoundOpenUITask();

        MapData mapData = this.data;
        if (soliderCenter == null || mapData == null || mapData.enemyData == null) return false;

        // EnemyData.choiceNums：每次 OnStartArrange() 会 +1，所以这里就是“第几轮”
        int round = mapData.enemyData.choiceNums;
        if (round <= 0) return false;

        // 新手关卡：绝不能出现三选一。不要只依赖 GuideMgr 的当前状态：
        // 引导步骤在本局进行过程中可能已经推进，导致 data.isGuide 变为 false，
        // 但本局实际仍是用 GuideSoliderCenter 创建的教学局。
        if (soliderCenter is GuideSoliderCenter || IsNewbieFight(mapData))
        {
            Debug.Log($"[RoundSkill] Skip recruit for tutorial battle. round={round}");
            doneRounds.Add(round);
            return false;
        }

        if (doneRounds.Contains(round)) return false;

        RoundSkillRef rr = GetRefForRound(round);
        if (rr == null)
        {
            return false;
        }

        bool enableUnitChoice = true;
        int unitOptionNum = Mathf.Max(1, rr.maxNum);
        int unitPickNumCfg = Mathf.Max(1, rr.chooseNum);

        List<RoundSkillOption> optionsA = new List<RoundSkillOption>();
        List<RoundSkillOption> optionsB = new List<RoundSkillOption>();
        if (enableUnitChoice && rr != null)
        {
            // 玩家侧：必须从“已解锁池”里抽
            optionsA = BuildSkillOptions(rr, mapData.enemyData.playerDataA, requireUnlockedPool: true, optionNumOverride: unitOptionNum);
            // 敌方侧：如果对手没有构建解锁池数据，则不要把所有召唤技能直接过滤掉（否则 AI 永远选不出英雄）
            bool enemyHasUnlockPool = mapData.enemyData.playerDataB != null
                && mapData.enemyData.playerDataB.typeAndLvDic != null
                && mapData.enemyData.playerDataB.typeAndLvDic.Count > 0;
            optionsB = BuildSkillOptions(rr, mapData.enemyData.playerDataB, requireUnlockedPool: enemyHasUnlockPool, optionNumOverride: unitOptionNum);
        }

        int pickNumA = optionsA.Count > 0 ? Mathf.Clamp(unitPickNumCfg, 1, optionsA.Count) : 0;
        int pickNumB = optionsB.Count > 0 ? Mathf.Clamp(unitPickNumCfg, 1, optionsB.Count) : 0;

        bool needPlayerUnitChoice = optionsA.Count > 0 && pickNumA > 0;

        if (!needPlayerUnitChoice)
        {
            if (pickNumB > 0 && rr != null)
            {
                StartEnemyPickWithDelay(mapData, rr, optionsB, pickNumB);
            }
            doneRounds.Add(round);
            return false;
        }

        session = new RoundSkillSession
        {
            round = round,
            soliderCenter = soliderCenter,
            mapData = mapData,
            roundSkillRef = rr,
            enemyPending = (pickNumB > 0),
            enemyDone = (pickNumB <= 0),
            playerUnitDone = !needPlayerUnitChoice,
            playerUnitOptions = optionsA,
            playerUnitOptionNum = Mathf.Max(1, unitOptionNum),
            playerUnitPickNum = pickNumA,
            currentPlayerStage = ERoundChoicePanelStage.None,
            firstPanelOpened = false,
        };

        if (pickNumB > 0 && rr != null)
        {
            StartEnemyPickWithDelay(mapData, rr, optionsB, pickNumB);
        }

        // 不暂停战斗：选择界面与布阵/倒计时并行。
        this.OpenPlayerChoicePanel(allowFirstRoundDelay: true);
        return true;
    }

    private void OpenPlayerChoicePanel(bool allowFirstRoundDelay)
    {
        if (session == null)
        {
            return;
        }

        List<RoundSkillOption> options = session.playerUnitOptions;
        int optionNum = session.playerUnitOptionNum;
        int pickNum = session.playerUnitPickNum;
        if (options == null || options.Count == 0 || pickNum <= 0)
        {
            session.playerUnitDone = true;
            TryFinishSession();
            return;
        }

        session.currentPlayerStage = ERoundChoicePanelStage.Unit;
        RoundSkillSession owner = session;
        RoundSkillContext ctx = new RoundSkillContext
        {
            round = session.round,
            title = $"第{session.round}轮",
            ruleDesc = "",
            optionNum = Mathf.Max(1, optionNum),
            pickNum = Mathf.Clamp(pickNum, 1, options.Count),
            timeoutSeconds = GetArrangeAutoPickSeconds(),
            options = options,
            allowRefresh = true,
            onConfirm = (picked) =>
            {
                if (ReferenceEquals(session, owner)) this.OnPlayerChoiceConfirmed(picked);
            }
        };
        session.context = ctx;
        RoundSkillContext.Current = ctx;

        bool useDelay = allowFirstRoundDelay && session.round == 1 && !session.firstPanelOpened;
        session.firstPanelOpened = true;
        if (useDelay)
        {
            firstRoundOpenUITask = this.OpenRoundRecruitIfStillValid;
            TimeManager.Instance.OnceUnscaled(FIRST_ROUND_UI_DELAY_SECONDS, firstRoundOpenUITask);
        }
        else
        {
            PanelOpen.RoundRecruitAsync();
        }
    }

    private void OnPlayerChoiceConfirmed(List<RoundSkillOption> picked)
    {
        if (session == null || session.playerUnitDone)
        {
            return;
        }

        ApplyPickedSkills(session.mapData, picked, ERoleCamp.A);
        session.playerUnitDone = true;
        PanelMgr.Instance.HidePanel(PanelId.RoundRecruit);

        TryFinishSession();
    }

    private void OpenRoundRecruitIfStillValid()
    {
        // 执行一次后清空引用，避免后续误 RemoveLoop 影响其他任务
        firstRoundOpenUITask = null;

        // 兜底：如果在延迟期间已结束/关闭，则不要再打开
        if (RoundSkillContext.Current == null) return;
        if (session == null) return;
        if (session.playerUnitDone) return;
        PanelOpen.RoundRecruitAsync();
    }

    /// <summary>
    /// RoundSkill 自动选择触发时间（秒）：
    /// - 以“准备阶段时长”（global:1000001，毫秒）为准
    /// - 需求：回合结束前 3 秒自动选择
    /// </summary>
    private static float GetArrangeAutoPickSeconds()
    {
        float arrangeSec = 0f;
        try
        {
            arrangeSec = PlayerMgr.Instance.GetGlobalVal(1000001) / 1000f;
        }
        catch
        {
            arrangeSec = 0f;
        }

        // 在回合结束前 3 秒触发
        float t = arrangeSec - 3f;
        // 若准备时间很短，至少给 0.1 秒避免立即触发造成“闪一下就选完”
        if (t <= 0f) t = 0.1f;
        return t;
    }

    /// <summary>
    /// 玩家侧请求“刷新候选项”（仅在 RoundSkill UI 阻塞阶段允许）。
    /// 说明：广告成功后才调用本方法；本方法会消耗一次刷新次数。
    /// </summary>
    public bool TryConsumeRefreshAndRebuildPlayerOptions(out List<RoundSkillOption> newOptions, out string resultMsg)
    {
        return TryConsumeRefreshAndRebuildPlayerOptions(RoundSkillContext.Current, out newOptions, out resultMsg);
    }

    public bool TryConsumeRefreshAndRebuildPlayerOptions(RoundSkillContext owner, out List<RoundSkillOption> newOptions, out string resultMsg)
    {
        newOptions = null;
        resultMsg = "";

        if (refreshRemain <= 0)
        {
            resultMsg = "刷新次数不足";
            return false;
        }

        if (session == null || session.playerUnitDone || session.currentPlayerStage != ERoundChoicePanelStage.Unit ||
            owner == null || !ReferenceEquals(owner, session.context) || !ReferenceEquals(owner, RoundSkillContext.Current))
        {
            resultMsg = "当前无法刷新";
            return false;
        }

        RoundSkillRef rr = session.roundSkillRef != null ? session.roundSkillRef : GetRefForRound(session.round);
        if (rr == null || session.mapData == null || session.mapData.enemyData == null)
        {
            resultMsg = "刷新失败";
            return false;
        }

        List<RoundSkillOption> opts = BuildSkillOptions(rr, session.mapData.enemyData.playerDataA, requireUnlockedPool: true, optionNumOverride: session.playerUnitOptionNum);
        if (opts == null || opts.Count <= 0)
        {
            resultMsg = "刷新失败";
            return false;
        }

        refreshRemain = Mathf.Max(0, refreshRemain - 1);

        session.playerUnitOptions = opts;
        if (session.playerUnitPickNum > opts.Count)
        {
            session.playerUnitPickNum = opts.Count;
        }

        // 替换当前上下文 options：确保后续确认用的是新列表
        if (RoundSkillContext.Current != null)
        {
            RoundSkillContext.Current.options = opts;
            RoundSkillContext.Current.pickNum = Mathf.Clamp(session.playerUnitPickNum, 1, opts.Count);
        }

        newOptions = opts;
        resultMsg = "刷新成功";
        return true;
    }

    private List<RoundSkillOption> BuildSkillOptions(RoundSkillRef rr, FightPlayerData playerData, bool requireUnlockedPool, int optionNumOverride = -1)
    {
        int optionNum = optionNumOverride > 0 ? optionNumOverride : Mathf.Max(1, rr.maxNum);

        // 允许的 soliderType：来自玩家已解锁池（typeAndLvDic）
        HashSet<int> unlockedTypes = new HashSet<int>();
        if (playerData != null && playerData.typeAndLvDic != null)
        {
            foreach (var kv in playerData.typeAndLvDic)
            {
                unlockedTypes.Add(kv.Key);
            }
        }

        // 1) 读取配置：3 个 teamId + 3 个权重（允许重复 teamId，权重叠加）
        Dictionary<int, int> teamWeights = new Dictionary<int, int>(4);
        AccTeamWeight(teamWeights, rr.teamId1, rr.teamW1);
        AccTeamWeight(teamWeights, rr.teamId2, rr.teamW2);
        AccTeamWeight(teamWeights, rr.teamId3, rr.teamW3);
        if (teamWeights.Count == 0)
        {
            return new List<RoundSkillOption>(0);
        }

        // 2) 从 Skill 表按 teamId 收集候选技能（分池）
        Dictionary<int, SkillRef> allSkills = RefMgr.Instance.GetSkillRefs();
        Dictionary<int, List<SkillRef>> teamToBag = new Dictionary<int, List<SkillRef>>(teamWeights.Count);
        foreach (var s in allSkills.Values)
        {
            if (s == null) continue;
            if (!teamWeights.ContainsKey(s.teamId)) continue;

            // RoundSummonSolider：要求召唤的兵种必须“已解锁”（玩家侧强制；敌方侧若没有解锁池数据则放开）
            if (s.type == (int)ESkillType.RoundSummonSolider)
            {
                if (requireUnlockedPool && unlockedTypes.Count == 0) continue;

                int unitRefId = s.para1;
                SoliderRef soliderRef = null;
                try { soliderRef = SoliderMgr.Instance.GetSoliderRef(unitRefId); } catch { soliderRef = null; }
                if (soliderRef == null) continue;
                if (soliderRef.soliderType >= 2000) continue; // 怪物不允许
                if (requireUnlockedPool && !unlockedTypes.Contains(soliderRef.soliderType)) continue;
            }

            if (!teamToBag.TryGetValue(s.teamId, out var bag))
            {
                bag = new List<SkillRef>(32);
                teamToBag[s.teamId] = bag;
            }
            bag.Add(s);
        }

        List<RoundSkillOption> options = new List<RoundSkillOption>(optionNum);
        if (teamToBag.Count == 0) return options;

        // 3) 带权混池抽取（不重复）：每次先按 team 权重挑一个池，再从池内随机取一个 skill
        int actualNum = optionNum;
        for (int i = 0; i < actualNum; i++)
        {
            int pickTeamId = PickTeamIdWeighted(teamToBag, teamWeights);
            if (!teamToBag.TryGetValue(pickTeamId, out var bag) || bag == null || bag.Count == 0)
            {
                break;
            }

            int idx = UnityEngine.Random.Range(0, bag.Count);
            SkillRef pick = bag[idx];
            bag.RemoveAt(idx);
            if (pick == null) { i--; continue; }

            int previewUnitRefId = 0;
            if (pick.type == (int)ESkillType.RoundSummonSolider)
            {
                previewUnitRefId = pick.para1;
            }

            options.Add(new RoundSkillOption
            {
                optionType = ERoundChoiceOptionType.Skill,
                skillRef = pick,
                displayName = pick.chineseName,
                des = pick.des,
                rarity = pick.rarity,
                previewUnitRefId = previewUnitRefId
            });

            // 所有池都空了就提前结束
            if (!HasAnyCandidate(teamToBag)) break;
        }

        return options;
    }

    private static void AccTeamWeight(Dictionary<int, int> teamWeights, int teamId, int w)
    {
        if (teamWeights == null) return;
        // 约定：teamId=0 视为“空池”，直接忽略
        if (teamId <= 0) return;
        if (w <= 0) return;
        if (teamWeights.ContainsKey(teamId)) teamWeights[teamId] += w;
        else teamWeights[teamId] = w;
    }

    private static bool HasAnyCandidate(Dictionary<int, List<SkillRef>> teamToBag)
    {
        if (teamToBag == null) return false;
        foreach (var kv in teamToBag)
        {
            if (kv.Value != null && kv.Value.Count > 0) return true;
        }
        return false;
    }

    private static int PickTeamIdWeighted(Dictionary<int, List<SkillRef>> teamToBag, Dictionary<int, int> teamWeights)
    {
        // 只在“仍有候选”的 team 中按权重抽
        int total = 0;
        foreach (var kv in teamWeights)
        {
            int teamId = kv.Key;
            int w = kv.Value;
            if (w <= 0) continue;
            if (!teamToBag.TryGetValue(teamId, out var bag) || bag == null || bag.Count == 0) continue;
            total += w;
        }

        // 若所有权重不可用（例如池空），退化为随机挑一个非空池
        if (total <= 0)
        {
            foreach (var kv in teamToBag)
            {
                if (kv.Value != null && kv.Value.Count > 0) return kv.Key;
            }
            return 0;
        }

        int roll = UnityEngine.Random.Range(0, total);
        int acc = 0;
        foreach (var kv in teamWeights)
        {
            int teamId = kv.Key;
            int w = kv.Value;
            if (w <= 0) continue;
            if (!teamToBag.TryGetValue(teamId, out var bag) || bag == null || bag.Count == 0) continue;
            acc += w;
            if (roll < acc) return teamId;
        }

        // 兜底：返回任意非空池
        foreach (var kv in teamToBag)
        {
            if (kv.Value != null && kv.Value.Count > 0) return kv.Key;
        }
        return 0;
    }

    private void ApplyPickedSkills(MapData mapData, List<RoundSkillOption> picked, ERoleCamp camp)
    {
        if (mapData == null || mapData.enemyData == null || picked == null) return;

        // 召唤起跳点统一改为我方基地（用户决策：不再从选择界面卡牌位置起飞，
        // 避免观感上“小兵跟着选择界面下滑”）。
        BaseHome homeA = mapData.homeA;
        bool homeAnim = camp == ERoleCamp.A && homeA != null;
        Vector3 homePos = homeAnim ? homeA.transform.position : Vector3.zero;

        foreach (var opt in picked)
        {
            if (opt == null || opt.skillRef == null) continue;
            // 仅 RoundSkill（玩家侧）需要“从基地出兵”的表现；敌方无 UI，不播放
            RoundSkillExecutor.TryApply(mapData, opt.skillRef, camp, homePos, homeAnim);
        }
    }

    private void StartEnemyPickWithDelay(MapData mapData, RoundSkillRef rr, List<RoundSkillOption> optionsB, int pickNumB)
    {
        if (mapData == null || mapData.enemyData == null) return;
        if (optionsB == null || optionsB.Count == 0) return;
        if (pickNumB <= 0) return;

        // 重要：敌方（camp B）的阵容重建发生在本轮 OnStartArrange 中，
        // 如果这里再做“延迟选择”，选择结果会错过本轮重建窗口，表现为“敌人这一轮没自动选”。
        // 因此敌方选择改为立即执行（敌方无 UI，不需要模拟思考延迟）。
        List<RoundSkillOption> pickedB = PickBestByValueLikeMonsterAI(mapData, optionsB, pickNumB, ERoleCamp.B);
        ApplyPickedSkills(mapData, pickedB, ERoleCamp.B);
        if (session != null)
        {
            session.enemyDone = true;
        }
        TryFinishSession();
    }

    /// <summary>
    /// 敌方三选一（可多选）改为评分驱动：
    /// 每次从剩余候选中选择“当前估值最高”的选项，直到选满 need。
    /// </summary>
    private List<RoundSkillOption> PickBestByValueLikeMonsterAI(MapData mapData, List<RoundSkillOption> options, int need, ERoleCamp camp)
    {
        List<RoundSkillOption> picked = new List<RoundSkillOption>(need);
        if (options == null || options.Count == 0 || need <= 0) return picked;

        List<RoundSkillOption> candidates = new List<RoundSkillOption>(options);
        int n = Mathf.Min(need, candidates.Count);
        for (int i = 0; i < n; i++)
        {
            int bestIdx = -1;
            float bestScore = float.MinValue;
            for (int j = 0; j < candidates.Count; j++)
            {
                RoundSkillOption opt = candidates[j];
                float score = EvaluateRoundSkillOptionScore(mapData, opt, camp);
                if (bestIdx < 0 || score > bestScore)
                {
                    bestIdx = j;
                    bestScore = score;
                }
            }
            if (bestIdx < 0) break;
            picked.Add(candidates[bestIdx]);
            candidates.RemoveAt(bestIdx);
        }
        return picked;
    }

    private float EvaluateRoundSkillOptionScore(MapData mapData, RoundSkillOption option, ERoleCamp camp)
    {
        if (option == null || option.skillRef == null) return float.MinValue * 0.5f;

        SkillRef skillRef = option.skillRef;
        if (skillRef.type != (int)ESkillType.RoundSummonSolider)
        {
            // 当前敌方 RoundSkill 主要是召唤技能；非召唤技能先给中性分，
            // 仍保留微扰动，避免完全固定。
            return GetTieJitter(1f, mapData);
        }

        SoliderRef soliderRef = null;
        try { soliderRef = SoliderMgr.Instance.GetSoliderRef(skillRef.para1); } catch { soliderRef = null; }
        if (soliderRef == null) return float.MinValue * 0.5f;

        int count = Mathf.Max(0, skillRef.para2);
        if (count <= 0) return float.MinValue * 0.5f;
        if (count > 60) count = 60;

        float weightCounter = GetGlobalPermilleOrDefault(GLOBAL_AI_WEIGHT_COUNTER, 200);
        float heroValueMultiplier = GetGlobalPermilleOrDefault(GLOBAL_AI_HERO_VALUE_MULTIPLIER, 3000);
        if (!soliderRef.isHero) heroValueMultiplier = 1f;
        float advantage = GetAdvantageAgainstEnemy(mapData, soliderRef.soliderType);
        // 严格口径：决策分单位价值只看 unit.combatPower，不回退 coinNum。
        float vReal = Mathf.Max(0f, soliderRef.combatPower) * count * Mathf.Max(0f, heroValueMultiplier);
        float vCore = vReal * (1f + weightCounter * advantage);
        float jitter = GetTieJitter(Mathf.Max(1f, vCore), mapData);

        // 三选一阶段只决定“选什么兵”，不考虑站位；站位由后续布阵阶段统一处理。
        return vCore + jitter;
    }

    private float GetAdvantageAgainstEnemy(MapData mapData, int atkType)
    {
        if (mapData == null || mapData.fightBgData == null || atkType == 0) return 0f;

        List<FightBgItemData> enemies = mapData.fightBgData.itemDatasA;
        if (enemies == null || enemies.Count == 0) return 0f;

        float sum = 0f;
        int cnt = 0;
        foreach (var cell in enemies)
        {
            if (cell == null || cell.roleDatas == null) continue;
            foreach (var data in cell.roleDatas)
            {
                if (data == null) continue;
                int defType = data.relationType;
                if (defType == 0 && data.Ref != null) defType = data.Ref.soliderType;
                if (defType == 0) continue;

                float rel = 0f;
                try { rel = SoliderMgr.Instance.GetRelationValue(atkType, defType); } catch { rel = 0f; }
                sum += rel;
                cnt++;
            }
        }
        if (cnt <= 0) return 0f;
        return Mathf.Clamp(sum / cnt, -1f, 1f);
    }

    private int GetGlobalIntOrDefault(int id, int defaultVal)
    {
        int val = defaultVal;
        try
        {
            if (PlayerMgr.Instance != null) val = PlayerMgr.Instance.GetGlobalVal(id);
        }
        catch
        {
            val = defaultVal;
        }
        return val;
    }

    private float GetGlobalPermilleOrDefault(int id, int defaultPermille)
    {
        return GetGlobalIntOrDefault(id, defaultPermille) / 1000f;
    }

    private int GetLevelAiTieJitterAddPermille(MapData mapData)
    {
        if (mapData == null || mapData.enemyData == null || mapData.enemyData.levelRef == null)
        {
            return 0;
        }
        return mapData.enemyData.levelRef.aiTieJitterPermilleAdd;
    }

    private int GetHpBasedExtraJitterPermille(MapData mapData)
    {
        int kPermille = GetGlobalIntOrDefault(GLOBAL_AI_HP_JITTER_K, 0);
        int maxPermille = GetGlobalIntOrDefault(GLOBAL_AI_HP_JITTER_MAX, 0);
        if (kPermille <= 0 || maxPermille <= 0) return 0;

        float hpPct = GetPlayerHomeHpPct(mapData);
        float extra = kPermille * (1f - hpPct);
        if (extra <= 0f) return 0;
        if (extra > maxPermille) extra = maxPermille;
        return Mathf.RoundToInt(extra);
    }

    private float GetPlayerHomeHpPct(MapData mapData)
    {
        if (mapData == null || mapData.homeA == null || mapData.homeA.LifeData == null)
        {
            return 1f;
        }

        float maxHp = mapData.homeA.LifeData.maxHP;
        if (maxHp <= 0f) return 1f;
        return Mathf.Clamp01(mapData.homeA.LifeData.currHP / maxHp);
    }

    private float GetTieJitter(float scale, MapData mapData)
    {
        int jitterPermille = GetGlobalIntOrDefault(GLOBAL_AI_TIE_JITTER, 5);
        jitterPermille += GetLevelAiTieJitterAddPermille(mapData);
        jitterPermille += GetHpBasedExtraJitterPermille(mapData);
        if (jitterPermille < 0) jitterPermille = 0;
        if (jitterPermille <= 0) return 0f;
        float amp = jitterPermille / 1000f;
        return UnityEngine.Random.Range(0f, amp) * Mathf.Max(1f, scale);
    }

    private void TryFinishSession()
    {
        if (session == null) return;
        if (!session.playerUnitDone) return;
        if (!session.enemyDone) return;

        // 会话结束：取消可能还没触发的“延迟弹窗”，避免晚到
        CancelFirstRoundOpenUITask();
        doneRounds.Add(session.round);
        session = null;
        RoundSkillContext.Current = null;
    }
}

internal class RoundSkillSession
{
    public RoundSkillContext context;
    public int round;
    public SoliderCenter soliderCenter;
    public MapData mapData;
    public RoundSkillRef roundSkillRef;
    public bool enemyPending;
    public bool enemyDone;
    public bool playerUnitDone;

    public List<RoundSkillOption> playerUnitOptions;
    public int playerUnitOptionNum;
    public int playerUnitPickNum;

    public ERoundChoicePanelStage currentPlayerStage;
    public bool firstPanelOpened;
}

internal enum ERoundChoicePanelStage
{
    None = 0,
    Unit = 1,
}

// RecruitOption / RoundRecruitContext 已迁移为 RoundSkillOption / RoundSkillContext（见 RoundSkillVO.cs）

