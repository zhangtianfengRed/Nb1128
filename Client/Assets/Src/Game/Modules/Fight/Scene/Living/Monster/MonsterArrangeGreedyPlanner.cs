using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌方布阵贪心规划器：
/// 目标是在“有兵格”与“卡牌格”之间做收益最大化匹配（每个格子只使用一次）。
/// </summary>
public class MonsterArrangeGreedyPlanner
{
    private const int GLOBAL_AI_HP_JITTER_K = 1000045;      // 额外扰动系数（千分比）
    private const int GLOBAL_AI_HP_JITTER_MAX = 1000046;    // 额外扰动上限（千分比）

    private readonly MapData mapData;
    private readonly MonsterArrangeConfig config;
    private readonly ERoleCamp selfCamp;
    private readonly Dictionary<int, float> advantageCache = new Dictionary<int, float>();
    private readonly Dictionary<int, int> enemyTypeCounts = new Dictionary<int, int>();
    private readonly int enemyTotalCount;
    private readonly int minRow;
    private readonly int maxRow;

    public MonsterArrangeGreedyPlanner(MapData mapData, MonsterArrangeConfig config, ERoleCamp selfCamp = ERoleCamp.B)
    {
        this.mapData = mapData;
        this.config = config ?? new MonsterArrangeConfig();
        this.selfCamp = selfCamp;

        this.enemyTotalCount = this.BuildEnemySnapshot();
        this.CalcRowRange(out this.minRow, out this.maxRow);
    }

    public List<MonsterArrangeMove> BuildPlan(List<FightBgItemData> roleCells, List<FightBgItemData> cardCells)
    {
        List<MonsterArrangeMove> result = new List<MonsterArrangeMove>(16);
        if (roleCells == null || cardCells == null || roleCells.Count == 0 || cardCells.Count == 0)
        {
            return result;
        }

        List<FightBgItemData> availableRoles = new List<FightBgItemData>(roleCells.Count);
        List<FightBgItemData> availableBuffTargets = new List<FightBgItemData>(cardCells.Count);
        List<FightBgItemData> availableFormationTargets = new List<FightBgItemData>(cardCells.Count);
        for (int i = 0; i < roleCells.Count; i++)
        {
            FightBgItemData cell = roleCells[i];
            if (cell == null) continue;
            if (!cell.IsEmpty()) continue;
            if (cell.soliderRef == null && (cell.roleDatas == null || cell.roleDatas.Count == 0)) continue;
            availableRoles.Add(cell);
        }
        for (int i = 0; i < cardCells.Count; i++)
        {
            FightBgItemData cell = cardCells[i];
            if (cell == null) continue;
            if (cell.HasCard()) availableBuffTargets.Add(cell);
            else availableFormationTargets.Add(cell);
        }

        // 第一步：只对 buff 格子做决策（不考虑前后排站位项）。
        while (availableRoles.Count > 0 && availableBuffTargets.Count > 0)
        {
            MonsterArrangeMove best = this.PickBestMove(availableRoles, availableBuffTargets, EArrangeDecisionPhase.BuffOnly);
            if (best == null || best.sourceCell == null || best.targetCell == null)
            {
                break;
            }
            result.Add(best);
            availableRoles.Remove(best.sourceCell);
            availableBuffTargets.Remove(best.targetCell);
        }

        // 第二步：在没有 buff 格子参与后，对剩余未拖动单位只做站位决策。
        while (availableRoles.Count > 0 && availableFormationTargets.Count > 0)
        {
            MonsterArrangeMove best = this.PickBestMove(availableRoles, availableFormationTargets, EArrangeDecisionPhase.FormationOnly);
            if (best == null || best.sourceCell == null || best.targetCell == null)
            {
                break;
            }
            result.Add(best);
            availableRoles.Remove(best.sourceCell);
            availableFormationTargets.Remove(best.targetCell);
        }

        return result;
    }

    private MonsterArrangeMove PickBestMove(List<FightBgItemData> roles, List<FightBgItemData> targets, EArrangeDecisionPhase phase)
    {
        MonsterArrangeMove best = null;
        float bestScore = float.MinValue;

        for (int i = 0; i < roles.Count; i++)
        {
            FightBgItemData source = roles[i];
            if (source == null) continue;
            for (int j = 0; j < targets.Count; j++)
            {
                FightBgItemData target = targets[j];
                if (target == null) continue;

                MonsterArrangeMove move = this.EvaluateMove(source, target, phase);
                if (move == null) continue;

                if (best == null || move.score > bestScore)
                {
                    best = move;
                    bestScore = move.score;
                }
            }
        }

        return best;
    }

