using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2023-08-22 20:51
/// </summary>
public class EnemyData : BaseData
{
    /// <summary>每回合双方默认拥有的地块 Buff 数量。</summary>
    public const int BaseGroundBuffCount = 3;

    /// <summary>清场后，幸存小兵赶往敌方防御塔时的基础移动速度倍率（近塔 5.6 倍）。</summary>
    public const float TowerAssaultMoveSpeedMultiplier = 5.6f;

    /// <summary>距离敌方防御塔较远时的追赶移动速度倍率（6.8 倍）。</summary>
    public const float DistantTowerAssaultMoveSpeedMultiplier = 6.8f;

    /// <summary>清场后，幸存小兵冲锋前向远离基地方向后退的距离（后撤 0.2 世界单位，可调）。</summary>
    public const float TowerAssaultRetreatDistance = 0.2f;

    /// <summary>清场后，幸存小兵后撤时使用的基础移速倍率（2 倍）。</summary>
    public const float TowerAssaultRetreatSpeedMultiplier = 2f;

    /// <summary>攻塔冲锋目标点的 x 轴随机偏移上限（世界单位，绝对值，可调大铺开路线）；抵达偏移点后会清除偏移改朝真实基地走进自爆圈。</summary>
    public const float TowerAssaultTargetOffsetX = 0.6f;
    // public Dictionary<int, HeroData> heroDatas;//英雄数据
    //

    public LevelRef levelRef;
    public StrategyRef strategyRef;
    public int currLevelStep;
    // public int LevelStepMax;
    public int currStrategyNum;
    public int currStrategyMax;
    public int currMonsterNum;
    public int choiceNums;
    public GameObject sceneContainer;//战斗场景容器

    public int levelResult;  //关卡结果0没结果,1胜利,2失败
    // public HeroData AHero;
    // public HeroData BHero;
    public List<SoliderData> soliderDatasA;
    public Dictionary<int, CardItemData> cardDatasA;
    public List<SoliderData> soliderDatasB;
    public Dictionary<int, CardItemData> cardDatasB;
    // public List<CardRef> cardRefsB;
    public ChoiceNumsRef choiceNumsRef;
    public FightPlayerData playerDataA;
    public FightPlayerData playerDataB;
    public int winScore;
    public int failScore;
    public bool isShowEmote;
    public Dictionary<int, int[]> enemySocketGemTypeIdsBySoliderType;
    private List<int> cachedExtraCardChoiceIds; // 缓存的额外卡牌Choice ID列表
    private static System.Reflection.MethodInfo cachedGetStrategyCandidatesByScoreMethod;
    private int cachedPlayerInitUnitCombatPower;
    private int cachedPlayerInitUnitRefCount;
    // 下一轮额外获得 1 张地块 Buff 卡的阵营；-1 表示本轮没有明确败方。
    private int nextRoundExtraGroundBuffCamp = -1;
    private float roundStartHomeAHp;
    private float roundStartHomeBHp;
    private int towerAssaultCamp = -1;

    public override void Init()
    {
        base.Init();
        // this.AHero = new HeroData();
        // this.AHero.url = "Prefab/Fight/Role/Role01";
        // this.BHero = new HeroData();
        // this.BHero.url = "Prefab/Fight/Role/Role02";
        this.soliderDatasA = new List<SoliderData>();
        this.soliderDatasB = new List<SoliderData>();
        this.cardDatasA = new Dictionary<int, CardItemData>();
        this.cardDatasB = new Dictionary<int, CardItemData>();
        this.playerDataA = new FightPlayerData();
        this.playerDataB = new FightPlayerData();
        this.enemySocketGemTypeIdsBySoliderType = new Dictionary<int, int[]>();
    }
    public void OnPrepare()
    {
        int score = PlayerMgr.Instance.vo.Score;
        this.levelRef = LevelMgr.Instance.data.currLevelRef;
        this.strategyRef = null;

        this.playerDataA.OnReset();
        this.playerDataB.OnReset();
        this.soliderDatasA.Clear();
        this.soliderDatasB.Clear();
        this.cardDatasA.Clear();
        this.cardDatasB.Clear();
        this.ClearRoundPlayerInitUnitSnapshot();
        this.nextRoundExtraGroundBuffCamp = -1;
        this.roundStartHomeAHp = 0f;
        this.roundStartHomeBHp = 0f;
        this.towerAssaultCamp = -1;


        this.playerDataA.name = PlayerMgr.Instance.vo.Name;
        this.playerDataA.icon = MainMgr.Instance.GetNameRef(PlayerMgr.Instance.vo.HeadId).icon;
        this.playerDataA.score = score;
        // 玩家局内可随机生成的兵种只来自英雄页前两排的有序八格候选池。
        // 三选一、地块随机新兵和后续复制给敌方的兵种池均以该字典为唯一来源。
        List<int> candidateTypes = SoliderMgr.Instance.GetCandidateSoliderTypes();
        for (int i = 0; i < candidateTypes.Count; i++)
        {
            int type = candidateTypes[i];
            if (SoliderMgr.Instance.data.itemDatas.TryGetValue(type, out MainSoliderItemData item)
                && item != null && item.IsUnlock())
            {
                this.playerDataA.typeAndLvDic.Add(item.type, item.level);
            }
        }
        this.playerDataA.SetTypeAndLvDic(this.playerDataA.typeAndLvDic);

        this.playerDataB.name = MainMgr.Instance.GetRandomName();
        this.playerDataB.icon = MainMgr.Instance.GetRandomHeadIcon();
        this.playerDataB.score = score + NumberUtils.GetRange(PlayerMgr.Instance.GetGlobalVal(1000018), PlayerMgr.Instance.GetGlobalVal(1000019));
        if (this.playerDataB.score < 0)
        {
            this.playerDataB.score = 0;
        }
        // 双模式优先级：
        // B（strategy 手动分数区间）优先；若无合法结果，则走 A（自动约束）。
        if (!this.TryApplyEnemyPoolByStrategy(score))
        {
            // A：随机组建敌方池，不受玩家当前八张卡组限制。
            // 六个英雄兵种仍需玩家已解锁，普通兵种不受此限制。
            this.BuildRandomEnemyPool(this.playerDataA.typeAndLvDic.Count, this.playerDataB.typeAndLvDic);
            this.ApplyDifficultyWaveToEnemyPool(this.playerDataB.typeAndLvDic);
            this.AdjustEnemyPoolToTotalGoldRange(this.playerDataB.typeAndLvDic);
        }

        this.playerDataB.SetTypeAndLvDic(this.playerDataB.typeAndLvDic);
        this.BuildEnemyGemSocketSnapshot();
        this.winScore = this.GetScore();
        // this.winScore = 100;
        this.failScore = -this.winScore;
    }

