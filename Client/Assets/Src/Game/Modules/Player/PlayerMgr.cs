using System.Collections.Generic;
using UnityEngine;

public class PlayerMgr : BaseMgr<PlayerMgr>, IMgr
{
    public PlayerVO vo;
    public PlayerData data;
    private Dictionary<EPlayerResourseType, string> moneyTypeToKey;
    private Dictionary<EPlayerResourseType, string> moneyTypeToName;
    private Dictionary<string, EPlayerResourseType> moneyKeyToType;
    private Dictionary<int, GlobalRef> globalRefs;

    // private Dictionary<EPlayerFlyDisType, string> flyDisTypeToKey;
    public event System.Action ChangeMoney;// 改变金币
    public event System.Action ChangeScore;// 改变积分

    // 段位碎片开放记录缓存（用于首次直发与老存档补发去重）
    private HashSet<int> unlockedFragmentCache;
    private string unlockedFragmentCacheRaw;

    /// <summary>
    /// 历史兼容开关：屏蔽段位碎片开放记录。
    /// 注意：该记录现仅服务段位首次直发/老存档补发，不是随机碎片池，也不等同于角色解锁。
    /// </summary>
    public bool ForceAllFragmentsUnlocked = false;
    // public event System.Action ChangeGameTime;// 改变游戏时长

    // ===== 难度循环（配置表驱动）=====
    // 表：tb_difficulty_wave_step_ref
    // 规则：每行=一个循环档位（按 id 升序组成循环序列），每行最多 3 组“比例 + 加等级”。
    private List<DifficultyWaveStepRef> difficultyWaveStepsCache;

