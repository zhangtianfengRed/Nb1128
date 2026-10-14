using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2024-10-11 22:44
/// </summary>
public class LevelMgr : BaseMgr<LevelMgr>, IMgr
{
    //
    public LevelData data;
    public LevelVO vo;

    private Dictionary<int, LevelRef> levelRefs;
    private Dictionary<int, LevelRef> levelRefByLvs;
    private Dictionary<int, LevelRef> lastLevelRefs;
    // Strategy（手动关卡方案）缓存
    private Dictionary<int, StrategyRef> strategyRefs;
    public event System.Action<LevelTreasureItemData> ReceiveTreasure;//领取宝箱

    public override void Init()
    {
        base.Init();
        this.data = new LevelData();
        this.vo = GameData.Instance.levelVO;

        this.levelRefByLvs = new Dictionary<int, LevelRef>();
        this.lastLevelRefs = new Dictionary<int, LevelRef>();
        this.levelRefs = RefMgr.Instance.GetLevelRefs();
        this.strategyRefs = RefMgr.Instance.GetStrategyRefs();
        int point = 0;
        foreach (var item in this.levelRefs.Values)
        {
            item.currPoint = item.point - point; ;
            point = item.point;
            //     item.strategyTeamIDs = new int[] {
            //          item.strategyTeamID1, item.strategyTeamID2, item.strategyTeamID3, item.strategyTeamID4, item.strategyTeamID5,
            //         item.strategyTeamID6, item.strategyTeamID7, item.strategyTeamID8, item.strategyTeamID9, item.strategyTeamID10,
            //          item.strategyTeamID11, item.strategyTeamID12, item.strategyTeamID13, item.strategyTeamID14, item.strategyTeamID15,
            //         item.strategyTeamID16, item.strategyTeamID17, item.strategyTeamID18, item.strategyTeamID19, item.strategyTeamID20,
            //          item.strategyTeamID21, item.strategyTeamID22, item.strategyTeamID23, item.strategyTeamID24, item.strategyTeamID25,
            //         item.strategyTeamID26, item.strategyTeamID27, item.strategyTeamID28, item.strategyTeamID29, item.strategyTeamID30,
            //          item.strategyTeamID31, item.strategyTeamID32, item.strategyTeamID33, item.strategyTeamID34, item.strategyTeamID35,
            //         item.strategyTeamID36, item.strategyTeamID37, item.strategyTeamID38, item.strategyTeamID39, item.strategyTeamID40
            //         };

            //     // item.monsters = new int[] {
            //     //     item.monster1, item.monster2, item.monster3, item.monster4, item.monster5,
            //     //     item.monster6, item.monster7, item.monster8, item.monster9, item.monster10,
            //     //     item.monster11, item.monster12, item.monster13, item.monster14, item.monster15,
            //     //     item.monster16, item.monster17, item.monster18, item.monster19, item.monster20
            //     //     };
            //     item.levelBoxs = new int[] { item.levelBox1, item.levelBox2, item.levelBox3 };
            //     item.rewardLevels = new int[] { item.rewardLevel1, item.rewardLevel2, item.rewardLevel3 };

            this.lastLevelRefs[item.nextId] = item;
            this.levelRefByLvs[item.level] = item;
            //     // if (item.monster4 == 0)
            //     // {
            //     //     item.monsters = new int[] { item.monster1, item.monster2, item.monster3 };
            //     //     item.monstertimes = new int[] { item.monster1time, item.monster2time, item.monster3time };
            //     // }
            //     // else if (item.monster3 == 0)
            //     // {
            //     //     item.monsters = new int[] { item.monster1, item.monster2 };
            //     //     item.monstertimes = new int[] { item.monster1time, item.monster2time };
            //     // }
            //     // else if (item.monster2 == 0)
            //     // {
            //     //     item.monsters = new int[] { item.monster1 };
            //     //     item.monstertimes = new int[] { item.monster1time };
            //     // }
            //     // else
            //     // {
            //     //     item.monsters = new int[] { item.monster1, item.monster2, item.monster3, item.monster4 };
            //     //     item.monstertimes = new int[] { item.monster1time, item.monster2time, item.monster3time, item.monster4time };
            //     // }
        }
        if (this.strategyRefs != null)
        {
            foreach (var item in this.strategyRefs.Values)
            {
                if (item == null) continue;
                item.units = this.BuildStrategyUnits(item);
            }
        }
    }
    public override void InitData()
    {
        base.InitData();

        this.data.currLevelRef = this.data.levelRef = this.GetLevelRef(this.vo.LevelId);
        this.InitTreasureData();

        // 进入游戏时检查并解锁碎片
        this.CheckAndUnlockFragmentsOnGameStart();
    }