    public bool TryGetEnemySocketGemSlots(int soliderType, out int[] slots)
    {
        slots = null;
        if (soliderType <= 0 || this.enemySocketGemTypeIdsBySoliderType == null)
        {
            return false;
        }

        return this.enemySocketGemTypeIdsBySoliderType.TryGetValue(soliderType, out slots) && slots != null;
    }

    public int GetEnemySocketGemTypeId(int soliderType, int slotIndex)
    {
        if (slotIndex < 0 || !this.TryGetEnemySocketGemSlots(soliderType, out int[] slots) || slotIndex >= slots.Length)
        {
            return 0;
        }

        return slots[slotIndex];
    }

    private void BuildEnemyGemSocketSnapshot()
    {
        if (this.enemySocketGemTypeIdsBySoliderType == null)
        {
            this.enemySocketGemTypeIdsBySoliderType = new Dictionary<int, int[]>();
        }
        else
        {
            this.enemySocketGemTypeIdsBySoliderType.Clear();
        }

        if (GemMgr.Instance == null
            || SoliderMgr.Instance == null
            || this.playerDataB == null
            || this.playerDataB.typeAndLvDic == null
            || this.playerDataB.typeAndLvDic.Count == 0)
        {
            return;
        }

        foreach (KeyValuePair<int, int> kv in this.playerDataB.typeAndLvDic)
        {
            this.BuildEnemyGemSocketForType(kv.Key, kv.Value);
        }
    }

    private void BuildEnemyGemSocketForType(int soliderType, int enemyLevel)
    {
        if (soliderType <= 0 || enemyLevel <= 0 || GemMgr.Instance == null || SoliderMgr.Instance == null)
        {
            return;
        }

        int maxSlots = Mathf.Max(0, GemMgr.Instance.GetMaxGemSlot(soliderType));
        if (maxSlots <= 0)
        {
            this.enemySocketGemTypeIdsBySoliderType[soliderType] = System.Array.Empty<int>();
            return;
        }

        int[] slots = new int[maxSlots];
        this.enemySocketGemTypeIdsBySoliderType[soliderType] = slots;

        SoliderRef enemyRef = SoliderMgr.Instance.GetSoliderRefByTypeLv(soliderType, enemyLevel);
        int enemyUnlocked = Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlotCountForRef(soliderType, enemyRef), 0, maxSlots);
        if (enemyUnlocked <= 0)
        {
            return;
        }