    private MonsterArrangeMove EvaluateMove(FightBgItemData source, FightBgItemData target, EArrangeDecisionPhase phase)
    {
        if (source == null || target == null) return null;
        if (!source.IsEmpty()) return null;
        if (target.IsEmpty()) return null;

        SoliderRef soliderRef = source.soliderRef;
        if (soliderRef == null && source.roleDatas != null && source.roleDatas.Count > 0)
        {
            soliderRef = source.roleDatas[0].Ref;
        }
        if (soliderRef == null) return null;

        int currCount = source.roleDatas != null ? source.roleDatas.Count : 0;
        if (currCount <= 0) return null;

        float unitValueMultiplier = this.GetUnitValueMultiplier(soliderRef);
        float vReal = this.GetUnitDecisionValue(soliderRef) * currCount * unitValueMultiplier;
        float advantage = this.GetAdvantage(soliderRef.soliderType);
        float vCore = vReal * (1f + this.config.weightCounter * advantage);

        float jitterDelta = this.GetTieJitter(vCore);
        int virtualSplitCount = 0;
        float score = 0f;
        if (phase == EArrangeDecisionPhase.BuffOnly)
        {
            float buffDelta = this.GetBuffDelta(target, soliderRef, currCount, vReal, vCore, unitValueMultiplier, out virtualSplitCount);
            score = buffDelta + jitterDelta;
        }
        else
        {
            float targetFormDelta = this.GetFormationDelta(target, soliderRef, vCore);
            float sourceFormDelta = this.GetFormationDelta(source, soliderRef, vCore);
            score = targetFormDelta - sourceFormDelta + jitterDelta;
        }

        MonsterArrangeMove move = new MonsterArrangeMove();
        move.sourceCell = source;
        move.targetCell = target;
        move.virtualSplitCount = virtualSplitCount;
        move.score = score;
        return move;
    }

    private float GetBuffDelta(FightBgItemData target, SoliderRef soliderRef, int currCount, float vReal, float vCore, float unitValueMultiplier, out int virtualSplitCount)
    {
        virtualSplitCount = 0;
        if (target == null || target.cardRef == null || currCount <= 0) return 0f;

        SkillRef skillRef = null;
        try { skillRef = SkillMgr.Instance.GetRef(target.cardRef.skillID); } catch { skillRef = null; }
        if (skillRef == null) return 0f;

        ESkillType skillType = (ESkillType)skillRef.type;
        int maxNum = Mathf.Max(1, soliderRef.maxNum);

        if (skillType == ESkillType.SoliderNumAdd)
        {
            int addNum = Mathf.CeilToInt(skillRef.para1 * Mathf.Max(0.01f, soliderRef.unitCastNum));
            int afterCount = currCount + Mathf.Max(0, addNum);
            virtualSplitCount = Mathf.Max(0, afterCount - maxNum);
            return vCore * ((afterCount / (float)currCount) - 1f);
        }
        if (skillType == ESkillType.SoliderNumMultiple)
        {
            float multiple = Mathf.Max(0f, skillRef.para1 / 1000f * Mathf.Max(0.01f, soliderRef.unitCastNum));
            int addNum = Mathf.CeilToInt(currCount * multiple);
            int afterCount = currCount + Mathf.Max(0, addNum);
            virtualSplitCount = Mathf.Max(0, afterCount - maxNum);
            return vCore * ((afterCount / (float)currCount) - 1f);
        }
        if (skillType == ESkillType.SoliderMultiple || skillType == ESkillType.CampAura)
        {
            float buffPct = this.GetStatsBuffPct(skillRef);
            return vCore * (buffPct * this.config.weightStats);
        }
        if (skillType == ESkillType.NewRandomSolider)
        {
            return this.GetNewRandomSoliderDelta(target);
        }
        if (skillType == ESkillType.NewFixedSolider)
        {
            return this.GetNewFixedSoliderDelta(target, skillRef);
        }
        if (skillType == ESkillType.SoliderUpgrade)
        {
            // 升阶收益：按“升级前后战力差值 * 当前人数”折算，再乘克制后的核心倍率。
            SoliderRef nextRef = null;
            try { nextRef = SoliderMgr.Instance.GetNextSoliderRef(soliderRef); } catch { nextRef = null; }
            if (nextRef == null) return 0f; // 已满级，不加分

            int currCombatPower = Mathf.Max(0, soliderRef.combatPower);
            int nextCombatPower = Mathf.Max(0, nextRef.combatPower);
            int deltaCombatPowerPerUnit = nextCombatPower - currCombatPower;
            if (deltaCombatPowerPerUnit <= 0) return 0f;

            float coreMultiplier = 1f;
            if (vReal > 0f && vCore > 0f)
            {
                coreMultiplier = vCore / vReal;
            }

            float deltaReal = deltaCombatPowerPerUnit * currCount * unitValueMultiplier;
            return deltaReal * coreMultiplier;
        }

        return 0f;
    }