    private List<DifficultyWaveStepRef> GetDifficultyWaveSteps()
    {
        if (this.difficultyWaveStepsCache != null && this.difficultyWaveStepsCache.Count > 0)
        {
            return this.difficultyWaveStepsCache;
        }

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

        // 兜底：没有配置表时，回退到旧默认序列（7档）
        if (list.Count == 0)
        {
            // 简单：无加成
            list.Add(new DifficultyWaveStepRef() { id = 1, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 困难：50% +1级
            list.Add(new DifficultyWaveStepRef() { id = 2, ratio1 = 500, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 简单
            list.Add(new DifficultyWaveStepRef() { id = 3, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 噩梦：100% +1级
            list.Add(new DifficultyWaveStepRef() { id = 4, ratio1 = 1000, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 简单
            list.Add(new DifficultyWaveStepRef() { id = 5, ratio1 = 0, addLv1 = 0, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 困难
            list.Add(new DifficultyWaveStepRef() { id = 6, ratio1 = 500, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
            // 噩梦
            list.Add(new DifficultyWaveStepRef() { id = 7, ratio1 = 1000, addLv1 = 1, ratio2 = 0, addLv2 = 0, ratio3 = 0, addLv3 = 0 });
        }

        this.difficultyWaveStepsCache = list;
        return this.difficultyWaveStepsCache;
    }

    public int GetDifficultyWaveStepCount()
    {
        return this.GetDifficultyWaveSteps().Count;
    }

    public int GetDifficultyWaveIndex()
    {
        if (this.vo == null) return 0;
        int len = this.GetDifficultyWaveSteps().Count;
        int idx = this.vo.DifficultyWaveIndex;
        if (len <= 0) return 0;
        if (idx < 0) idx = 0;
        return idx % len;
    }

    public DifficultyWaveStepRef GetCurrentDifficultyWaveStep()
    {
        List<DifficultyWaveStepRef> steps = this.GetDifficultyWaveSteps();
        if (steps == null || steps.Count == 0) return null;
        int idx = this.GetDifficultyWaveIndex();
        if (idx < 0) idx = 0;
        if (idx >= steps.Count) idx = idx % steps.Count;
        return steps[idx];
    }

    public DifficultyWaveStepRef GetNextDifficultyWaveStep()
    {
        List<DifficultyWaveStepRef> steps = this.GetDifficultyWaveSteps();
        if (steps == null || steps.Count == 0) return null;
        int len = steps.Count;
        int idx = this.GetDifficultyWaveIndex();
        return steps[(idx + 1) % len];
    }

    public string GetDifficultyWaveRuleSummary(DifficultyWaveStepRef step)
    {
        if (step == null) return "双方一致";
        List<string> parts = new List<string>(3);
        AppendRulePart(parts, step.ratio1, step.addLv1);
        AppendRulePart(parts, step.ratio2, step.addLv2);
        AppendRulePart(parts, step.ratio3, step.addLv3);
        if (parts.Count == 0) return "双方一致";
        return string.Join("，", parts);
    }

    private static void AppendRulePart(List<string> parts, int ratioPermille, int addLv)
    {
        if (parts == null) return;
        if (addLv == 0) return;
        if (ratioPermille <= 0) return;
        if (ratioPermille > 1000) ratioPermille = 1000;
        int pct = Mathf.RoundToInt(ratioPermille / 10f);
        if (pct <= 0) return;
        string sign = addLv > 0 ? "+" : "";
        parts.Add($"{pct}%{sign}{addLv}级");
    }

    public string GetCurrentDifficultyWaveRuleSummary()
    {
        return this.GetDifficultyWaveRuleSummary(this.GetCurrentDifficultyWaveStep());
    }

    public string GetNextDifficultyWaveRuleSummary()
    {
        return this.GetDifficultyWaveRuleSummary(this.GetNextDifficultyWaveStep());
    }

    /// <summary>
    /// 完整对局结束（胜/负）后推进一次难度索引；主动退出不应调用。
    /// </summary>
    public void AdvanceDifficultyWaveAfterMatch()
    {
        if (this.vo == null) return;
        int len = this.GetDifficultyWaveSteps().Count;
        if (len <= 0) return;
        int idx = this.vo.DifficultyWaveIndex;
        if (idx < 0) idx = 0;
        idx = (idx + 1) % len;
        this.vo.DifficultyWaveIndex = idx;
    }

    public void ResetDifficultyWaveToEasy()
    {
        if (this.vo == null) return;
        this.vo.DifficultyWaveIndex = 0;
    }
    public override void Init()
    {
        base.Init();

        this.vo = GameData.Instance.playerVO;
        this.data = new PlayerData();

        this.moneyTypeToKey = new Dictionary<EPlayerResourseType, string>();
        this.moneyTypeToKey[EPlayerResourseType.Gold] = "Money";

        this.moneyTypeToName = new Dictionary<EPlayerResourseType, string>();
        this.moneyTypeToName[EPlayerResourseType.Gold] = "金币";

        this.moneyKeyToType = new Dictionary<string, EPlayerResourseType>();
        this.moneyKeyToType["Money"] = EPlayerResourseType.Gold;

        this.globalRefs = RefMgr.Instance.GetGlobalRefs();

        // this.vo.Depth = 0;

        PlayerRedMgr.Instance.Init();
        // EquipMgr.Instance.Init();
        // PropMgr.Instance.Init();
    }
    /// <summary>
    /// 
    /// </summary>
    public override void InitData()
    {
        base.InitData();
        // EquipMgr.Instance.InitData();

        // this.vo.Depth = 0;
        // if (this.vo.Depth == 0)
        //     this.vo.Depth = PlaceMgr.Instance.GetPlaceRefByDepth().openDepth;
        // this.data.currDepth = this.vo.Depth;
        // this.data.currPlaceRef = this.data.defaultPlaceRef = PlaceMgr.Instance.GetPlaceRefByDepth(this.vo.Depth);
        // this.data.orDefault = true;

        TimeManager.Instance.Loop(1, int.MaxValue, this.AddGameTime);
        TimeManager.Instance.Loop(60, int.MaxValue, this.OnUpdateTime);

        // 初始化段位碎片开放记录，为首次直发/老存档补发去重提供基线。
        // SoliderMgr 可能比 PlayerMgr 晚初始化，使用短轮询兜底确保最终能初始化成功。
        TimeManager.Instance.Loop(1, 10, this.TryInitDefaultUnlockedFragments);

        Debug.Log("游戏时长:" + DateUtils.GetTimeStrByNum(this.vo.GameTime, 3));
        // PropMgr.Instance.InitData();
    }

    #region 段位碎片开放记录（首次直发/老存档补发去重）

    /// <summary>
    /// 尝试初始化“默认已解锁碎片池”（仅在未屏蔽碎片解锁系统时生效）。
    /// - 若已有存档或 SoliderMgr 尚未就绪，则会安全返回，可重复调用。
    /// </summary>
    public void TryInitDefaultUnlockedFragments()
    {
        if (this.ForceAllFragmentsUnlocked)
        {
            return;
        }
        this.EnsureDefaultUnlockedFragments();
    }

    /// <summary>
    /// 确保新号的默认段位碎片开放记录已初始化：默认记录 = 默认已解锁兵种对应的碎片(itemId)。
    /// 注意：此记录仅用于段位首次直发/老存档补发去重；随机碎片池以角色真实解锁状态为准。
    /// </summary>
    private void EnsureDefaultUnlockedFragments()
    {
        // 已有存档则不覆盖
        if (this.vo == null || !string.IsNullOrEmpty(this.vo.UnlockedFragmentList))
        {
            return;
        }

        // SoliderMgr 可能尚未初始化完成，这里允许稍后再次触发
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
        {
            return;
        }

        HashSet<int> set = new HashSet<int>();
        foreach (var itemData in SoliderMgr.Instance.data.itemDatas.Values)
        {
            if (itemData == null) continue;
            if (!itemData.IsUnlock()) continue;
            if (itemData.itemId <= 0) continue;
            set.Add(itemData.itemId);
        }

        this.vo.UnlockedFragmentList = SerializeIntSet(set);
        this.unlockedFragmentCache = set;
        this.unlockedFragmentCacheRaw = this.vo.UnlockedFragmentList;
    }

    private static string SerializeIntSet(HashSet<int> set)
    {
        if (set == null || set.Count == 0) return "";
        // 不依赖 Linq，保证稳定输出
        List<int> list = new List<int>(set);
        list.Sort();
        string s = "";
        for (int i = 0; i < list.Count; i++)
        {
            s += list[i].ToString() + ",";
        }
        return s;
    }

    private static HashSet<int> ParseIntSet(string raw)
    {
        HashSet<int> set = new HashSet<int>();
        if (string.IsNullOrEmpty(raw)) return set;
        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i];
            if (string.IsNullOrEmpty(p)) continue;
            int v;
            if (int.TryParse(p, out v) && v > 0)
            {
                set.Add(v);
            }
        }
        return set;
    }

    public HashSet<int> GetUnlockedFragmentIds()
    {
        // 碎片解锁系统屏蔽：直接返回“全碎片池”
        if (this.ForceAllFragmentsUnlocked)
        {
            HashSet<int> setAll = new HashSet<int>();
            Dictionary<int, SoliderRef> soliderRefs = RefMgr.Instance.GetSoliderRefs();
            foreach (var soliderRef in soliderRefs.Values)
            {
                // 过滤怪物（约定：soliderType>2000 为怪物）
                if (soliderRef.soliderType > 2000) continue;
                if (soliderRef.itemId <= 0) continue;
                setAll.Add(soliderRef.itemId);
            }
            return setAll;
        }

        // 未屏蔽：使用历史“碎片解锁列表”缓存
        this.EnsureDefaultUnlockedFragments();
        string raw = this.vo != null ? (this.vo.UnlockedFragmentList ?? "") : "";
        if (this.unlockedFragmentCache == null || this.unlockedFragmentCacheRaw != raw)
        {
            this.unlockedFragmentCache = ParseIntSet(raw);
            this.unlockedFragmentCacheRaw = raw;
        }
        return this.unlockedFragmentCache;
    }

    /// <summary>
    /// 所有“随机角色碎片”入口的唯一候选池：只返回当前真实已解锁角色对应的碎片道具 id。
    /// 不使用 UnlockedFragmentList，因为该列表表示段位直发资格，不等于角色已解锁。
    /// </summary>
    public int[] GetUnlockedCharacterFragmentIdArray()
    {
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
        {
            return new int[0];
        }

        return BuildUnlockedCharacterFragmentIdArray(SoliderMgr.Instance.data.itemDatas.Values);
    }

    /// <summary>
    /// 每日特惠英雄碎片专用池：只返回真实已解锁且 <see cref="SoliderRef.isHero"/> 为 true 的英雄碎片。
    /// 普通兵同样属于“已解锁角色”，但不可进入该商业化入口。
    /// </summary>
    public int[] GetUnlockedHeroFragmentIdArray()
    {
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
        {
            return new int[0];
        }

        return BuildUnlockedHeroFragmentIdArray(SoliderMgr.Instance.data.itemDatas.Values);
    }

    /// <summary>
    /// 战斗结算专用碎片池：真实已解锁角色，以及三个可通过对局碎片解锁的特殊兵种。
    /// 商城、礼包等通用随机入口不得使用此池。
    /// </summary>
    public int[] GetBattleEligibleCharacterFragmentIdArray()
    {
        if (SoliderMgr.Instance == null || SoliderMgr.Instance.data == null || SoliderMgr.Instance.data.itemDatas == null)
        {
            return new int[0];
        }

        return BuildBattleEligibleCharacterFragmentIdArray(SoliderMgr.Instance.data.itemDatas.Values);
    }

    /// <summary>
    /// 纯池构建逻辑，便于在不启动整套管理器的情况下做回归验证。
    /// </summary>
    public static int[] BuildUnlockedCharacterFragmentIdArray(IEnumerable<MainSoliderItemData> itemDatas)
    {
        if (itemDatas == null) return new int[0];

        HashSet<int> set = new HashSet<int>();
        foreach (MainSoliderItemData itemData in itemDatas)
        {
            if (itemData == null || itemData.currRef == null) continue;
            if (!itemData.IsUnlock()) continue;
            if (itemData.itemId <= 0) continue;
            set.Add(itemData.itemId);
        }

        if (set.Count == 0) return new int[0];
        List<int> sorted = new List<int>(set);
        sorted.Sort();
        return sorted.ToArray();
    }

    /// <summary>纯英雄候选池构建逻辑，供每日英雄碎片入口和回归测试使用。</summary>
    public static int[] BuildUnlockedHeroFragmentIdArray(IEnumerable<MainSoliderItemData> itemDatas)
    {
        if (itemDatas == null) return new int[0];

        HashSet<int> set = new HashSet<int>();
        foreach (MainSoliderItemData itemData in itemDatas)
        {
            if (itemData == null || itemData.currRef == null) continue;
            if (!itemData.currRef.isHero || !itemData.IsUnlock()) continue;
            if (itemData.itemId <= 0) continue;
            set.Add(itemData.itemId);
        }

        if (set.Count == 0) return new int[0];
        List<int> sorted = new List<int>(set);
        sorted.Sort();
        return sorted.ToArray();
    }

    public static int[] BuildBattleEligibleCharacterFragmentIdArray(IEnumerable<MainSoliderItemData> itemDatas)
    {
        if (itemDatas == null) return new int[0];

        HashSet<int> set = new HashSet<int>();
        foreach (MainSoliderItemData itemData in itemDatas)
        {
            if (itemData == null || itemData.currRef == null) continue;
            if (!itemData.IsUnlock() && !IsBattleFragmentExceptionType(itemData.type)) continue;
            if (itemData.itemId > 0) set.Add(itemData.itemId);
        }

        List<int> sorted = new List<int>(set);
        sorted.Sort();
        return sorted.ToArray();
    }

    public static bool IsBattleFragmentExceptionType(int soliderType)
    {
        return soliderType == 1018 || soliderType == 1022 || soliderType == 1023;
    }

    public bool IsUnlockedCharacterFragment(int itemId)
    {
        if (itemId <= 0) return false;
        int[] pool = this.GetUnlockedCharacterFragmentIdArray();
        return System.Array.BinarySearch(pool, itemId) >= 0;
    }

    public bool IsUnlockedHeroFragment(int itemId)
    {
        if (itemId <= 0) return false;
        int[] pool = this.GetUnlockedHeroFragmentIdArray();
        return System.Array.BinarySearch(pool, itemId) >= 0;
    }

    public int[] GetUnlockedFragmentIdArray()
    {
        HashSet<int> set = this.GetUnlockedFragmentIds();
        if (set == null || set.Count == 0) return new int[0];
        int[] arr = new int[set.Count];
        int idx = 0;
        foreach (var v in set)
        {
            arr[idx++] = v;
        }
        return arr;
    }

    public bool IsFragmentUnlocked(int itemId)
    {
        if (itemId <= 0) return false;
        if (this.ForceAllFragmentsUnlocked) return true;
        return this.GetUnlockedFragmentIds().Contains(itemId);
    }

    /// <summary>
    /// 记录一个段位碎片已开放，用于首次直发与老存档补发去重。
    /// </summary>
    public void UnlockFragment(int itemId)
    {
        if (itemId <= 0 || this.vo == null) return;
        // 历史兼容开关启用时，不再落盘段位碎片开放记录。
        if (this.ForceAllFragmentsUnlocked)
        {
            return;
        }

        HashSet<int> set = this.GetUnlockedFragmentIds();
        if (set.Add(itemId))
        {
            this.vo.UnlockedFragmentList = SerializeIntSet(set);
            this.unlockedFragmentCacheRaw = this.vo.UnlockedFragmentList;
        }
    }

    #endregion
    /// <summary>
    /// 
    /// </summary>
    private void OnUpdateTime()
    {
        GameLog.Log("更新时间");
        this.vo.OfflineTime = DateUtils.GetCurrTicks().ToString();
    }
    /// <summary>
    /// 
    /// </summary>
    private void AddGameTime()
    {
        this.vo.GameTime++;
        // this.ChangeGameTime();
        // int val = PlaceMgr.Instance.data.allPlaceFishPara;
        // this.UpdataMoney(val);
    }
    public int GetGlobalVal(int id)
    {
        return this.globalRefs[id].para;
    }

    /// <summary>
    /// 
    /// </summary>
    public int GetResourseVal(EPlayerResourseType type)
    {
        int val = 0;
        if (type == EPlayerResourseType.Gold)
        {
            // this.UpdataMoney(val);
            val = this.vo.Money;
        }
        return val;
    }
    /// <summary>
    /// 
    /// </summary>
    public void UpdataMoney(int val)
    {
        if (this.vo.Money + val > 0)
        {
            this.vo.Money += val;
        }
        else
        {
            this.vo.Money = 0;
        }
        // if (this.ChangeMoney != null)
        this.ChangeMoney?.Invoke();

        // PlayerRedMgr.Instance.OnChangeMoneyRed();
        // EventMgr.Dispatcher(GameEventType.ChangeMoney);
        if (val > 0)
        {
            // TaskMgr.Instance.MoneyAdd(EPlayerResourseType.Money, val);
        }
    }

    /// <summary>
    /// 修改钻石，并触发货币刷新事件（MoneyHead 依赖 ChangeMoney 同步刷新金币/钻石）。
    /// </summary>
    public void ChangeDiamond(int val)
    {
        if (this.vo == null)
        {
            return;
        }
        int next = this.vo.Diamond + val;
        if (next < 0) next = 0;
        this.vo.Diamond = next;
        this.ChangeMoney?.Invoke();
    }
    public void OnChangeMoney(int val)
    {
        if (this.vo.Money + val > 0)
        {
            this.vo.Money += val;
        }
        else
        {
            this.vo.Money = 0;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMoney()
    {
        this.ChangeMoney?.Invoke();
    }
    // public void OnChangeMoneyByType(string key, int val)
    // {

    //     bool pi = this.vo.ContainProperty(key);
    //     if (!pi)
    //     {
    //         Debug.LogWarning("不存在属性" + key);
    //         return;
    //     }
    //     // SerializeLibrary.SetObjectPropertyValueByInt<PlayerVO>(this.playerVO, key, val);
    //     SerializeLibrary.SetObjectPropertyValueByInt<PlayerVO>(this.vo, key, val);
    //     // EventMgr.Dispatcher(GameEventType.ChangeMoney);
    //     if (val > 0)
    //     {
    //         // TaskMgr.Instance.MoneyAdd(this.moneyKeyToType[key], val);
    //     }
    //     this.ChangeMoney();
    // }
    // public void OnChangeMoneyByType(int type, int val, bool orPrompt = false)
    // {
    //     if (type == 0)
    //     {
    //         return;
    //     }
    //     EPlayerResourseType key = (EPlayerResourseType)(type);
    //     this.OnChangeMoneyByType(key, val, orPrompt);
    // }
    // public void OnChangeMoneyByType(EPlayerResourseType type, int val, bool orPrompt = false)
    // {
    //     if (type == EPlayerResourseType.Gold)
    //     {
    //         if (this.vo.Money + val > 0)
    //         {
    //             this.vo.Money += val;
    //         }
    //         else
    //         {
    //             this.vo.Money = 0;
    //         }
    //     }
    //     else if (type == EPlayerResourseType.Dimond)
    //     {
    //         if (this.vo.Diamond + val > 0)
    //         {
    //             this.vo.Diamond += val;
    //         }
    //         else
    //         {
    //             this.vo.Diamond = 0;
    //         }
    //     }

    //     if (this.ChangeMoney != null)
    //         this.ChangeMoney();

    //     if (orPrompt)
    //     {
    //         string name = this.moneyTypeToName[type];
    //         PromptMgr.Instance.ShowRollPrompt(name + "+" + NumberUtils.FormatNumber(val));
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // public string GetResNameByType(EPlayerResourseType type)
    // {
    //     return this.moneyTypeToName[type];
    // }
    /// <summary>
    /// 
    /// </summary>
    // public string GetResUrlByType(EPlayerResourseType resType)
    // {
    //     string url = "GUI/Sea/icon_05";
    //     if (resType == EPlayerResourseType.Gold)
    //     {
    //         // url = "GUI/Icon/money";
    //         url = "GUI/Sea/icon_05";
    //     }
    //     else if (resType == EPlayerResourseType.Soil)
    //     {
    //         url = "GUI/Icon/soil";
    //     }
    //     else if (resType == EPlayerResourseType.Metal)
    //     {
    //         url = "GUI/Icon/iron";
    //     }
    //     else if (resType == EPlayerResourseType.Food)
    //     {
    //         url = "GUI/Icon/food";
    //     }
    //     else if (resType == EPlayerResourseType.Coral)
    //     {
    //         url = "GUI/Icon/zawu1";
    //     }
    //     return url;
    // }

    public int GetValBuyKey(string key)
    {
        bool pi = this.vo.ContainProperty(key);
        if (!pi)
        {
            Debug.LogWarning("不存在属性" + key);
            return 0;
        }

        int val = int.Parse(SerializeLibrary.GetObjectPropertyValue<PlayerVO>(this.vo, key));
        return val;
    }
    public int GetValBuyType(EPlayerResourseType type)
    {
        string key;
        if (this.moneyTypeToKey.ContainsKey(type))
        {
            key = this.moneyTypeToKey[type];
        }
        else
        {
            key = type.ToString();
        }
        bool pi = this.vo.ContainProperty(key);
        if (!pi)
        {
            Debug.LogWarning("不存在属性" + key);
            return 0;
        }
        int val = int.Parse(SerializeLibrary.GetObjectPropertyValue<PlayerVO>(this.vo, key));
        return val;
    }
    public bool HasMoney(int val, bool orPrompt = true)
    {
        int currVal = this.vo.Money;
        if (currVal >= val)
        {
            return true;
        }
        if (orPrompt)
        {
            PromptMgr.Instance.ShowRollPrompt("金币不足");
        }
        return false;
    }

    public bool HasValBuyType(EPlayerResourseType type, int val, bool orPrompt = true)
    {
        int currVal;
        if (type == EPlayerResourseType.Gold)
        {
            currVal = this.vo.Money;
        }
        else
        {
            currVal = this.GetValBuyType(type);
        }
        if (currVal >= val)
        {
            return true;
        }
        if (orPrompt)
        {
            PromptMgr.Instance.ShowRollPrompt("金币不足");
        }
        return false;
    }
    public bool HasValBuyKey(string key, int val)
    {
        int currVal = this.GetValBuyKey(key);
        if (currVal >= val)
        {
            return true;
        }
        return false;
    }
    /// <summary>
    /// 是否是自己
    /// </summary>
    public bool IsMy(string id)
    {
        return GDeviceUtils.GetDeviceUniqueIdentifier() == id;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeScore(int val)
    {
        int score = this.vo.Score + val;
        if (score < 0)
        {
            score = 0;
        }
        this.vo.Score = score;
        // this.ChangeScore?.Invoke();
    }
    public void OnChangeScore()
    {
        this.ChangeScore?.Invoke();
    }
}
