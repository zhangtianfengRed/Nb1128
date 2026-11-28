using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-08-18 12:30
/// </summary>
public class FightMgr : BaseMgr<FightMgr>, IMgr
{
    public MapData data;
    public RoundSkillMgr roundSkillMgr;
    public BaseCollisionalMgr currCollMgr;
    public CollisionalMgr collisionalMgr;
    // public ObstacleCollisionalMgr obstacleCollisionalMgr;
    public EnemyMgr enemyMgr;
    public SkillMgr skillMgr;
    public BuffMgr buffMgr;
    public BulletMgr bulletMgr;
    // public ThreeConsumptionsMgr threeConsumptionsMgr;
    // public CompoundMgr compoundMgr;
    public FightStatisticsMgr fightStatisticsMgr;
    public DrumMgr drumMgr;
    public AffixMgr affixMgr;
    public readonly FinalStarSkillRuntime finalStarSkills = new FinalStarSkillRuntime();

    // 难度波动循环：本局是否已推进过（防止胜负判定被重复触发导致推进多次）
    private bool difficultyWaveAdvancedThisMatch = false;

    public event System.Action StartFight;//
    public event System.Action EndFight;//
    // public event System.Action FailFight;//战斗失败
    // public event System.Action ChangeLvHp;//
    // public event System.Action<Vector2> ChangeJoyStick;// 抬起
    // public event System.Action EnterLevelStep;//进入关卡-小节点
    // public event System.Action EnterLevel;//进入关卡
    public event System.Action<bool> EnterLevelResult;//进入关卡结果
    // public event System.Action StartNextLevelStep;//开始关卡下一节
    // public event System.Action StopNextLevelStep;//结束本节关卡
    // public event System.Action LevelStepStart;//开始关卡
    public event System.Action LevelStepEnd;//
    public event System.Action StartAttack;//开始攻击
    public event System.Action StopAttack;//暂停攻击
    public event System.Action StartArrange;//开始准备
    public event System.Action StopArrange;//结束准备
    public event System.Action GarbageTimeTriggered;//进入垃圾时间（首次开始攻打基地）

    private TimeManager fightCheckTimerOwner;
    private GameObject fightCheckSceneContainer;

    private bool hasGarbageTimeTriggered;

    public bool HasGarbageTimeTriggered => this.hasGarbageTimeTriggered;

    public override void Init()
    {
        base.Init();

        this.data = new MapData();
        this.roundSkillMgr = new RoundSkillMgr();
        this.roundSkillMgr.data = this.data;


        // this.obstacleCollisionalMgr = new ObstacleCollisionalMgr();
        // this.obstacleCollisionalMgr.data = data;

        this.enemyMgr = EnemyMgr.Instance;
        this.enemyMgr.Init();
        this.enemyMgr.data = data;

        this.collisionalMgr = new CollisionalMgr();
        this.collisionalMgr.data = data;

        this.skillMgr = SkillMgr.Instance;
        this.skillMgr.Init();
        this.skillMgr.data = data;
        this.buffMgr = BuffMgr.Instance;
        this.buffMgr.Init();
        this.buffMgr.data = data;

        this.bulletMgr = BulletMgr.Instance;
        this.bulletMgr.Init();
        this.bulletMgr.data = data;

        this.fightStatisticsMgr = FightStatisticsMgr.Instance;
        this.fightStatisticsMgr.Init();
        this.fightStatisticsMgr.data = data;

        this.drumMgr = DrumMgr.Instance;
        this.drumMgr.Init();
        this.drumMgr.data = data;

        this.affixMgr = AffixMgr.Instance;
        this.affixMgr.Init();
        this.affixMgr.data = data;

        FightBgMgr.Instance.Init();
        FightBgMgr.Instance.data = data;

        FightUIMgr.Instance.Init();
        FightUIMgr.Instance.data = data;

        // this.compoundMgr = CompoundMgr.Instance;
        // this.threeConsumptionsMgr = ThreeConsumptionsMgr.Instance;
        HeroMgr.Instance.Init();
        HeroMgr.Instance.data = data;
    }
    /// <summary>
    /// 
    /// </summary>
    public override void InitData()
    {
        base.InitData();

        HeroMgr.Instance.InitData();
        FightBgMgr.Instance.InitData();

        this.enemyMgr.InitData();

        // this.OnPrepare();
        // this.data.mainCopyData = MainCopyMgr.Instance.data;
    }