    private float GetNewRandomSoliderDelta(FightBgItemData target)
    {
        if (target == null) return 0f;

        // NewRandomSolider 在发卡阶段会把“将要生成的兵种”写入 target.soliderRef。
        SoliderRef summonRef = target.soliderRef;
        if (summonRef == null) return 0f;

        int summonCount = Mathf.Max(0, summonRef.unitNum);
        if (summonCount <= 0) return 0f;

        return this.GetUnitCoreValue(summonRef, summonCount);
    }

    private float GetNewFixedSoliderDelta(FightBgItemData target, SkillRef skillRef)
    {
        if (target == null || target.cardRef == null || skillRef == null) return 0f;

        int soliderType = target.cardRef.targetID;
        if (soliderType <= 0) return 0f;

        SoliderRef summonRef = this.ResolveFixedSummonRef(soliderType);
        if (summonRef == null) return 0f;

        int summonCount = Mathf.CeilToInt(skillRef.para1 * Mathf.Max(0.01f, summonRef.unitCastNum));
        if (summonCount <= 0) return 0f;

        return this.GetUnitCoreValue(summonRef, summonCount);
    }

    private float GetUnitValueMultiplier(SoliderRef soliderRef)
    {
        if (soliderRef == null) return 1f;
        if (!soliderRef.isHero) return 1f;
        return Mathf.Max(0f, this.config.heroValueMultiplier);
    }

    private float GetUnitDecisionValue(SoliderRef soliderRef)
    {
        if (soliderRef == null) return 0f;
        // 严格口径：决策分单位价值只看 unit.combatPower，不回退 coinNum。
        return Mathf.Max(0f, soliderRef.combatPower);
    }

    private float GetUnitCoreValue(SoliderRef soliderRef, int count)
    {
        if (soliderRef == null || count <= 0) return 0f;

        float vReal = this.GetUnitDecisionValue(soliderRef) * count * this.GetUnitValueMultiplier(soliderRef);
        if (vReal <= 0f) return 0f;

        float advantage = this.GetAdvantage(soliderRef.soliderType);
        return vReal * (1f + this.config.weightCounter * advantage);
    }

    private SoliderRef ResolveFixedSummonRef(int soliderType)
    {
        if (soliderType <= 0 || SoliderMgr.Instance == null) return null;

        int lv = this.GetCurrentCampSoliderLevel(soliderType);
        if (lv > 0)
        {
            SoliderRef byLv = null;
            try { byLv = SoliderMgr.Instance.GetSoliderRefByTypeLv(soliderType, lv); } catch { byLv = null; }
            if (byLv != null) return byLv;
        }

        // 兜底：若当前阵营未记录该兵种等级，取该兵种 quality=1 的最低等级。
        try
        {
            if (SoliderMgr.Instance.soliderRefsByTypeQualityLv == null) return null;
            if (!SoliderMgr.Instance.soliderRefsByTypeQualityLv.TryGetValue(soliderType, out var qMap) || qMap == null) return null;
            if (!qMap.TryGetValue(1, out var lvMap) || lvMap == null || lvMap.Count <= 0) return null;

            int minLv = int.MaxValue;
            SoliderRef result = null;
            foreach (var kv in lvMap)
            {
                if (kv.Value == null) continue;
                if (kv.Key < minLv)
                {
                    minLv = kv.Key;
                    result = kv.Value;
                }
            }
            return result;
        }
        catch
        {
            return null;
        }
    }