        int myUnlocked = Mathf.Clamp(GemMgr.Instance.GetUnlockedGemSlot(soliderType), 0, maxSlots);
        for (int i = 0; i < enemyUnlocked; i++)
        {
            if (i >= myUnlocked)
            {
                continue;
            }

            int myGemTypeId = GemMgr.Instance.GetSocketGemId(soliderType, i);
            if (myGemTypeId <= 0)
            {
                continue;
            }

            int sourceLevel = GemMgr.Instance.GetGemLevel(myGemTypeId);
            if (sourceLevel <= 0)
            {
                continue;
            }

            int sourceGemType = GemMgr.Instance.GetGemType(myGemTypeId);
            slots[i] = this.RollEnemyGemTypeIdFromPlayerSource(sourceLevel, sourceGemType);
        }
    }

    private int RollEnemyGemTypeIdFromPlayerSource(int sourceLevel, int sourceGemType)
    {
        if (GemMgr.Instance == null || sourceLevel <= 0)
        {
            return 0;
        }

        List<ItemRef> byLevel = GemMgr.Instance.GetGemsByLevel(sourceLevel);
        if (byLevel == null || byLevel.Count == 0)
        {
            return 0;
        }

        List<int> preferred = new List<int>(byLevel.Count);
        List<int> fallback = new List<int>(byLevel.Count);
        for (int i = 0; i < byLevel.Count; i++)
        {
            ItemRef gemRef = byLevel[i];
            if (gemRef == null || gemRef.id <= 0)
            {
                continue;
            }

            fallback.Add(gemRef.id);
            if (sourceGemType > 0 && gemRef.gemType == sourceGemType)
            {
                continue;
            }

            preferred.Add(gemRef.id);
        }

        if (preferred.Count > 0)
        {
            return preferred[NumberUtils.GetRange(preferred.Count)];
        }

        if (fallback.Count > 0)
        {
            return fallback[NumberUtils.GetRange(fallback.Count)];
        }

        return 0;
    }

    private bool TryApplyEnemyPoolByStrategy(int score)
    {
        if (LevelMgr.Instance == null) return false;
        List<StrategyRef> candidates = this.GetStrategyCandidatesByScore(score);
        if (candidates == null || candidates.Count == 0) return false;

        List<StrategyRef> legalStrategies = new List<StrategyRef>(candidates.Count);
        List<Dictionary<int, int>> legalPools = new List<Dictionary<int, int>>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            StrategyRef sr = candidates[i];
            if (sr == null) continue;
            if (!this.TryBuildPoolFromStrategy(sr, out var pool)) continue;
            legalStrategies.Add(sr);
            legalPools.Add(pool);
        }

        if (legalStrategies.Count == 0)
        {
            Debug.LogWarning($"[EnemyData] Strategy candidates matched but no legal pool. score={score} candidates={candidates.Count}. fallback=A");
            return false;
        }

        int pick = NumberUtils.GetRange(legalStrategies.Count);
        this.strategyRef = legalStrategies[pick];
        this.CopyTypeAndLvDic(legalPools[pick], this.playerDataB.typeAndLvDic);
        return this.playerDataB.typeAndLvDic.Count > 0;
    }

    private List<StrategyRef> GetStrategyCandidatesByScore(int score)
    {
        List<StrategyRef> empty = new List<StrategyRef>();
        if (LevelMgr.Instance == null) return empty;
        try
        {
            if (cachedGetStrategyCandidatesByScoreMethod == null)
            {
                cachedGetStrategyCandidatesByScoreMethod = typeof(LevelMgr).GetMethod("GetStrategyCandidatesByScore", new System.Type[] { typeof(int) });
            }
            if (cachedGetStrategyCandidatesByScoreMethod == null) return empty;
            object ret = cachedGetStrategyCandidatesByScoreMethod.Invoke(LevelMgr.Instance, new object[] { score });
            if (ret is List<StrategyRef> list && list != null)
            {
                return list;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[EnemyData] GetStrategyCandidatesByScore invoke failed. score={score} ex={e.GetType().Name}:{e.Message}");
        }
        return empty;
    }

    private bool TryBuildPoolFromStrategy(StrategyRef strategyRef, out Dictionary<int, int> pool)
    {
        pool = new Dictionary<int, int>();
        if (strategyRef == null || SoliderMgr.Instance == null) return false;

        int[] units = strategyRef.units;
        if (units == null || units.Length == 0)
        {
            units = this.GetUnitsFromStrategy(strategyRef);
        }

        for (int i = 0; i < units.Length; i++)
        {
            int unitRefId = units[i];
            if (unitRefId <= 0) continue;

            SoliderRef sr = null;
            try { sr = SoliderMgr.Instance.GetSoliderRef(unitRefId); } catch { sr = null; }
            if (sr == null) continue;
            if (sr.soliderType >= 2000) continue; // 怪物类型不进入敌方可用兵种池

            int type = sr.soliderType;
            int lv = sr.level;
            if (type <= 0) continue;
            if (lv < 1) lv = 1;
            if (!SoliderMgr.Instance.data.itemDatas.TryGetValue(type, out MainSoliderItemData item)
                || item == null || !item.IsUnlock()) continue;

            if (pool.TryGetValue(type, out var oldLv))
            {
                if (lv > oldLv) pool[type] = lv;
            }
            else
            {
                pool[type] = lv;
            }
        }
        return pool.Count > 0;
    }

    private int[] GetUnitsFromStrategy(StrategyRef strategyRef)
    {
        List<int> units = new List<int>(10);
        if (strategyRef.unit1 > 0) units.Add(strategyRef.unit1);
        if (strategyRef.unit2 > 0) units.Add(strategyRef.unit2);
        if (strategyRef.unit3 > 0) units.Add(strategyRef.unit3);
        if (strategyRef.unit4 > 0) units.Add(strategyRef.unit4);
        if (strategyRef.unit5 > 0) units.Add(strategyRef.unit5);
        if (strategyRef.unit6 > 0) units.Add(strategyRef.unit6);
        if (strategyRef.unit7 > 0) units.Add(strategyRef.unit7);
        if (strategyRef.unit8 > 0) units.Add(strategyRef.unit8);
        if (strategyRef.unit9 > 0) units.Add(strategyRef.unit9);
        if (strategyRef.unit10 > 0) units.Add(strategyRef.unit10);
        return units.ToArray();
    }

    private void CopyTypeAndLvDic(Dictionary<int, int> src, Dictionary<int, int> dst)
    {
        dst.Clear();
        if (src == null) return;
        foreach (var kv in src)
        {
            dst[kv.Key] = kv.Value;
        }
    }

    /// <summary>
    /// 难度循环（配置表驱动）：
    /// - 每行=一个循环档位（按 id 升序组成循环序列）
    /// - 每行最多 3 组“比例 + 加等级”（例如 30%+1级，30%+2级）
    /// - 选择优先不满级的兵种，且不超过最高等级；每个兵种最多被一组规则命中（组间不重叠）
    /// </summary>
    private void ApplyDifficultyWaveToEnemyPool(Dictionary<int, int> typeAndLvDic)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return;
        if (PlayerMgr.Instance == null || SoliderMgr.Instance == null) return;

        DifficultyWaveStepRef step = this.GetDifficultyWaveStepByIndex(PlayerMgr.Instance.vo != null ? PlayerMgr.Instance.vo.DifficultyWaveIndex : 0, out _);
        if (step == null) return;

        // 先把 key 复制出来，避免遍历时修改导致异常
        List<int> types = new List<int>(typeAndLvDic.Count);
        foreach (var kv in typeAndLvDic) types.Add(kv.Key);

        // remaining：用于保证组间不重叠（同一个兵种类型最多命中一次）
        List<int> remaining = new List<int>(types);

        // 洗牌 remaining，保证抽取随机
        for (int i = remaining.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = remaining[i];
            remaining[i] = remaining[j];
            remaining[j] = tmp;
        }

        ApplyStepRuleGroup(typeAndLvDic, remaining, types.Count, step.ratio1, step.addLv1);
        ApplyStepRuleGroup(typeAndLvDic, remaining, types.Count, step.ratio2, step.addLv2);
        ApplyStepRuleGroup(typeAndLvDic, remaining, types.Count, step.ratio3, step.addLv3);
    }

    /// <summary>
    /// A 模式：总金币上下限约束（按各兵种"升到当前级花了多少钱"求和，即取 lv-1 行的 coinNum，coinNum<0 按 0）。
    /// 逻辑：随机升/降级直到命中区间，或触发保护退出（次数上限 / 循环检测 / 无可调项）。
    /// </summary>
    private void AdjustEnemyPoolToTotalGoldRange(Dictionary<int, int> typeAndLvDic)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return;
        int min = this.levelRef != null ? this.levelRef.enemyTotalGoldMin : 0;
        int max = this.levelRef != null ? this.levelRef.enemyTotalGoldMax : 0;
        if (!this.NormalizeTotalGoldLimit(ref min, ref max)) return;

        int iterLimit = Mathf.Max(100, typeAndLvDic.Count * 30);
        HashSet<string> visited = new HashSet<string>();

        int total = this.CalcTotalGold(typeAndLvDic);
        Dictionary<int, int> bestPool = this.CloneTypeAndLvDic(typeAndLvDic);
        int bestGap = this.GetGapToGoldRange(total, min, max);

        for (int i = 0; i < iterLimit; i++)
        {
            total = this.CalcTotalGold(typeAndLvDic);
            int gap = this.GetGapToGoldRange(total, min, max);
            if (gap < bestGap)
            {
                bestGap = gap;
                bestPool = this.CloneTypeAndLvDic(typeAndLvDic);
            }
            if (gap == 0)
            {
                return;
            }

            string sign = this.BuildPoolSignature(typeAndLvDic);
            if (!visited.Add(sign))
            {
                Debug.LogWarning($"[EnemyData] AdjustEnemyPoolToTotalGoldRange loop detected. levelId={(this.levelRef != null ? this.levelRef.id : 0)} min={min} max={max} curr={total} iter={i}");
                break;
            }

            bool needIncrease = min > 0 && total < min;
            if (!this.TryRandomAdjustOneLevel(typeAndLvDic, needIncrease))
            {
                Debug.LogWarning($"[EnemyData] AdjustEnemyPoolToTotalGoldRange no adjustable type. levelId={(this.levelRef != null ? this.levelRef.id : 0)} min={min} max={max} curr={total} needIncrease={needIncrease}");
                break;
            }
        }

        // 兜底：回退到最接近目标区间的已访问结果
        this.CopyTypeAndLvDic(bestPool, typeAndLvDic);
        int finalTotal = this.CalcTotalGold(typeAndLvDic);
        if (!this.IsGoldInRange(finalTotal, min, max))
        {
            Debug.LogWarning($"[EnemyData] AdjustEnemyPoolToTotalGoldRange unresolved. levelId={(this.levelRef != null ? this.levelRef.id : 0)} min={min} max={max} final={finalTotal} bestGap={bestGap} iterLimit={iterLimit}");
        }
    }

    private bool NormalizeTotalGoldLimit(ref int min, ref int max)
    {
        if (min < 0) min = 0;
        if (max < 0) max = 0;
        if (min <= 0 && max <= 0) return false;
        if (max > 0 && min > max)
        {
            Debug.LogWarning($"[EnemyData] enemyTotalGoldMin > enemyTotalGoldMax. levelId={(this.levelRef != null ? this.levelRef.id : 0)} min={min} max={max}. swapped.");
            int tmp = min;
            min = max;
            max = tmp;
        }
        return true;
    }

    private bool TryRandomAdjustOneLevel(Dictionary<int, int> typeAndLvDic, bool needIncrease)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return false;
        if (SoliderMgr.Instance == null) return false;

        List<int> eligibleTypes = new List<int>(typeAndLvDic.Count);
        foreach (var kv in typeAndLvDic)
        {
            int type = kv.Key;
            int lv = kv.Value;
            if (lv < 1) lv = 1;

            int maxLv = SoliderMgr.Instance.GetMaxLevelByType_Unique(type, 1);
            if (maxLv <= 0) continue;

            if (needIncrease)
            {
                if (lv < maxLv) eligibleTypes.Add(type);
            }
            else
            {
                if (lv > 1) eligibleTypes.Add(type);
            }
        }
        if (eligibleTypes.Count == 0) return false;

        int pickType = eligibleTypes[UnityEngine.Random.Range(0, eligibleTypes.Count)];
        int oldLv = typeAndLvDic[pickType];
        if (oldLv < 1) oldLv = 1;
        int maxPickLv = SoliderMgr.Instance.GetMaxLevelByType_Unique(pickType, 1);
        if (maxPickLv <= 0) return false;

        int newLv = needIncrease ? (oldLv + 1) : (oldLv - 1);
        if (newLv > maxPickLv) newLv = maxPickLv;
        if (newLv < 1) newLv = 1;
        if (newLv == oldLv) return false;
        typeAndLvDic[pickType] = newLv;
        return true;
    }

    private int CalcTotalGold(Dictionary<int, int> typeAndLvDic)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return 0;
        int total = 0;
        foreach (var kv in typeAndLvDic)
        {
            total += this.GetCoinValueByTypeLv(kv.Key, kv.Value);
        }
        return total;
    }

    private int GetCoinValueByTypeLv(int type, int lv)
    {
        if (type <= 0 || SoliderMgr.Instance == null) return 0;
        if (lv < 1) lv = 1;

        // 金币价值语义：升到当前 lv 所花的金币 = 前一级（lv-1）行的 coinNum。
        // lv=1 时取 lv=0 行的 coinNum；若 lv=0 行不存在则该兵种无升级消耗，返回 0。
        int prevLv = lv - 1;
        SoliderRef sr = null;
        try { sr = SoliderMgr.Instance.GetSoliderRefByTypeLv(type, prevLv); } catch { sr = null; }
        if (sr == null) return 0;
        int coin = sr.coinNum;
        if (coin < 0) coin = 0;
        return coin;
    }

    private int GetGapToGoldRange(int total, int min, int max)
    {
        if (min > 0 && total < min) return min - total;
        if (max > 0 && total > max) return total - max;
        return 0;
    }

    private bool IsGoldInRange(int total, int min, int max)
    {
        if (min > 0 && total < min) return false;
        if (max > 0 && total > max) return false;
        return true;
    }

    private Dictionary<int, int> CloneTypeAndLvDic(Dictionary<int, int> src)
    {
        Dictionary<int, int> copy = new Dictionary<int, int>();
        if (src == null) return copy;
        foreach (var kv in src)
        {
            copy[kv.Key] = kv.Value;
        }
        return copy;
    }

    /// <summary>
    /// 未命中敌方策略时随机抽取敌方可用池。
    /// 普通兵种和英雄兵种都需要先由玩家解锁。
    /// </summary>
    private void BuildRandomEnemyPool(int targetCount, Dictionary<int, int> targetPool)
    {
        if (targetPool == null) return;
        targetPool.Clear();
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null) return;

        List<MainSoliderItemData> candidates = new List<MainSoliderItemData>();
        foreach (MainSoliderItemData item in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (item == null || item.currRef == null || item.type <= 0) continue;
            if (!item.IsUnlock()) continue;

            candidates.Add(item);
        }

        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            MainSoliderItemData temp = candidates[i];
            candidates[i] = candidates[j];
            candidates[j] = temp;
        }

        int count = Mathf.Min(Mathf.Max(0, targetCount), candidates.Count);
        for (int i = 0; i < count; i++)
        {
            MainSoliderItemData item = candidates[i];
            // 普通兵种按基础 1 级入池；已解锁英雄沿用其当前等级。
            int level = item.currRef.isHero ? item.level : 1;
            targetPool[item.type] = Mathf.Max(1, level);
        }
    }

    private string BuildPoolSignature(Dictionary<int, int> typeAndLvDic)
    {
        if (typeAndLvDic == null || typeAndLvDic.Count == 0) return string.Empty;
        List<int> keys = new List<int>(typeAndLvDic.Count);
        foreach (var kv in typeAndLvDic) keys.Add(kv.Key);
        keys.Sort();
        string sign = "";
        for (int i = 0; i < keys.Count; i++)
        {
            int k = keys[i];
            sign += k;
            sign += ":";
            sign += typeAndLvDic[k];
            sign += ";";
        }
        return sign;
    }

    private DifficultyWaveStepRef GetDifficultyWaveStepByIndex(int index, out int total)
    {
        total = 0;
        List<DifficultyWaveStepRef> list = new List<DifficultyWaveStepRef>();
        try
        {
            Refs<DifficultyWaveStepRef> refs = JsonMgr.Instance != null
                ? JsonMgr.Instance.ReadJsonData<Refs<DifficultyWaveStepRef>>("Ref/tb_difficulty_wave_step_ref")
                : null;
            if (refs != null && refs.datas != null && refs.datas.Length > 0)
            {
                for (int i = 0; i < refs.datas.Length; i++)
                {
                    var r = refs.datas[i];
                    if (r != null) list.Add(r);
                }
                list.Sort((a, b) => a.id.CompareTo(b.id));
            }
        }
        catch { }
        if (list.Count == 0)
        {
            // 兜底：旧默认 7 档
            list.Add(new DifficultyWaveStepRef() { id = 1, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 2, ratio1 = 500, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 3, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 4, ratio1 = 1000, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 5, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 6, ratio1 = 500, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            list.Add(new DifficultyWaveStepRef() { id = 7, ratio1 = 1000, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
        }
        total = list.Count;
        if (total <= 0) return null;
        if (index < 0) index = 0;
        int idx = index % total;
        return list[idx];
    }

    private void ApplyStepRuleGroup(Dictionary<int, int> typeAndLvDic, List<int> remaining, int totalTypeCount, int ratioPermille, int addLv)
    {
        if (typeAndLvDic == null || remaining == null) return;
        if (addLv == 0) return;
        if (ratioPermille <= 0) return;
        if (totalTypeCount <= 0) return;

        if (ratioPermille > 1000) ratioPermille = 1000;
        // need = ceil(totalTypeCount * ratioPermille / 1000)
        int need = (totalTypeCount * ratioPermille + 1000 - 1) / 1000;
        if (need <= 0) return;
        if (need > remaining.Count) need = remaining.Count;

        // 根据 addLv 正负筛选本组可命中的类型（并保持“优先不满级/保底到1”）
        List<int> eligible = new List<int>(remaining.Count);
        for (int i = 0; i < remaining.Count; i++)
        {
            int t = remaining[i];
            int lv = typeAndLvDic[t];
            int maxLv = SoliderMgr.Instance.GetMaxLevelByType_Unique(t, 1);
            if (maxLv <= 0) continue;
            if (addLv > 0)
            {
                // 加级：只选未满级
                if (lv < maxLv) eligible.Add(t);
            }
            else
            {
                // 减级：保底到 1，因此只选 lv>1 的
                if (lv > 1) eligible.Add(t);
            }
        }
        if (eligible.Count == 0) return;
        if (need > eligible.Count) need = eligible.Count;

        // eligible 再洗牌一次，避免 remaining 的顺序偏差
        for (int i = eligible.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = eligible[i];
            eligible[i] = eligible[j];
            eligible[j] = tmp;
        }

        // 命中的类型集合：从 remaining 移除，保证后续组不重叠
        HashSet<int> picked = new HashSet<int>();
        for (int i = 0; i < need; i++)
        {
            int t = eligible[i];
            int lv = typeAndLvDic[t];
            int maxLv = SoliderMgr.Instance.GetMaxLevelByType_Unique(t, 1);
            if (maxLv <= 0) continue;

            int newLv = lv + addLv;
            if (newLv > maxLv) newLv = maxLv;
            if (newLv < 1) newLv = 1; // 保底到 1
            typeAndLvDic[t] = newLv;
            picked.Add(t);
        }

        if (picked.Count > 0)
        {
            // 从 remaining 移除
            for (int i = remaining.Count - 1; i >= 0; i--)
            {
                if (picked.Contains(remaining[i]))
                {
                    remaining.RemoveAt(i);
                }
            }
        }
    }

    public void OnStartNextLevelStep()
    {

    }

    public void ClearRoundPlayerInitUnitSnapshot()
    {
        this.cachedPlayerInitUnitCombatPower = 0;
        this.cachedPlayerInitUnitRefCount = 0;
    }

    public void CacheRoundPlayerInitUnitSnapshot(int combatPower, int refCount)
    {
        this.cachedPlayerInitUnitCombatPower = combatPower > 0 ? combatPower : 0;
        this.cachedPlayerInitUnitRefCount = refCount > 0 ? refCount : 0;
    }

    public int GetCachedRoundPlayerInitUnitCombatPower()
    {
        return this.cachedPlayerInitUnitCombatPower;
    }

    public int GetCachedRoundPlayerInitUnitRefCount()
    {
        return this.cachedPlayerInitUnitRefCount;
    }

    public override void OnReset()
    {
        base.OnReset();
        this.currMonsterNum = 0;
        this.levelResult = 0;
        this.choiceNums = 0;
        this.cachedExtraCardChoiceIds = null;
        if (this.enemySocketGemTypeIdsBySoliderType != null)
        {
            this.enemySocketGemTypeIdsBySoliderType.Clear();
        }
        this.ClearRoundPlayerInitUnitSnapshot();

    }
    /// <summary>
    /// 
    /// </summary>
    public CardRef[] GetCardList(int length, Dictionary<int, int> typeAndLvDic, List<int> threeChoiceIds)
    {
        // 如果缓存为空，先生成并缓存额外卡牌的Choice ID列表
        if (this.cachedExtraCardChoiceIds == null)
        {
            this.cachedExtraCardChoiceIds = this.GetExtraCardChoiceIds(typeAndLvDic);
        }
        
        // 使用缓存的额外卡牌Choice ID列表进行排除
        List<int> excludeChoiceIds = this.cachedExtraCardChoiceIds;
        
        CardRef Ref;
        CardRef[] Refs = new CardRef[length];

        int index = 0;
        if (this.choiceNumsRef.cards != null)
        {
            int fixedCount = Mathf.Min(this.choiceNumsRef.cards.Length, length);
            index = fixedCount;
            for (int i = 0; i < fixedCount; i++)
            {
                ChoiceRef choiceRef = ThreeChoiceMgr.Instance.GetRef(this.choiceNumsRef.cards[i]);
                // 配置的固定地块卡也不能绕过玩家候选池；若指定兵种已不在八格中，
                // 与普通地块卡一致改从当前时间段的合法卡池抽取。
                CardRef fixedRef = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);
                if ((ECardTargetType)fixedRef.targetType == ECardTargetType.DesignatedType
                    && !typeAndLvDic.ContainsKey(fixedRef.targetID))
                {
                    choiceRef = ThreeChoiceMgr.Instance.GetChoiceRefByTime(this.choiceNums, typeAndLvDic, threeChoiceIds, excludeChoiceIds);
                }
                Ref = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);
                Refs[i] = Ref;
            }
        }

        for (int i = index; i < length; i++)
        {

            ChoiceRef choiceRef = ThreeChoiceMgr.Instance.GetChoiceRefByTime(this.choiceNums, typeAndLvDic, threeChoiceIds, excludeChoiceIds);
            Ref = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);
            Refs[i] = Ref;
        }
        return Refs;
    }
    
    /// <summary>
    /// 获取额外卡牌的Choice ID列表（用于排除）
    /// </summary>
    private List<int> GetExtraCardChoiceIds(Dictionary<int, int> typeAndLvDic)
    {
        List<int> extraChoiceIds = new List<int>();
        
        if (this.choiceNumsRef == null || this.choiceNumsRef.extraCardNum <= 0)
        {
            return extraChoiceIds;
        }

        // 计算“本轮额外卡牌数量”：先取 ChoiceNums 的配置，再受 Level 上限控制
        int extraCount = this.choiceNumsRef.extraCardNum;
        if (this.levelRef != null)
        {
            // 兼容：老逻辑曾在新手关禁用（如果不配上限字段，默认 -1，则仍禁用 1~2 关）
            int levelLimit = this.levelRef.extraAdBuffCardMaxPerRound;
            if (levelLimit < 0 && this.levelRef.level <= 2)
            {
                levelLimit = 0;
            }

            if (levelLimit >= 0)
            {
                extraCount = Mathf.Min(extraCount, levelLimit);
            }
        }

        if (extraCount <= 0)
        {
            return extraChoiceIds;
        }
        
        if (this.choiceNumsRef.extraCardMinId <= 0 || this.choiceNumsRef.extraCardMaxId <= 0)
        {
            return extraChoiceIds;
        }
        
        List<ChoiceRef> extraChoiceRefs = ThreeChoiceMgr.Instance.GetExtraCardRefsFromRange(
            this.choiceNumsRef.extraCardMinId, 
            this.choiceNumsRef.extraCardMaxId, 
            extraCount, 
            typeAndLvDic
        );
        
        foreach (var choiceRef in extraChoiceRefs)
        {
            extraChoiceIds.Add(choiceRef.id);
        }
        
        return extraChoiceIds;
    }
    /// <summary>
    /// 获取额外卡牌列表（从指定范围中选择）
    /// </summary>
    public CardRef[] GetExtraCardList(Dictionary<int, int> typeAndLvDic)
    {
        // 如果缓存已存在，使用缓存；否则生成新的
        List<int> extraChoiceIds;
        if (this.cachedExtraCardChoiceIds != null && this.cachedExtraCardChoiceIds.Count > 0)
        {
            extraChoiceIds = this.cachedExtraCardChoiceIds;
        }
        else
        {
            extraChoiceIds = this.GetExtraCardChoiceIds(typeAndLvDic);
            this.cachedExtraCardChoiceIds = extraChoiceIds;
        }
        
        if (extraChoiceIds.Count == 0)
        {
            return new CardRef[0];
        }
        
        // 根据缓存的Choice ID列表生成CardRef数组
        CardRef[] extraRefs = new CardRef[extraChoiceIds.Count];
        for (int i = 0; i < extraChoiceIds.Count; i++)
        {
            ChoiceRef choiceRef = ThreeChoiceMgr.Instance.GetRef(extraChoiceIds[i]);
            extraRefs[i] = TouchBallMgr.Instance.GetBuildingRef(choiceRef.itemId);
        }
        
        return extraRefs;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnAddCards(Dictionary<int, CardItemData> cardDatas, CardRef[] Refs)
    {
        CardItemData itemData;
        foreach (var item in Refs)
        {
            if (!cardDatas.ContainsKey(item.id))
            {
                itemData = new CardItemData();
                cardDatas.Add(item.id, itemData);
                itemData.SetRef(item);
            }
            else
            {
                itemData = cardDatas[item.id];
            }
            itemData.OnChangeNum(1);
        }
    }
    public void OnChangeNum(int num = 1)
    {
        // 广告卡/额外buff卡（extraCard*）此前只在整局内随机一次：
        // cachedExtraCardChoiceIds 会在 GetCardList/GetExtraCardList 中被复用，导致“开局随机一次后不再变化”。
        // 需求：改为每回合都随机 —— 在“回合/出牌次数”推进时清空缓存，下一次发卡会重新抽取一批。
        if (num != 0)
        {
            this.cachedExtraCardChoiceIds = null;
        }

        // 先取本轮配置（基于当前 choiceNums），再递增次数
        ChoiceNumsRef refByTimes = null;
        try
        {
            refByTimes = ThreeChoiceMgr.Instance != null ? ThreeChoiceMgr.Instance.GetChoiceNumsRefByTimes(this.choiceNums) : null;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyData.OnChangeNum] GetChoiceNumsRefByTimes failed. choiceNums={this.choiceNums} ex={e.GetType().Name}:{e.Message}\n{e.StackTrace}");
            refByTimes = null;
        }

        this.choiceNumsRef = refByTimes;
        this.choiceNums += num;

        if (this.choiceNumsRef == null)
        {
            int refCount = -1;
            try { refCount = RefMgr.Instance != null ? RefMgr.Instance.GetChoiceNumsRefs()?.Count ?? -1 : -1; } catch { refCount = -1; }
            Debug.LogError($"[EnemyData.OnChangeNum] choiceNumsRef is null. choiceNums(beforeInc)={this.choiceNums - num} num={num} refCount={refCount}");
            return;
        }

        int val = 0;
        try { val = this.choiceNumsRef.reward; } catch { val = 0; }
        if (FightStatisticsMgr.Instance == null)
        {
            Debug.LogError($"[EnemyData.OnChangeNum] FightStatisticsMgr.Instance is null. reward={val}");
            return;
        }
        FightStatisticsMgr.Instance.OnChangeFightMoney(val);
        // FightStatisticsMgr.Instance.OnChangeFightMoneyB(val);

    }
    /// <summary>
    ///       1. 20*（1+（对手积分-我的积分)/70）
    /// </summary>
    public int GetScore()
    {
        float val = 20 * (1 + (this.playerDataB.score - this.playerDataA.score) / 70F);
        return (int)val;
    }
    public void OnStartArrange()
    {
        this.OnChangeNum();

    }

    public void OnStartAttack()
    {
        this.isShowEmote = true;

    }
    public void OnStopAttack()
    {
        // this.isShowEmote = false;
    }

    /// <summary>在本轮开战前记录双方防御塔血量，用于回合结束时判定被攻击方。</summary>
    public void BeginRoundHomeDamageTracking(BaseHome homeA, BaseHome homeB)
    {
        this.roundStartHomeAHp = homeA != null && homeA.LifeData != null ? homeA.LifeData.currHP : 0f;
        this.roundStartHomeBHp = homeB != null && homeB.LifeData != null ? homeB.LifeData.currHP : 0f;
        this.towerAssaultCamp = -1;
        if (homeA != null) homeA.ResetRoundAssaultDamage();
        if (homeB != null) homeB.ResetRoundAssaultDamage();
    }

    /// <summary>一方小兵被清空后，记录幸存方正在进行本回合的攻塔收尾。</summary>
    public void BeginTowerAssault(ERoleCamp winnerCamp)
    {
        if (this.towerAssaultCamp == (int)winnerCamp)
        {
            return;
        }

        this.towerAssaultCamp = (int)winnerCamp;
        Debug.Log($"[RoundTowerAssault] winnerCamp={winnerCamp}");
    }

    public bool IsTowerAssaulting(ERoleCamp camp)
    {
        return this.towerAssaultCamp == (int)camp;
    }

    /// <summary>
    /// 以本轮防御塔实际掉血判定败方。被攻击方在下一轮获得额外 1 张地块 Buff 卡；
    /// 若没有塔受伤或双方掉血相同，则下一轮保持双方数量一致。
    /// </summary>
    public void ResolveNextRoundGroundBuffBonus(BaseHome homeA, BaseHome homeB)
    {
        float endA = homeA != null && homeA.LifeData != null ? homeA.LifeData.currHP : this.roundStartHomeAHp;
        float endB = homeB != null && homeB.LifeData != null ? homeB.LifeData.currHP : this.roundStartHomeBHp;
        float damageA = Mathf.Max(0f, this.roundStartHomeAHp - endA);
        float damageB = Mathf.Max(0f, this.roundStartHomeBHp - endB);

        const float epsilon = 0.001f;
        // 已进入攻塔收尾时，清场的一方就是本回合胜方；另一方固定获得下一回合第 4 个地块 Buff。
        if (this.towerAssaultCamp == (int)ERoleCamp.A)
            this.nextRoundExtraGroundBuffCamp = (int)ERoleCamp.B;
        else if (this.towerAssaultCamp == (int)ERoleCamp.B)
            this.nextRoundExtraGroundBuffCamp = (int)ERoleCamp.A;
        else if (damageA > damageB + epsilon)
            this.nextRoundExtraGroundBuffCamp = (int)ERoleCamp.A;
        else if (damageB > damageA + epsilon)
            this.nextRoundExtraGroundBuffCamp = (int)ERoleCamp.B;
        else
            this.nextRoundExtraGroundBuffCamp = -1;

        if (this.nextRoundExtraGroundBuffCamp >= 0)
        {
            Debug.Log($"[RoundBuffBalance] nextRoundExtraCamp={(ERoleCamp)this.nextRoundExtraGroundBuffCamp}, homeDamageA={damageA:F2}, homeDamageB={damageB:F2}");
        }
    }

    public int GetNextRoundGroundBuffBonus(ERoleCamp camp)
    {
        return this.nextRoundExtraGroundBuffCamp == (int)camp ? 1 : 0;
    }
    /// <summary>
    /// 是否结束
    /// </summary>
    public bool IsOver()
    {
        return false;
    }

}