    /// <summary>
    /// 
    /// </summary>
    // public void OnAddMeteorite(LivingData data)
    // {
    //     this.AddMeteorite(data);
    // }
    // public void OnRemoveMonster(BaseLiving data)
    // {
    //     this.RemoveMonster(data);
    // }
    /// <summary>
    /// 
    /// </summary>
    public void AddLife(BaseLiving gameObject)
    {
        if (gameObject.Camp == ERoleCamp.A)
        {
            this.data.livingsA.Add(gameObject);
        }
        else
        {
            this.data.livingsB.Add(gameObject);

            // this.enemyMgr.OnChangeMonsterNum();
        }

        // 新单位上场：若本轮已有敲鼓BUFF，补上
        if (this.drumMgr != null && this.drumMgr.IsEnabled())
        {
            this.drumMgr.OnAddLiving(gameObject);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void RemoveLife(BaseLiving gameObject)
    {
        if (gameObject.Camp == ERoleCamp.A)
        {
            this.data.livingsA.Remove(gameObject);
        }
        else
        {
            this.data.livingsB.Remove(gameObject);
            this.OnChangeKillNum();

        }
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeKillNum(int val = 1)
    {
        // this.data.enemyData.currMonsterNum--;
        // this.enemyMgr.OnChangeMonsterNum(-val);
        // this.enemyMgr.OnChangeKillNum(val);
    }
    /// <summary>
    /// 
    /// </summary>
    // public void OnChangeLvHp(int val = -1)
    // {
    //     this.data.enemyData.lvHpVal += val;
    //     if (this.data.enemyData.lvHpVal <= 0)
    //     {
    //         PanelOpen.FightFail();
    //         this.OnEndFight();
    //     }
    //     this.ChangeLvHp();
    // }

    /// <summary>
    /// 准备战斗
    /// </summary>
    public void OnPrepare()
    {
        LevelMgr.Instance.data.OnReset();
        this.currCollMgr = this.collisionalMgr;
        this.data.OnPrepare();
        this.difficultyWaveAdvancedThisMatch = false;
        // 新战斗开始：重置回合招募状态
        if (this.roundSkillMgr != null) this.roundSkillMgr.Reset();
        // this.data.enemyData.levelRef = LevelMgr.Instance.data.currLevelRef;
        this.currCollMgr.OnPrepare();
        // ThreeConsumptionsMgr.Instance.OnPrepare();
        if (this.data.enemyData.levelRef != null)
            SDKMgr.Instance.sdk.OnGameStarted(this.data.enemyData.levelRef.level);

        if (this.affixMgr != null)
        {
            this.affixMgr.OnPrepare();
        }

    }
    /// <summary>
    /// 设置战斗倍速
    /// </summary>
    /// <param name="speed">倍速值 (1=正常速度, 2=2倍速, 3=3倍速)</param>
    public void OnFightTimeSpeed(float speed)
    {
        Debug.Log("OnFightTimeSpeed= " + speed);
        this.data.fightTimeSpeed = speed;

        // 记录玩家偏好：跨回合/跨战斗保持（不改变“是否解锁”的判定）
        // 只保存合法倍速（>=1）
        if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null && speed >= 1f)
        {
            PlayerMgr.Instance.vo.FightSpeedPref = Mathf.RoundToInt(speed);
        }

        // 如果当前没有暂停，则应用倍速
        if (!this.data.isPause)
        {
            Time.timeScale = speed;
        }
    }
    /// <summary>
    /// 切换倍速 (1x -> 2x -> 1x循环，最多2倍速)
    /// </summary>
    public void OnToggleFightTimeSpeed()
    {
        float currentSpeed = this.data.fightTimeSpeed;
        float nextSpeed = 1f;
        
        if (currentSpeed < 2f)
        {
            nextSpeed = 2f; // 切换到2倍速
        }
        else
        {
            nextSpeed = 1f; // 切换回1倍速
        }
        
        this.OnFightTimeSpeed(nextSpeed);
    }
    /// <summary>
    /// 解锁倍速功能（通过观看广告）
    /// </summary>
    public void OnUnlockSpeedByAd()
    {
        // 增加观看次数
        PlayerMgr.Instance.vo.SpeedAdWatchCount++;
        // 解锁本局倍速功能
        this.data.isSpeedUnlocked = true;
    }
    /// <summary>
    /// 检查是否已解锁倍速功能
    /// </summary>
    public bool IsSpeedUnlocked()
    {
        // 如果观看次数达到配置次数，则永久解锁
        int requiredCount = PlayerMgr.Instance.GetGlobalVal(1000020);
        if (PlayerMgr.Instance.vo.SpeedAdWatchCount >= requiredCount)
        {
            return true;
        }
        // 或者本局已通过广告解锁
        return this.data.isSpeedUnlocked;
    }
    /// <summary>
    /// ture 暂停 false 继续
    /// </summary>
    public void OnFightPause(bool flag)
    {
        Debug.Log("OnFightPause " + Time.timeScale);
        this.data.isPause = flag;
        if (flag)
        {
            Time.timeScale = 0; // 暂停时设置为0
        }
        else
        {
            // 恢复时使用当前的倍速值
            Time.timeScale = this.data.fightTimeSpeed;
        }
    }
    public void OnEnterLevelResult(bool flag, bool isSaveData = false)
    {
        this.data.fightStatisticsDate.levelResult = flag ? 1 : 2;

        // 难度波动循环：完整对局（胜/负）推进一次；主动退出路径不会调用本方法。
        // 兜底：防止胜负判定被重复触发导致推进多次。
        if (!this.difficultyWaveAdvancedThisMatch)
        {
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                // 不依赖 PlayerMgr 的额外接口：直接按配置表行数循环推进 DifficultyWaveIndex
                int len = 0;
                try
                {
                    Refs<DifficultyWaveStepRef> refs = JsonMgr.Instance != null
                        ? JsonMgr.Instance.ReadJsonData<Refs<DifficultyWaveStepRef>>("Ref/tb_difficulty_wave_step_ref")
                        : null;
                    len = (refs != null && refs.datas != null) ? refs.datas.Length : 0;
                }
                catch { len = 0; }

                // 兜底：没有表时按旧默认 7 档循环
                if (len <= 0) len = 7;
                int idx = PlayerMgr.Instance.vo.DifficultyWaveIndex;
                if (idx < 0) idx = 0;
                PlayerMgr.Instance.vo.DifficultyWaveIndex = (idx + 1) % len;
            }
            this.difficultyWaveAdvancedThisMatch = true;
        }

        if (isSaveData && this.data.enemyData.levelRef != null)
        {

            if (flag)
            {
                // LevelMgr.Instance.OnChangeLevelStep(this.data.enemyData.levelRef.id, this.data.enemyData.winScore);

                // LevelMgr.Instance.OnNextLevel(this.data.enemyData.levelRef.id);
            }
            else
            {
                //  LevelMgr.Instance.OnChangeLevelStep(this.data.enemyData.levelRef.id, this.data.enemyData.currStrategyNum);
            }
        }
        this.EnterLevelResult?.Invoke(flag);
    }
    // public void OnEnterLevel(bool flag)
    // {
    //     // this.data.fightStatisticsDate.levelResult = flag ? 1 : 2;

    //     if (flag)
    //     {
    //         LevelMgr.Instance.OnNextLevel(this.data.enemyData.levelRef.id);

    //     }
    //     else
    //     {
    //         LevelMgr.Instance.OnChangeLevelStep(this.data.enemyData.levelRef.id, this.data.enemyData.currStrategyNum);
    //     }
    //     // this.EnterLevelResult?.Invoke(flag);
    // }

    /// <summary>
    /// 
    /// </summary>
    // public void OnEnterLevel()
    // {

    //     this.data.OnPrepare();
    //     ThreeConsumptionsMgr.Instance.OnPrepare();
    //     // PropMgr.Instance.OnPrepare();

    //     if (this.EnterLevel != null)
    //         this.EnterLevel();
    //     // this.OnEnterLevelStep();
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void OnEnterLevelStep()
    // {
    //     this.EnterLevelStep();
    // }
    /// <summary>
    /// 开始战斗
    /// </summary>
    public void OnStartFight()
    {
        // this.data.livingsA.Clear();
        // this.data.livingsB.Clear();
        // this.data.barbetteA.Clear();
        // this.data.lvHpVal = this.data.lvHpMax;
        if (this.data.isStart)
        {
            return;
        }
        // 每次战斗开始时清空日志记录
        this.fightStatisticsMgr.ResetRoundDamageStatistics();
        BattleLogger.Clear();
        this.hasGarbageTimeTriggered = false;
        // FightUIMgr.Instance.OnStartFight();
        TouchBallMgr.Instance.OnStartFight();
        this.data.isStart = true;
        // this.currCollMgr = this.collisionalMgr;
        this.data.OnReset();
        DataReportMgr.Instance.BeginLevelSession(this.data != null && this.data.enemyData != null ? this.data.enemyData.levelRef : null);

        // 新回合/新战斗保持玩家上一次选择的倍速（若已解锁）
        // 注意：MapData.OnReset 会把 fightTimeSpeed 重置为 1，这里重新应用偏好
        if (this.IsSpeedUnlocked())
        {
            int pref = 1;
            if (PlayerMgr.Instance != null && PlayerMgr.Instance.vo != null)
            {
                pref = PlayerMgr.Instance.vo.FightSpeedPref;
            }
            if (pref < 1) pref = 1;
            // 项目当前 UI 只循环到 2x；若后续开放 3x，这里自然兼容
            this.data.fightTimeSpeed = pref;
            if (!this.data.isPause)
            {
                Time.timeScale = this.data.fightTimeSpeed;
            }
        }

        this.enemyMgr.OnStartFight();
        // this.compoundMgr.OnStartFight();
        // this.OnStartFightCheck();


        if (this.StartFight != null)
            this.StartFight();

        this.currCollMgr.OnStartFight();

        if (this.affixMgr != null)
        {
            this.affixMgr.OnStartFight();
        }

        // 敲鼓：新战斗重置
        if (this.drumMgr != null && this.drumMgr.IsEnabled())
        {
            this.drumMgr.OnStartFight();
        }


    }
    /// <summary>
    /// 结束战斗
    /// </summary>
    public void OnEndFight(EFightBalanceType analyticsResult = EFightBalanceType.Out)
    {
        this.StopFightCheck();
        this.finalStarSkills.Reset();
        TencentAdsMgr.Instance.TrackLevelResult(analyticsResult);
        if (this.data.isStart == false)
        {
            return;
        }
        this.fightStatisticsMgr.ResetRoundDamageStatistics();
        this.hasGarbageTimeTriggered = false;
        // this.data.OnReset();
        // this.enemyMgr.OnEndFight();
        // this.compoundMgr.OnEndFight();
        this.data.isStart = false;
        // 离开战斗时强制把全局 timeScale 恢复到 1，避免菜单/主界面被 2x 影响；
        // 倍速偏好已由 PlayerVO.FightSpeedPref 记录，不在这里覆盖。
        this.data.isPause = false;
        Time.timeScale = 1f;

        // 清空所有地块的广告观看信息，确保下一轮战斗需要重新观看广告
        if (this.data != null && this.data.fightBgData != null)
        {
            foreach (var item in this.data.fightBgData.itemDatasA)
            {
                item.hasWatchedAd = false;
                item.isActivated = false;
            }
            foreach (var item in this.data.fightBgData.itemDatasB)
            {
                item.hasWatchedAd = false;
                item.isActivated = false;
            }
        }

        if (this.EndFight != null)
            this.EndFight();

        // 敲鼓：结束清理
        if (this.drumMgr != null && this.drumMgr.IsEnabled())
        {
            this.drumMgr.OnEndFight();
        }

        if (this.affixMgr != null)
        {
            this.affixMgr.OnEndFight();
        }

        // 兜底：退出战斗时清空战斗对象池，避免“部分退出路径未走到结算界面导致池对象跨战斗残留”。
        // 注意：结算界面里也会 ClearAll(true)，这里重复调用是安全的（ClearAll 会清空字典）。
        if (FightPoolMgr.Instance != null)
        {
            FightPoolMgr.Instance.ClearAll(true);
        }
    }

    public void TryTriggerGarbageTime(BaseLiving target, float finalDamage)
    {
        if (this.data == null || !this.data.isStart || this.hasGarbageTimeTriggered)
        {
            return;
        }
        if (target == null || target.livingData == null || target.livingData.livingType != ELivingType.Camp)
        {
            return;
        }
        if (finalDamage <= 0f)
        {
            return;
        }

        this.hasGarbageTimeTriggered = true;
        this.GarbageTimeTriggered?.Invoke();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartFightCheck()
    {

        this.StopFightCheck();
        GameObject sceneContainer = this.data?.enemyData?.sceneContainer;
        if (!sceneContainer || !sceneContainer.activeInHierarchy) return;

        this.fightCheckSceneContainer = sceneContainer;
        this.fightCheckTimerOwner = TimeManager.Instance;
        this.fightCheckTimerOwner.FrameLoop(1, int.MaxValue, this.OnFightCheck);
    }

    internal void StopFightCheckForScene(GameObject sceneContainer)
    {
        // A previous scene can be destroyed after the next battle has bound its own container.
        if (ReferenceEquals(this.fightCheckSceneContainer, sceneContainer))
        {
            this.StopFightCheck();
            this.finalStarSkills.Reset();
        }
    }

    private void StopFightCheck()
    {
        TimeManager owner = this.fightCheckTimerOwner;
        this.fightCheckTimerOwner = null;
        this.fightCheckSceneContainer = null;
        if (owner)
            while (owner.RemoveFrameLoop(this.OnFightCheck)) { }
    }
    /// <summary>
    /// 战斗检测
    /// </summary>
    public void OnFightCheck()
    {
        // return;
        // 安全防护：战斗未开始/已结束时，不应继续跑战斗检测。
        // 注意：TimeManager.FrameLoop 可能因重复注册或移除不彻底导致回调残留；
        // 这里用 isStart 兜底，避免残留检测触发胜负判定->重复弹结算。
        if (this.data == null || !this.data.isStart ||
            !this.fightCheckSceneContainer || !this.fightCheckSceneContainer.activeInHierarchy ||
            !ReferenceEquals(this.fightCheckSceneContainer, this.data.enemyData?.sceneContainer))
        {
            this.StopFightCheck();
            return;
        }
        if (this.data.isPause)
        {
            return;
        }
        float delta = Time.deltaTime;

        this.finalStarSkills.Advance(delta);
        this.currCollMgr.OnCheckFight(delta);
        this.skillMgr.OnCheckFight(delta);
        this.bulletMgr.OnCheckFight(delta);
        if (this.affixMgr != null)
        {
            this.affixMgr.OnUpdate(delta);
        }
        // 统一稳定排序：在所有移动/挤开/技能位移之后，再一次性刷新场上所有活体的 sortingOrder，
        // 避免“两个角色并排同速走时各自跨桶导致顺序反转”的闪烁。
        this.UpdateLivingSorting();
        this.currCollMgr.OnCheckResult();
        // this.enemyMgr.OnFightCheck();
    }

    // ===== 稳定层级排序（全局统一）=====
    private readonly System.Collections.Generic.List<BaseLiving> _sortBuffer = new System.Collections.Generic.List<BaseLiving>(256);

    // y 非常接近时视为“同一层”，用上一帧名次做 tie-break 保持稳定；仅当真正交叉（差距拉开）才反转。
    private const float SORT_Y_EPS = 0.002f;

    // 角色层级范围：保持 < OrderMapBgFront，避免踩到 Drag/Bullet/Fly 的保留区间
    private const int SORT_ORDER_MAX = 9999; // OrderMapBgFront-1

    private void UpdateLivingSorting()
    {
        if (this.data == null) return;
        _sortBuffer.Clear();

        // 合并双方列表：同屏混战时 A/B 也需要稳定相对顺序
        AddLivingsToBuffer(this.data.livingsA);
        AddLivingsToBuffer(this.data.livingsB);

        int count = _sortBuffer.Count;
        if (count <= 1) return;

        _sortBuffer.Sort(CompareLivingForSort);

        // y 越小（越靠下）越应在前 => 给更大的 sortingOrder
        // index 0（最前）=> SORT_ORDER_MAX，越往后越小
        for (int i = 0; i < count; i++)
        {
            BaseLiving l = _sortBuffer[i];
            if (l == null) continue;

            int order = SORT_ORDER_MAX - i;
            try
            {
                l.OnChangeOrder(order);
                l.lastStableSortRank = i;
                l.hasLastStableSortRank = true;
            }
            catch { }
        }
    }

    private void AddLivingsToBuffer(System.Collections.Generic.List<BaseLiving> src)
    {
        if (src == null || src.Count == 0) return;
        int len = src.Count;
        for (int i = 0; i < len; i++)
        {
            BaseLiving l = src[i];
            if (l == null) continue;
            // 死亡/失活的不参与排序（避免尸体/回收物影响）
            if (l.State == EFightRoleState.Die) continue;
            if (l.gameObject == null || !l.gameObject.activeInHierarchy) continue;
            _sortBuffer.Add(l);
        }
    }

    private static int CompareLivingForSort(BaseLiving a, BaseLiving b)
    {
        if (ReferenceEquals(a, b)) return 0;
        if (a == null) return 1;
        if (b == null) return -1;

        float ya = a.transform.position.y;
        float yb = b.transform.position.y;
        float dy = ya - yb;

        // 规则：y 小（更靠下）更靠前
        if (dy < -SORT_Y_EPS) return -1;
        if (dy > SORT_Y_EPS) return 1;

        // y 很接近：用上一帧名次稳定（避免并排同速走时来回翻转）
        if (a.hasLastStableSortRank && b.hasLastStableSortRank)
        {
            int ra = a.lastStableSortRank;
            int rb = b.lastStableSortRank;
            if (ra != rb) return ra.CompareTo(rb);
        }

        // 再兜底：按 camp 再按 id，保证完全确定性
        int ca = (int)a.Camp;
        int cb = (int)b.Camp;
        if (ca != cb) return ca.CompareTo(cb);
        return a.id.CompareTo(b.id);
    }
    // public void OnChangeJoyStick(Vector2 val)
    // {
    //     this.ChangeJoyStick(val);
    // }
    // public void OnStartNextLevelStep()
    // {
    //     this.data.OnStartNextLevelStep();
    //     this.StartNextLevelStep?.Invoke();
    //     // this.OnLevelStepEnd();
    // }
    // public void OnStopNextLevelStep()
    // {
    //     this.StopNextLevelStep?.Invoke();

    // }
    // public void OnLevelStepEnd()
    // {
    //     // this.data.enemyData.isLevelStepEnd = true;
    //     this.LevelStepEnd?.Invoke();
    // }
    public void OnStartArrange()
    {
        // 重要：微信小游戏等平台可能没有行号，这里把“数据阶段”和“事件阶段”拆开，
        // 并对每个订阅者单独 try/catch 打印方法名/target，便于定位是谁空指针。
        try
        {
            if (this.data == null)
            {
                Debug.LogError("[FightMgr.OnStartArrange] data is null");
            }
            else
            {
                this.data.OnStartArrange();
            }
        }
        catch (System.Exception e)
        {
            int choiceNums = -1;
            bool choiceNumsRefNull = true;
            try
            {
                if (this.data != null && this.data.enemyData != null)
                {
                    choiceNums = this.data.enemyData.choiceNums;
                    choiceNumsRefNull = (this.data.enemyData.choiceNumsRef == null);
                }
            }
            catch { }
            Debug.LogError(
                "[FightMgr.OnStartArrange] step=data.OnStartArrange failed\n" +
                $"ex={e.GetType().Name}: {e.Message}\nchoiceNums={choiceNums} choiceNumsRefNull={choiceNumsRefNull}\n{e.StackTrace}"
            );
            // 数据阶段失败：不要继续派发事件，避免更大范围状态错乱
            return;
        }

        var handlers = this.StartArrange;
        if (handlers != null)
        {
            foreach (System.Action h in handlers.GetInvocationList())
            {
                try
                {
                    h?.Invoke();
                }
                catch (System.Exception e)
                {
                    string hm = "<null>";
                    try
                    {
                        hm = $"{h.Method.DeclaringType?.FullName}.{h.Method.Name} target={(h.Target != null ? h.Target.GetType().FullName : "<null>")}";
                    }
                    catch { hm = "<handler_info_error>"; }
                    Debug.LogError(
                        "[FightMgr.OnStartArrange] step=StartArrange handler failed\n" +
                        $"handler={hm}\nex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
                    );
                }
            }
        }

        if (this.affixMgr != null)
        {
            this.affixMgr.OnStartArrange();
        }
        this.fightStatisticsMgr.ResetRoundDamageStatistics();

        // 轮开始：补充次数
        if (this.drumMgr != null && this.drumMgr.IsEnabled())
        {
            this.drumMgr.OnStartRound();
        }
    }
    public void OnStopArrange()
    {
        var handlers = this.StopArrange;
        if (handlers != null)
        {
            foreach (System.Action h in handlers.GetInvocationList())
            {
                try
                {
                    h?.Invoke();
                }
                catch (System.Exception e)
                {
                    string hm = "<null>";
                    try
                    {
                        hm = $"{h.Method.DeclaringType?.FullName}.{h.Method.Name} target={(h.Target != null ? h.Target.GetType().FullName : "<null>")}";
                    }
                    catch { hm = "<handler_info_error>"; }
                    Debug.LogError(
                        "[FightMgr.OnStopArrange] handler failed\n" +
                        $"handler={hm}\nex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
                    );
                }
            }
        }

        // TimeManager.Instance.Once(1.5f, this.OnStartAttack);
        // this.OnStartAttack();
    }
    public void OnStartAttack()
    {
        // enemyMgr.OnStartAttack();
        try
        {
            if (this.data == null)
            {
                Debug.LogError("[FightMgr.OnStartAttack] data is null");
            }
            else
            {
        this.data.OnStartAttack();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightMgr.OnStartAttack] step=data.OnStartAttack failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            return;
        }
        if (this.data != null && this.data.enemyData != null)
        {
            this.data.enemyData.BeginRoundHomeDamageTracking(this.data.homeA, this.data.homeB);
        }

        var handlers = this.StartAttack;
        if (handlers != null)
        {
            foreach (System.Action h in handlers.GetInvocationList())
            {
                try
                {
                    h?.Invoke();
                }
                catch (System.Exception e)
                {
                    string hm = "<null>";
                    try
                    {
                        hm = $"{h.Method.DeclaringType?.FullName}.{h.Method.Name} target={(h.Target != null ? h.Target.GetType().FullName : "<null>")}";
                    }
                    catch { hm = "<handler_info_error>"; }
                    Debug.LogError(
                        "[FightMgr.OnStartAttack] step=StartAttack handler failed\n" +
                        $"handler={hm}\nex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
                    );
                }
            }
        }
        if (this.affixMgr != null)
        {
            this.affixMgr.OnStartAttack();
        }
        this.finalStarSkills.StartRound(this.data);
        this.OnStartFightCheck();
    }
    // public void OnLevelStepStart()
    // {
    //     this.LevelStepStart?.Invoke();
    // }
    public void OnStopAttack()
    {
        this.StopFightCheck();
        this.finalStarSkills.Reset();
        if (this.data != null && this.data.enemyData != null)
        {
            this.data.enemyData.ResolveNextRoundGroundBuffBonus(this.data.homeA, this.data.homeB);
        }
        this.data.OnStopAttack();
        // 旧逻辑会在“每个回合结束”把倍速重置为 1x；
        // 需求：新回合保持之前倍速，所以这里不再重置，只在非暂停时确保 timeScale 与当前倍速一致。
        if (!this.data.isPause)
        {
            Time.timeScale = this.data.fightTimeSpeed;
        }

        // this.OnStartScore();

        this.StopAttack?.Invoke();

        if (this.affixMgr != null)
        {
            this.affixMgr.OnStopAttack();
        }

        // 轮结束：清理本轮BUFF（必须在进入下一轮前）
        if (this.drumMgr != null && this.drumMgr.IsEnabled())
        {
            this.drumMgr.OnEndRound();
        }

        this.OnStartArrange();
        // this.OnCheckResult();

        // this.OnLevelStepEnd();
        // FightStatisticsMgr.Instance.OnChangeFightMoney(30);
        // if (this.data.enemyData.IsOver() && this.data.livingsB.Count == 0)
    }
    public void OnCheckResult()
    {
        this.collisionalMgr.OnCheckResult2();
        // this.OnStartArrange();

    }

}