    private int GetCurrentCampSoliderLevel(int soliderType)
    {
        if (soliderType <= 0 || this.mapData == null || this.mapData.enemyData == null) return 0;

        FightPlayerData playerData = this.selfCamp == ERoleCamp.A
            ? this.mapData.enemyData.playerDataA
            : this.mapData.enemyData.playerDataB;
        if (playerData == null || playerData.typeAndLvDic == null) return 0;

        if (playerData.typeAndLvDic.TryGetValue(soliderType, out var lv))
        {
            return lv;
        }
        return 0;
    }

    private float GetStatsBuffPct(SkillRef skillRef)
    {
        if (skillRef == null) return 0f;

        float sum = 0f;
        int count = 0;
        this.AddPositiveRatio(skillRef.para1, ref sum, ref count);
        this.AddPositiveRatio(skillRef.para2, ref sum, ref count);
        this.AddPositiveRatio(skillRef.para3, ref sum, ref count);
        this.AddPositiveRatio(skillRef.para4, ref sum, ref count);
        this.AddPositiveRatio(skillRef.para5, ref sum, ref count);
        this.AddPositiveRatio(skillRef.para6, ref sum, ref count);
        if (count <= 0) return 0f;
        return sum / count;
    }

    private void AddPositiveRatio(int para, ref float sum, ref int count)
    {
        if (para <= 0) return;
        sum += para / 1000f;
        count++;
    }

    private float GetFormationDelta(FightBgItemData target, SoliderRef soliderRef, float vCore)
    {
        EFormationRow row = this.GetRowType(target);
        float meleeCoeff = 0f;
        if (row == EFormationRow.Front) meleeCoeff = this.config.formationFront;
        else if (row == EFormationRow.Middle) meleeCoeff = this.config.formationMiddle;
        else meleeCoeff = this.config.formationBack;

        bool isRemote = (EAttackType)soliderRef.type != EAttackType.Combat;
        float finalCoeff = isRemote ? -meleeCoeff : meleeCoeff;
        return vCore * finalCoeff;
    }

    private EFormationRow GetRowType(FightBgItemData cell)
    {
        if (cell == null) return EFormationRow.Middle;
        if (this.maxRow <= this.minRow) return EFormationRow.Middle;

        int y = cell.XY.y;
        float denom = Mathf.Max(1f, this.maxRow - this.minRow);
        float t;
        if (cell.camp == ERoleCamp.A)
        {
            // A 方前排靠近 B 方：默认 y 越大越前
            t = (this.maxRow - y) / denom;
        }
        else
        {
            // B 方前排靠近 A 方：默认 y 越小越前
            t = (y - this.minRow) / denom;
        }

        if (t < 0.3334f) return EFormationRow.Front;
        if (t < 0.6667f) return EFormationRow.Middle;
        return EFormationRow.Back;
    }

    private float GetAdvantage(int atkType)
    {
        if (atkType == 0 || this.enemyTotalCount <= 0) return 0f;

        if (this.advantageCache.TryGetValue(atkType, out var cached))
        {
            return cached;
        }

        float sum = 0f;
        foreach (var kv in this.enemyTypeCounts)
        {
            int defType = kv.Key;
            int count = kv.Value;
            float rel = 0f;
            try { rel = SoliderMgr.Instance.GetRelationValue(atkType, defType); } catch { rel = 0f; }
            sum += rel * count;
        }
        float adv = Mathf.Clamp(sum / this.enemyTotalCount, -1f, 1f);
        this.advantageCache[atkType] = adv;
        return adv;
    }

    private int BuildEnemySnapshot()
    {
        this.enemyTypeCounts.Clear();
        int total = 0;

        if (this.mapData == null || this.mapData.fightBgData == null)
        {
            return 0;
        }

        List<FightBgItemData> cells = this.selfCamp == ERoleCamp.A ? this.mapData.fightBgData.itemDatasB : this.mapData.fightBgData.itemDatasA;
        if (cells == null) return 0;
        for (int i = 0; i < cells.Count; i++)
        {
            FightBgItemData cell = cells[i];
            if (cell == null || cell.roleDatas == null) continue;

            for (int j = 0; j < cell.roleDatas.Count; j++)
            {
                SoliderData data = cell.roleDatas[j];
                if (data == null) continue;

                int t = data.relationType;
                if (t == 0 && data.Ref != null) t = data.Ref.soliderType;
                if (t == 0) continue;

                if (!this.enemyTypeCounts.ContainsKey(t))
                {
                    this.enemyTypeCounts[t] = 0;
                }
                this.enemyTypeCounts[t]++;
                total++;
            }
        }
        return total;
    }