    /// <summary>
    /// 从存档（LevelVO）重新加载关卡数据，并尽量触发 UI 刷新。
    /// 用途：GM/调试在运行中修改关卡进度后无需重启。
    /// </summary>
    public void ReloadFromVO()
    {
        if (this.vo == null || this.data == null)
        {
            return;
        }

        LevelRef r = null;
        try
        {
            r = this.GetLevelRef(this.vo.LevelId);
        }
        catch
        {
            r = null;
        }

        this.data.currLevelRef = this.data.levelRef = r;

        // 主界面关卡页监听的是 PlayerMgr.ChangeScore，这里用无参刷新触发一次 UI 更新
        if (PlayerMgr.Instance != null)
        {
            PlayerMgr.Instance.OnChangeScore();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTreasureData()
    {
        string listStr = this.vo.LevelTreasureList;
        if (listStr == "")
        {
            return;
        }
        string[] LevelDataStrs = StringUtils.SpriteToString(listStr, ';');
        string[] LevelDatas;
        int[] LevelDataStatess;
        int length = LevelDataStrs.Length - 1;
        int statesLength;
        for (int i = 0; i < length; i++)
        {
            LevelDatas = StringUtils.SpriteToString(LevelDataStrs[i], ':');
            LevelDataStatess = StringUtils.SpriteToInt(LevelDatas[1], ',');
            statesLength = LevelDataStatess.Length - 1;
            this.data.treasureStates[int.Parse(LevelDatas[0])] = new ELevelTreasureState[statesLength];
            for (int j = 0; j < statesLength; j++)
            {
                this.data.treasureStates[int.Parse(LevelDatas[0])][j] = (ELevelTreasureState)LevelDataStatess[j];
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    public LevelRef GetLevelRef(int id)
    {
        if (id == 0)
            return null;
        return this.levelRefs[id];
    }
    public LevelRef GetLevelRefByLevel(int lv)
    {
        if (lv == 0)
            return null;
        return this.levelRefByLvs[lv];
    }

    public bool TryGetLevelRefByLevel(int lv, out LevelRef levelRef)
    {
        levelRef = null;
        if (lv <= 0) return false;
        if (this.levelRefByLvs == null) return false;
        return this.levelRefByLvs.TryGetValue(lv, out levelRef) && levelRef != null;
    }
    public LevelRef GetLastLevelRef(int id)
    {
        if (!this.lastLevelRefs.ContainsKey(id))
        {
            return null;
        }
        return this.lastLevelRefs[id];
    }
    public bool TryGetRandomStrategyRefByScore(int score, out StrategyRef strategyRef)
    {
        strategyRef = null;
        List<StrategyRef> candidates = this.GetStrategyCandidatesByScore(score);
        if (candidates == null || candidates.Count == 0) return false;
        strategyRef = NumberUtils.GetRange(candidates);
        return strategyRef != null;
    }

    /// <summary>
    /// 仅按 Strategy 的 scoreMin/scoreMax 区间筛选（point 方案已废弃）。
    /// </summary>
    public List<StrategyRef> GetStrategyCandidatesByScore(int score)
    {
        List<StrategyRef> result = new List<StrategyRef>();
        if (this.strategyRefs == null || this.strategyRefs.Count == 0) return result;

        foreach (var item in this.strategyRefs.Values)
        {
            if (item == null) continue;
            if (this.IsScoreInStrategyRange(item, score))
            {
                result.Add(item);
            }
        }
        return result;
    }

    private bool IsScoreInStrategyRange(StrategyRef strategyRef, int score)
    {
        if (strategyRef == null) return false;
        bool hasRange = strategyRef.scoreMin > 0 || strategyRef.scoreMax > 0;
        if (!hasRange) return false;

        int min = strategyRef.scoreMin;
        if (min < 0) min = 0;
        int max = strategyRef.scoreMax;
        if (score < min) return false;
        // 与 Level 进度阈值语义保持一致：下限闭区间、上限开区间 [min, max)
        if (max > 0 && score >= max) return false;
        return true;
    }

    private int[] BuildStrategyUnits(StrategyRef strategyRef)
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
    /// <summary>
    /// 
    /// </summary>
    public int GetPassLevelLv()
    {
        int level;
        if (LevelMgr.Instance.vo.PassLevelId != 0)
        {
            level = LevelMgr.Instance.GetLevelRef(LevelMgr.Instance.vo.PassLevelId).level;
        }
        else
        {
            level = 0;
        }
        return level;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnNextLevel(int id)
    {
        if (id != this.data.levelRef.id)
        {
            return;
        }

        // 记录本次通过的关卡引用（通关奖励/解锁碎片使用）
        LevelRef passedLevelRef = this.data.levelRef;
        
        // 保存更新前的PassLevelId，用于判断是否是首次达到该段位
        int previousPassLevelId = this.vo.PassLevelId;
        int previousPassLevel = 0;
        if (previousPassLevelId > 0)
        {
            try
            {
                LevelRef previousLevelRef = this.GetLevelRef(previousPassLevelId);
                if (previousLevelRef != null)
                {
                    previousPassLevel = previousLevelRef.level;
                }
            }
            catch { }
        }

        this.vo.PassLevelId = passedLevelRef.id;

        // 通关时记录该段位碎片已开放，用于首次直发与老存档补发去重。
        // 随机碎片池不读取此记录，而是以角色真实解锁状态为准。
        // 注意：部分 IDE/静态分析环境可能拿不到完整的 Ref 字段定义，这里用反射做兜底，保证编译稳定。
        int unlockFragmentId = GetUnlockFragmentId(passedLevelRef);
        if (unlockFragmentId > 0)
        {
            UnlockFragmentSafe(unlockFragmentId);
        }

        // this.OnChangeTreasureState(this.data.levelRef.level);
        if (passedLevelRef.nextId == 0)
        {
            return;
        }
        this.vo.LevelStep -= passedLevelRef.currPoint;
        this.data.isFirstLevelId = id;
        this.data.isFirstLevel = true;
        SDKMgr.Instance.sdk.OnGameFinished(true, this.vo.LevelStep, passedLevelRef.level);

        // 上报：成功通过关卡x（固定事件名，添加level和levelID参数）
        if (DataReportMgr.Instance != null)
        {
            var levelProps = new Dictionary<string, object>
            {
                { "level", passedLevelRef.level },
                { "levelID", passedLevelRef.id.ToString() }
            };
            DataReportMgr.Instance.TrackEvent("level_x", levelProps);
            DataReportMgr.Instance.TrackEvent("pass_level_x", levelProps);
        }
        
        // 上报：首次达到x段位（固定事件名，添加段位名称参数）
        // 如果当前关卡等级大于之前通过的关卡等级，说明是首次达到该段位
        if (passedLevelRef.level > previousPassLevel && DataReportMgr.Instance != null)
        {
            // 使用scoreName作为段位名称，如果没有则使用"段位{level}"
            string divisionName = !string.IsNullOrEmpty(passedLevelRef.scoreName) 
                ? passedLevelRef.scoreName 
                : $"段位{passedLevelRef.level}";
            var divisionProps = new Dictionary<string, object>
            {
                { "divisionName", divisionName }
            };
            DataReportMgr.Instance.TrackEvent("division_x", divisionProps);
        }

        this.data.levelRef = this.GetLevelRef(passedLevelRef.nextId);
        this.vo.LevelId = this.data.levelRef.id;
        // if (id != 0)
        //     this.data.currLevelRef = this.GetLevelRef(this.data.currLevelRef.nextId);//
        // this.data.currLevelRef = this.data.levelRef;
    }
    // public void OnChangeLevelStep(int id, int val)
    // {
    //     if (id != this.data.levelRef.id)
    //     {
    //         return;
    //     }
    //     if (val > this.vo.LevelStep)
    //     {
    //         this.vo.LevelStep = val;
    //         // this.OnChangeTreasureState(this.data.levelRef.level, val);
    //         SDKMgr.Instance.sdk.OnGameFinished(false, val, this.data.levelRef.level);
    //     }
    // }
    // public void OnChangeLevelStep(int id, int val)
    // {
    //     PlayerMgr.Instance.OnChangeScore(val);
    //     this.vo.LevelStep += val;
    //     if (this.vo.LevelStep >= this.data.levelRef.currPoint)
    //     {
    //         this.OnNextLevel(id);
    //     }
    //     else
    //     {
    //         SDKMgr.Instance.sdk.OnGameFinished(false, this.vo.LevelStep, this.data.levelRef.level);
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    public bool IsUpLv(int val)
    {
        if (this.vo.LevelStep + val >= this.data.levelRef.currPoint)
        {
            return true;
        }
        return false;
    }
    public void OnChangeLevelStep(int val)
    {
        if (val == 0) return;
        if (this.vo.LevelStep + val < 0)
        {
            val = -this.vo.LevelStep;
        }
        PlayerMgr.Instance.OnChangeScore(val);
        this.vo.LevelStep += val;
        if (this.vo.LevelStep >= this.data.levelRef.currPoint)
        {
            this.OnNextLevel(this.data.levelRef.id);
        }
        else
        {
            SDKMgr.Instance.sdk.OnGameFinished(val > 0, this.vo.LevelStep, this.data.levelRef.level);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    // public void OnAddLevelStep()
    // {
    //     this.data.currLevelStep++;
    //     if (this.data.currLevelStep > this.data.currLevelMaxStep)
    //     {
    //         this.data.currLevelMaxStep = this.data.currLevelStep;
    //     }
    // }
    public bool IsPass(LevelRef levelRef)
    {
        return levelRef.id <= this.vo.PassLevelId;
    }
    /// <summary>
    /// 是否开放
    /// </summary>
    public bool IsOpen(LevelRef levelRef)
    {
        return levelRef.id <= this.data.levelRef.id;
    }
    public bool IsCurrLevel(LevelRef levelRef)
    {
        return levelRef.id == this.data.levelRef.id;
    }
    /// <summary>
    /// 是否是首通
    /// </summary>
    public bool IsFirstPass(int id)
    {
        return this.data.isFirstLevelId == id;
    }
    public void OnResetFirstPass()
    {
        this.data.isFirstLevelId = 0;
        this.data.isFirstLevel = false;
    }

    private static System.Reflection.FieldInfo _unlockFragmentIdField;
    private static int GetUnlockFragmentId(LevelRef levelRef)
    {
        if (levelRef == null) return 0;
        try
        {
            if (_unlockFragmentIdField == null)
            {
                _unlockFragmentIdField = typeof(LevelRef).GetField("unlockFragmentId");
            }
            if (_unlockFragmentIdField == null) return 0;
            object v = _unlockFragmentIdField.GetValue(levelRef);
            return v is int i ? i : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static System.Reflection.MethodInfo _unlockFragmentMethod;
    private static void UnlockFragmentSafe(int itemId)
    {
        if (itemId <= 0) return;
        if (PlayerMgr.Instance == null) return;
        try
        {
            if (_unlockFragmentMethod == null)
            {
                _unlockFragmentMethod = typeof(PlayerMgr).GetMethod("UnlockFragment", new[] { typeof(int) });
            }
            _unlockFragmentMethod?.Invoke(PlayerMgr.Instance, new object[] { itemId });
        }
        catch
        {
            // ignore
        }
    }

    /// <summary>
    /// 进入游戏时检查并解锁碎片：检查当前段位前所有level对应的碎片解锁是否已经解锁，如果没有则解锁并发放对应的奖励
    /// </summary>
    private void CheckAndUnlockFragmentsOnGameStart()
    {
        if (this.data == null || this.data.levelRef == null || PlayerMgr.Instance == null)
        {
            return;
        }

        // 老账号补发应以“已通关进度(PassLevelId)”为准，而不是“当前关卡(LevelId)”。
        // 否则当玩家停在首关未通关时，也可能因为 currentLevel=1 被错误补发首关解锁奖励。
        int passedLevel = 0;
        if (this.vo != null && this.vo.PassLevelId > 0)
        {
            try
            {
                LevelRef passLevelRef = this.GetLevelRef(this.vo.PassLevelId);
                if (passLevelRef != null)
                {
                    passedLevel = passLevelRef.level;
                }
            }
            catch
            {
                passedLevel = 0;
            }
        }

        if (passedLevel <= 0)
        {
            return;
        }

        // 收集需要解锁的碎片和对应的奖励
        List<FragmentUnlockInfo> unlockInfos = new List<FragmentUnlockInfo>();
        
        foreach (var levelRef in this.levelRefs.Values)
        {
            if (levelRef == null || levelRef.level <= 0 || levelRef.level > passedLevel)
            {
                continue;
            }

            int unlockFragmentId = GetUnlockFragmentId(levelRef);
            if (unlockFragmentId <= 0)
            {
                continue;
            }

            // 检查是否已解锁
            if (!PlayerMgr.Instance.IsFragmentUnlocked(unlockFragmentId))
            {
                // 解锁碎片
                UnlockFragmentSafe(unlockFragmentId);

                // 收集奖励信息
                int passRewardItemId = 0;
                int passRewardNum = 0;
                try
                {
                    var passRewardItemIdField = typeof(LevelRef).GetField("passRewardItemId");
                    var passRewardNumField = typeof(LevelRef).GetField("passRewardNum");
                    if (passRewardItemIdField != null && passRewardNumField != null)
                    {
                        object itemIdObj = passRewardItemIdField.GetValue(levelRef);
                        object numObj = passRewardNumField.GetValue(levelRef);
                        passRewardItemId = itemIdObj is int i ? i : 0;
                        passRewardNum = numObj is int n ? n : 0;
                    }
                }
                catch
                {
                    // ignore
                }

                if (passRewardItemId > 0 && passRewardNum > 0)
                {
                    unlockInfos.Add(new FragmentUnlockInfo
                    {
                        fragmentId = unlockFragmentId,
                        rewardItemId = passRewardItemId,
                        rewardNum = passRewardNum,
                        level = levelRef.level
                    });
                }
            }
        }

        // 如果有需要发放的奖励，静默发放（不弹窗）
        if (unlockInfos.Count > 0)
        {
            // 汇总所有奖励
            Dictionary<int, int> rewardMap = new Dictionary<int, int>();
            foreach (var info in unlockInfos)
            {
                if (rewardMap.ContainsKey(info.rewardItemId))
                {
                    rewardMap[info.rewardItemId] += info.rewardNum;
                }
                else
                {
                    rewardMap[info.rewardItemId] = info.rewardNum;
                }
            }

            // 静默发放奖励（不弹窗）
            foreach (var kv in rewardMap)
            {
                if (kv.Key > 0 && kv.Value > 0)
                {
                    PropMgr.Instance.OnChangeItemNum(kv.Key, kv.Value);
                }
            }
        }
    }

    /// <summary>
    /// 碎片解锁信息
    /// </summary>
    private class FragmentUnlockInfo
    {
        public int fragmentId;
        public int rewardItemId;
        public int rewardNum;
        public int level;
    }

}