    private void CalcRowRange(out int minY, out int maxY)
    {
        minY = 0;
        maxY = 0;
        bool hasVal = false;

        if (this.mapData == null || this.mapData.fightBgData == null)
        {
            return;
        }

        List<FightBgItemData> cells = this.selfCamp == ERoleCamp.A ? this.mapData.fightBgData.itemDatasA : this.mapData.fightBgData.itemDatasB;
        if (cells == null) return;
        for (int i = 0; i < cells.Count; i++)
        {
            FightBgItemData cell = cells[i];
            if (cell == null) continue;

            int y = cell.XY.y;
            if (!hasVal)
            {
                minY = y;
                maxY = y;
                hasVal = true;
                continue;
            }
            if (y < minY) minY = y;
            if (y > maxY) maxY = y;
        }
    }

    private float GetTieJitter(float vCore)
    {
        float scale = Mathf.Max(1f, vCore);
        int basePermille = Mathf.Max(0, this.config.tieJitterPermille);
        int levelPermille = this.GetLevelAiTieJitterAddPermille();
        if (levelPermille < 0) levelPermille = 0;
        int hpPermille = this.GetHpBasedExtraJitterPermille();

        float mul = 1f;
        mul *= this.RollJitterMultiplier(basePermille);
        mul *= this.RollJitterMultiplier(levelPermille);
        mul *= this.RollJitterMultiplier(hpPermille);

        if (mul <= 1f) return 0f;
        return (mul - 1f) * scale;
    }

    private int GetLevelAiTieJitterAddPermille()
    {
        if (this.mapData == null || this.mapData.enemyData == null || this.mapData.enemyData.levelRef == null)
        {
            return 0;
        }
        return this.mapData.enemyData.levelRef.aiTieJitterPermilleAdd;
    }

    private float RollJitterMultiplier(int permille)
    {
        if (permille <= 0) return 1f;
        float amp = permille / 1000f;
        float upper = 1f + amp;
        float lower = 1f / upper;
        return Random.Range(lower, upper);
    }

    private int GetHpBasedExtraJitterPermille()
    {
        int kPermille = this.GetGlobalIntOrDefault(GLOBAL_AI_HP_JITTER_K, 0);
        int maxPermille = this.GetGlobalIntOrDefault(GLOBAL_AI_HP_JITTER_MAX, 0);
        if (kPermille <= 0 || maxPermille <= 0) return 0;

        float hpPct = this.GetPlayerHomeHpPct();
        float extra = kPermille * (1f - hpPct);
        if (extra <= 0f) return 0;
        if (extra > maxPermille) extra = maxPermille;
        return Mathf.RoundToInt(extra);
    }

    private float GetPlayerHomeHpPct()
    {
        if (this.mapData == null || this.mapData.homeA == null || this.mapData.homeA.LifeData == null)
        {
            return 1f;
        }

        float maxHp = this.mapData.homeA.LifeData.maxHP;
        if (maxHp <= 0f) return 1f;
        return Mathf.Clamp01(this.mapData.homeA.LifeData.currHP / maxHp);
    }

    private int GetGlobalIntOrDefault(int id, int defaultVal)
    {
        if (PlayerMgr.Instance == null) return defaultVal;
        try
        {
            return PlayerMgr.Instance.GetGlobalVal(id);
        }
        catch
        {
            return defaultVal;
        }
    }
}

public class MonsterArrangeConfig
{
    public float weightCounter = 0.2f;
    public float weightStats = 0.8f;
    public float formationFront = 0.1f;   // 近战前排收益
    public float formationMiddle = 0f;
    public float formationBack = -0.3f;   // 近战后排收益（远程自动取反）
    public float heroValueMultiplier = 3f; // 英雄单位价值倍率
    public int tieJitterPermille = 5;
}

public class MonsterArrangeMove
{
    public FightBgItemData sourceCell;
    public FightBgItemData targetCell;
    public float score;
    public int virtualSplitCount;
}

public enum EFormationRow
{
    Front = 0,
    Middle = 1,
    Back = 2
}

public enum EArrangeDecisionPhase
{
    BuffOnly = 0,
    FormationOnly = 1
}
