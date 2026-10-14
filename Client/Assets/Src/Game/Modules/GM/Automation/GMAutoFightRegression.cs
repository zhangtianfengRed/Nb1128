#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor 专用：GM 自动化回归（不进包）：
/// 主界面 -> 进入战斗 -> 点击开始 -> 进入结算 -> 点击结算返回主界面。
/// </summary>
public static class GMAutoFightRegression
{
    private static bool s_stopRequested;
    public class AllyArrangeSettings
    {
        public bool enable = true;
        public float weightCounter = 0.2f;
        public float weightStats = 0.8f;
        public float formationFront = 0.1f;
        public float formationMiddle = 0f;
        public float formationBack = -0.3f;
        public float heroValueMultiplier = 3f;
        public int tieJitterPermille = 5;
    }

    public class AdTilePolicySettings
    {
        public bool enable = true;
        public float hpThresholdPct = 0.35f;
        public float adUseProbWhenLowHp = 0.8f;
        public float adUseProbWhenHighHp = 0.15f;
    }

    public class RegressionSettings
    {
        public AllyArrangeSettings allyArrange = new AllyArrangeSettings();
        public AdTilePolicySettings adTilePolicy = new AdTilePolicySettings();
        public int battleMaxAdCountPerRun = -1;
    }

    public enum RunOutcome
    {
        Unknown = 0,
        Win = 1,
        Fail = 2
    }

    public class RunReport
    {
        public int level;
        public RunOutcome outcome;
        public int roundCount;
        public int adTileUseCount;
        public float allyBaseHpPct;
        public float enemyBaseHpPct;
    }

    private static readonly RegressionSettings s_settings = new RegressionSettings();
    private static bool s_loggedMultiMainLevelViewThisRun;
    private static bool s_fightStartedThisRun;
    private static bool s_settlementSeenThisRun;
    private static bool s_settlementHandledThisRun;
    private static int s_roundRecruitCtxHash;
    private static float s_roundRecruitFirstSeenAt;
    private static bool s_roundRecruitForcedThisRun;
    private static bool s_roundRecruitTriedSelectThisCtx;

    private static bool s_pendingMoveToBuffTileThisRun;
    private static int s_moveToBuffAttemptCount;
    private static bool s_lastArrangeInteractable;
    private static int s_arrangeCycleIndex;
    private static int s_adTileUseCountThisRun;
    private static RunOutcome s_outcomeThisRun;
    private static bool s_battleAdCapLoggedThisRun;

    public static void RequestStop()
    {
        s_stopRequested = true;
    }

    public static void ClearStopRequest()
    {
        s_stopRequested = false;
    }

    public static void SetRegressionSettings(RegressionSettings settings)
    {
        if (settings == null) return;

        if (settings.allyArrange != null)
        {
            s_settings.allyArrange.enable = settings.allyArrange.enable;
            s_settings.allyArrange.weightCounter = Mathf.Clamp01(settings.allyArrange.weightCounter);
            s_settings.allyArrange.weightStats = Mathf.Clamp01(settings.allyArrange.weightStats);
            s_settings.allyArrange.formationFront = settings.allyArrange.formationFront;
            s_settings.allyArrange.formationMiddle = settings.allyArrange.formationMiddle;
            s_settings.allyArrange.formationBack = settings.allyArrange.formationBack;
            s_settings.allyArrange.heroValueMultiplier = Mathf.Clamp(settings.allyArrange.heroValueMultiplier, 0f, 5f);
            s_settings.allyArrange.tieJitterPermille = Mathf.Max(0, settings.allyArrange.tieJitterPermille);
        }

        if (settings.adTilePolicy != null)
        {
            s_settings.adTilePolicy.enable = settings.adTilePolicy.enable;
            s_settings.adTilePolicy.hpThresholdPct = Mathf.Clamp01(settings.adTilePolicy.hpThresholdPct);
            s_settings.adTilePolicy.adUseProbWhenLowHp = Mathf.Clamp01(settings.adTilePolicy.adUseProbWhenLowHp);
            s_settings.adTilePolicy.adUseProbWhenHighHp = Mathf.Clamp01(settings.adTilePolicy.adUseProbWhenHighHp);
        }
        s_settings.battleMaxAdCountPerRun = settings.battleMaxAdCountPerRun < 0 ? -1 : settings.battleMaxAdCountPerRun;
    }

    public static IEnumerator Run(
        MonoBehaviour host,
        Action<string> log,
        float maxTotalSeconds = 180f,
        float autoStartFightTimeoutSeconds = 20f,
        float targetBattleSpeed = 2f,
        bool moveToBuffTile = true,
        Action<RunReport> onComplete = null)
    {
        if (host == null) yield break;
        log ??= Debug.Log;
        targetBattleSpeed = Mathf.Clamp(targetBattleSpeed, 1f, 10f);
        s_stopRequested = false;

        // 每局开始前重置点击节流状态，避免上一局“最后一次点击”影响下一局的第一步点击。
        s_nextClickTime = 0f;
        s_lastClickedBtnId = 0;
        s_loggedMultiMainLevelViewThisRun = false;
        s_fightStartedThisRun = false;
        s_settlementSeenThisRun = false;
        s_settlementHandledThisRun = false;
        s_roundRecruitCtxHash = 0;
        s_roundRecruitFirstSeenAt = 0f;
        s_roundRecruitForcedThisRun = false;
        s_roundRecruitTriedSelectThisCtx = false;

        s_pendingMoveToBuffTileThisRun = false;
        s_moveToBuffAttemptCount = 0;
        s_lastArrangeInteractable = false;
        s_arrangeCycleIndex = 0;
        s_adTileUseCountThisRun = 0;
        s_outcomeThisRun = RunOutcome.Unknown;
        s_battleAdCapLoggedThisRun = false;

        log($"=== [AutoFight] START (EditorOnly) speed=x{targetBattleSpeed:F2} ===");
        if (targetBattleSpeed >= 3f)
        {
            log("[AutoFight] WARN: 当前倍速>=3x，测试结果可能存在时序偏差风险。");
        }

        // 每局开始前：收敛到“主界面可开战”的干净状态
        yield return EnsureMainReady(log, 15f);

        PanelOpen.Main();
        yield return WaitPanelShown(PanelId.Main, log, 10f);

        // 兜底：确保切到 Fight Tab（主界面可能停留在 Store/Solider 页，导致 MainLevelView 尚未创建/激活）
        TrySelectMainFightTab(log);

        // 注意：PanelId.Main 的根 View 是 MainView；开战按钮在 Fight 页签的 MainLevelView 里：
        // MainLevelView.Init(): ui=transform.Find("middle"); fightBtn=ui.Find("fightBtn")
        yield return WaitUntil(() => FindMainLevelFightButton(log) != null, log, 10f, "[AutoFight] wait MainLevelView fightBtn");
        var mainFightBtn = FindMainLevelFightButton(log);
        if (mainFightBtn == null)
        {
            log("[AutoFight] FAIL: cannot find MainLevelView fight button (middle/fightBtn).");
            yield break;
        }
        Click(mainFightBtn, log, "MainFightBtn");

        yield return WaitPanelShown(PanelId.Fight, log, 30f);

        var fightViewRoot = TryGetPanelViewRoot(PanelId.Fight);
        if (fightViewRoot == null)
        {
            log("[AutoFight] FAIL: Fight panel view is null");
            yield break;
        }

        // 首回合先等待玩家三选一确认；确认后再执行我方布局策略，
        // 确保三选一结果被纳入布局考量。
        if (moveToBuffTile)
        {
            yield return WaitUntil(() => IsFightBgReady(), log, 10f, "[AutoFight] wait FightBgData ready");
        }

        var startFightBtn = FindButton(fightViewRoot, "bottom/btnBox/fightBtn") ?? FindButtonByNameContains(fightViewRoot, "fightBtn");
        if (startFightBtn == null)
        {
            log("[AutoFight] FAIL: cannot find Fight start button (fightBtn)");
            yield break;
        }
        // 第一回合 RoundRecruit 可能延迟出现（RoundSkillMgr 首回合有延迟打开逻辑），
        // 先给一个短等待窗口处理玩家三选一，避免“过早开战导致首轮选择未落地”。
        yield return WaitAndHandleFirstRoundRecruit(log, 1.8f);
        // 强约束：玩家三选一结果未确认前，不允许开始战斗。
        yield return WaitPlayerRoundSkillResolved(log, 8f);
        if (moveToBuffTile)
        {
            s_pendingMoveToBuffTileThisRun = true;
            s_moveToBuffAttemptCount = 0;
            AttemptMoveToBuffTileIfPending(log, immediate: true);
        }
        Click(startFightBtn, log, "FightStartBtn");

        // ===== 让战斗自然跑完：期间自动处理所有弹窗 =====
        float start = Time.realtimeSinceStartup;
        float nextAutoStartCheck = Time.realtimeSinceStartup + 0.2f;
        float nextForceSpeedCheck = Time.realtimeSinceStartup + 0.2f;
        while (Time.realtimeSinceStartup - start < Mathf.Max(10f, maxTotalSeconds))
        {
            if (s_stopRequested)
            {
                log?.Invoke("[AutoFight] Stop requested, ending current run early.");
                break;
            }
            // 0) 记录是否真正开打过（避免“未开打就自动点结算/返回”）
            try
            {
                var fm0 = FightMgr.Instance;
                if (!s_fightStartedThisRun && fm0 != null && fm0.data != null && fm0.data.isStart)
                {
                    s_fightStartedThisRun = true;
                    log?.Invoke("[AutoFight] FightMgr.data.isStart=true (battle started)");
                }
            }
            catch { }

            // 0.5) 只要“看到过结算/胜败面板”，就认为本局已结束（避免被 HandlePopups 同帧点掉导致 break 条件错过）
            if (!s_settlementSeenThisRun && IsAnyPanelVisible(PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail))
            {
                s_settlementSeenThisRun = true;
                log?.Invoke("[AutoFight] Settlement panel seen (FightBalance/Win/Fail).");
            }

            // 1) 处理弹窗（RoundRecruit/ThreeChoice/结算/胜败等）
            HandlePopups(log);

            // 1.2) 回合切换检测：每当进入“准备阶段可操作”（fightBtn 由不可点变为可点），认为进入了新回合准备阶段。
            // 需求：每回合都使用增益卡 => 每回合准备阶段都挪到增益格一次。
            bool arrangeNow = IsFightArrangeInteractable();
            if (arrangeNow && !s_lastArrangeInteractable)
            {
                s_arrangeCycleIndex++;
                if (moveToBuffTile)
                {
                    s_pendingMoveToBuffTileThisRun = true;
                    s_moveToBuffAttemptCount = 0;
                    log?.Invoke($"[AutoFight] ArrangeReady (cycle={s_arrangeCycleIndex}) -> will MoveToBuffTile");
                }
            }
            s_lastArrangeInteractable = arrangeNow;

            // 1.5) 若勾选了“挪到增益格”，但刚进战斗时机不对没挪成功，这里在准备阶段持续重试
            if (s_pendingMoveToBuffTileThisRun)
            {
                AttemptMoveToBuffTileIfPending(log, immediate: false);
            }

            // 2) 若一直没真正开打，定期尝试再次点击“开始战斗”（避免某个弹窗/遮罩导致第一次 click 没生效）
            if (Time.realtimeSinceStartup >= nextAutoStartCheck)
            {
                nextAutoStartCheck = Time.realtimeSinceStartup + 0.5f;
                TryClickStartFightButton(log);
            }

            // 2.5) 自动倍速：只要进入战斗且未暂停，就强制到目标倍速（Editor 自动化不走广告解锁流程）
            if (targetBattleSpeed > 1f && Time.realtimeSinceStartup >= nextForceSpeedCheck)
            {
                nextForceSpeedCheck = Time.realtimeSinceStartup + 0.5f;
                ForceSpeedIfPossible(log, targetBattleSpeed);
            }

            // 3) 结束条件：出现结算/胜败界面
            if (s_settlementSeenThisRun || s_settlementHandledThisRun || IsAnyPanelVisible(PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail))
            {
                break;
            }

            // 4) 若超时仍未进入 isStart（说明开始流程被阻塞），给更明显的提示
            if (Time.realtimeSinceStartup - start > autoStartFightTimeoutSeconds)
            {
                var fm = FightMgr.Instance;
                bool isStart = fm != null && fm.data != null && fm.data.isStart;
                if (!isStart)
                {
                    // 更明确的提示：很多情况是 RoundRecruit/ThreeChoice 弹窗未完成导致无法进入 isStart
                    bool rr = IsPanelVisible(PanelId.RoundRecruit);
                    bool tc = IsPanelVisible(PanelId.ThreeChoice);
                    bool settled = IsAnyPanelVisible(PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail);
                    if (!settled && !s_settlementSeenThisRun && !s_settlementHandledThisRun)
                    {
                        log?.Invoke($"[AutoFight] WARN: FightMgr.data.isStart still false after timeout. RoundRecruitVisible={rr} ThreeChoiceVisible={tc} (likely blocked by modal UI or NRE).");
                    }
                    autoStartFightTimeoutSeconds = float.MaxValue; // 只提示一次
                }
            }

            yield return null;
        }

        // 若没等到结算，输出超时并尽量回到主界面（避免卡在战斗里）
        // 注意：结算面板可能被 HandlePopups 同帧点掉，导致此处“不可见”；因此以 seen/handled 标记为准，避免误报。
        if (!s_settlementSeenThisRun && !s_settlementHandledThisRun &&
            !IsAnyPanelVisible(PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail))
        {
            log?.Invoke("[AutoFight] TIMEOUT: fight did not reach settlement in time.");
        }

        float allyBaseHpPct = GetHomeHpPct(ERoleCamp.A);
        float enemyBaseHpPct = GetHomeHpPct(ERoleCamp.B);

        // 结算/胜败：统一点掉按钮，回到主界面
        yield return CloseFightAndBackToMain(log, 30f);

        // 兜底：确保回到了“主界面可开战”
        yield return EnsureMainReady(log, 15f);

        var report = new RunReport
        {
            level = GetCurrentLevel(),
            outcome = s_outcomeThisRun,
            roundCount = GetCurrentRoundCount(),
            adTileUseCount = s_adTileUseCountThisRun,
            allyBaseHpPct = allyBaseHpPct,
            enemyBaseHpPct = enemyBaseHpPct
        };
        onComplete?.Invoke(report);

        log($"=== [AutoFight] PASS (EditorOnly) outcome={report.outcome} rounds={report.roundCount} adTileUse={report.adTileUseCount} ===");
    }

    /// <summary>
    /// 循环跑 N 次：每次都会走完整链路并回到主界面。
    /// </summary>
    public static IEnumerator RunLoop(
        MonoBehaviour host,
        Action<string> log,
        int loops = 1,
        float maxTotalSeconds = 180f,
        float betweenDelaySeconds = 0.5f,
        float targetBattleSpeed = 2f,
        bool moveToBuffTile = true)
    {
        if (loops < 1) loops = 1;
        targetBattleSpeed = Mathf.Clamp(targetBattleSpeed, 1f, 10f);
        for (int i = 1; i <= loops; i++)
        {
            log?.Invoke($"=== [AutoFight] LOOP {i}/{loops} ===");
            yield return Run(
                host,
                log,
                maxTotalSeconds: Mathf.Max(30f, maxTotalSeconds),
                autoStartFightTimeoutSeconds: 20f,
                targetBattleSpeed: targetBattleSpeed,
                moveToBuffTile: moveToBuffTile);
            // 允许界面稳定一小段时间，避免连续切换导致异步加载/销毁互相踩
            float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < betweenDelaySeconds)
            {
                yield return null;
            }
            log?.Invoke($"=== [AutoFight] LOOP {i}/{loops} END ===");
        }
        log?.Invoke("=== [AutoFight] ALL LOOPS DONE ===");
    }

    /// <summary>
    /// 把状态收敛到“主界面已显示，且 MainLevelView.fightBtn 可找到”的状态。
    /// 目的：避免上一局退出链路不完整导致下一局无法启动。
    /// </summary>
    private static IEnumerator EnsureMainReady(Action<string> log, float timeoutSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < timeoutSeconds)
        {
            // 先尽可能关掉阻塞性弹窗（含 PopupView / 结算等）
            HandlePopups(log);

            // 若还在战斗相关面板里，尝试硬退出到主界面（对齐 Win/Fail 的 OnClose）
            if (IsAnyPanelVisible(PanelId.Fight, PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail, PanelId.FightSeting, PanelId.RoundRecruit, PanelId.ThreeChoice))
            {
                TryHardExitFightToMain(log);
            }

            if (!IsPanelVisible(PanelId.Main))
            {
                PanelOpen.Main();
            }

            // 最终判定：能找到主界面“开战按钮”
            if (IsPanelVisible(PanelId.Main) && FindMainLevelFightButton(log) != null)
            {
                yield break;
            }

            yield return null;
        }

        log?.Invoke("[AutoFight] TIMEOUT: EnsureMainReady failed (Main not ready).");
    }

    private static void TryHardExitFightToMain(Action<string> log)
    {
        try
        {
            // 关掉常见阻塞面板
            if (PanelMgr.Instance != null)
            {
                PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);
                PanelMgr.Instance.DisposePanelIfExists(PanelId.ThreeChoice);
                PanelMgr.Instance.DisposePanelIfExists(PanelId.FightSeting);
            }

            // 若战斗仍标记 isStart，先结束（保证 timeScale=1）
            try { FightMgr.Instance?.OnEndFight(); } catch { }

            // 对齐结算退出链路：先清池，再释放资源，再销毁 Fight 面板
            try { FightPoolMgr.Instance?.ClearAll(true); } catch { }
            try { FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(true); } catch { }
            if (PanelMgr.Instance != null)
            {
                PanelMgr.Instance.DisposePanelIfExists(PanelId.Fight);
                PanelMgr.Instance.DisposePanelIfExists(PanelId.FightBalance);
                PanelMgr.Instance.DisposePanelIfExists(PanelId.FightWin);
                PanelMgr.Instance.DisposePanelIfExists(PanelId.FightFail);
            }

            PanelOpen.Main();
        }
        catch (Exception e)
        {
            log?.Invoke("[AutoFight] TryHardExitFightToMain EX: " + e.GetType().Name + ":" + e.Message);
        }
    }

    // ===== Popup handler =====
    private static float s_nextClickTime;
    private const float CLICK_COOLDOWN = 0.25f;
    private static int s_lastClickedBtnId;

    private static void HandlePopups(Action<string> log)
    {
        if (Time.realtimeSinceStartup < s_nextClickTime) return;

        // 优先级从“最阻塞/最上层”到“最不关键”
        if (TryHandlePopupView(log)) return;
        if (TryHandlePopupRewardView(log)) return;
        if (TryHandleUnlockAndRewardPanels(log)) return;
        // 结算/胜败：只要面板出现就应该点击（isStart 可能在结算前已被置回 false，不能作为硬条件）
        if (TryHandleFightBalance(log)) return;
        if (TryHandleFightWinFail(log)) return;
        if (TryHandleRoundRecruit(log)) return;
        if (TryHandleThreeChoice(log)) return;
    }

    private static bool TryHandleUnlockAndRewardPanels(Action<string> log)
    {
        // 旧战斗奖励三选一（若出现，默认选第一个）
        if (IsPanelVisible(PanelId.FightReword))
        {
            Transform root = TryGetPanelViewRoot(PanelId.FightReword);
            if (root != null)
            {
                Button first = FindButton(root, "Box/choice1/Button")
                               ?? FindButtonByNameEquals(root, "choice1")
                               ?? FindButtonByNameContains(root, "choice1")
                               ?? FindFirstInteractableButton(root);
                if (ClickIfPossible(first, log, "FightReword.Choice1")) return true;
            }
        }

        // 解锁英雄弹窗：优先点 ConfirmBtn
        if (IsPanelVisible(PanelId.UnlockSolider))
        {
            Transform root = TryGetPanelViewRoot(PanelId.UnlockSolider);
            if (root != null)
            {
                Button confirm = FindButton(root, "Box/ConfirmBtn")
                                 ?? FindButtonByNameEquals(root, "ConfirmBtn")
                                 ?? FindButtonByNameContains(root, "Confirm");
                if (confirm == null) confirm = FindFirstInteractableButton(root);
                if (ClickIfPossible(confirm, log, "UnlockSolider.Confirm")) return true;
            }
        }

        // 奖励弹窗：优先点常见确认/关闭按钮（有些版本是自动播完后关闭，这里做兜底）
        if (IsPanelVisible(PanelId.MainRewardEffect))
        {
            Transform root = TryGetPanelViewRoot(PanelId.MainRewardEffect);
            if (root != null)
            {
                Button btn = FindButtonByNameEquals(root, "ConfirmBtn")
                             ?? FindButtonByNameContains(root, "Confirm")
                             ?? FindButtonByNameEquals(root, "okBtn")
                             ?? FindButtonByNameContains(root, "ok")
                             ?? FindButtonByNameEquals(root, "closeBtn")
                             ?? FindButtonByNameContains(root, "close");
                if (btn == null) btn = FindFirstInteractableButton(root);
                if (ClickIfPossible(btn, log, "MainRewardEffect.Close")) return true;
            }
        }

        return false;
    }

    private static bool TryHandlePopupRewardView(Action<string> log)
    {
        try
        {
            // PopupRewardView 不是 PanelMgr 管理的 Panel，需单独兜底。
            if (PopupRewardView.ins == null || PopupRewardView.ins.gameObject == null) return false;
            if (!PopupRewardView.ins.gameObject.activeInHierarchy) return false;

            Transform root = PopupRewardView.ins.transform;
            Button btn = FindButtonByNameEquals(root, "okButton")
                         ?? FindButtonByNameContains(root, "okButton")
                         ?? FindButtonByNameEquals(root, "allButton")
                         ?? FindButtonByNameContains(root, "allButton")
                         ?? FindButtonByNameEquals(root, "closeButton")
                         ?? FindButtonByNameContains(root, "closeButton")
                         ?? FindButtonByNameEquals(root, "okBtn")
                         ?? FindButtonByNameContains(root, "okBtn")
                         ?? FindFirstInteractableButton(root);
            return ClickIfPossible(btn, log, "PopupReward.Close");
        }
        catch
        {
            return false;
        }
    }

    private static bool TryHandlePopupView(Action<string> log)
    {
        try
        {
            // PopupView 是全局弹窗：很多“确认/广告/提示”都会走它
            if (PopupView.ins == null) return false;
            if (PopupView.ins.gameObject == null) return false;
            if (!PopupView.ins.gameObject.activeInHierarchy) return false;

            Transform root = PopupView.ins.transform;
            // 优先 okBtn / allBtn，其次 closeBtn
            Button ok = FindButtonByNameEquals(root, "okBtn") ?? FindButtonByNameContains(root, "okBtn");
            if (ClickIfPossible(ok, log, "Popup.Ok")) return true;

            Button all = FindButtonByNameEquals(root, "allBtn") ?? FindButtonByNameContains(root, "allBtn");
            if (ClickIfPossible(all, log, "Popup.All")) return true;

            Button close = FindButtonByNameEquals(root, "closeBtn") ?? FindButtonByNameContains(root, "closeBtn");
            return ClickIfPossible(close, log, "Popup.Close");
        }
        catch
        {
            return false;
        }
    }

    private static bool TryHandleFightBalance(Action<string> log)
    {
        if (!IsPanelVisible(PanelId.FightBalance)) return false;
        Transform root = TryGetPanelViewRoot(PanelId.FightBalance);
        if (root == null) return false;
        Button ok = FindButton(root, "bottom/cancelBtn") ?? FindButtonByNameContains(root, "cancelBtn") ?? FindButtonByNameContains(root, "ok");
        if (ok == null)
        {
            ok = FindFirstInteractableButton(root);
        }
        if (ClickIfPossible(ok, log, "FightBalance.Ok"))
        {
            s_settlementHandledThisRun = true;
            if (s_outcomeThisRun == RunOutcome.Unknown)
            {
                s_outcomeThisRun = GuessOutcomeFromFightState();
            }
            return true;
        }
        return false;
    }

    private static RunOutcome GuessOutcomeFromFightState()
    {
        try
        {
            // fightStatisticsDate.levelResult: 1=Win, 2=Fail, 3=Out
            var fm = FightMgr.Instance;
            int lr = (fm != null && fm.data != null && fm.data.fightStatisticsDate != null) ? fm.data.fightStatisticsDate.levelResult : 0;
            if (lr == 1) return RunOutcome.Win;
            if (lr == 2) return RunOutcome.Fail;
        }
        catch { }
        return RunOutcome.Unknown;
    }

    private static bool TryHandleFightWinFail(Action<string> log)
    {
        if (IsPanelVisible(PanelId.FightWin))
        {
            Transform root = TryGetPanelViewRoot(PanelId.FightWin);
            Button b = root != null ? (FindButton(root, "bottom/cancelBtn") ?? FindButtonByNameContains(root, "cancelBtn") ?? FindButtonByNameContains(root, "ok")) : null;
            if (b == null && root != null) b = FindFirstInteractableButton(root);
            if (ClickIfPossible(b, log, "FightWin.Close"))
            {
                s_settlementHandledThisRun = true;
                s_outcomeThisRun = RunOutcome.Win;
                return true;
            }
            return false;
        }
        if (IsPanelVisible(PanelId.FightFail))
        {
            Transform root = TryGetPanelViewRoot(PanelId.FightFail);
            Button b = root != null ? (FindButton(root, "bottom/nextBtn") ?? FindButtonByNameContains(root, "nextBtn") ?? FindButtonByNameContains(root, "ok")) : null;
            if (b == null && root != null) b = FindFirstInteractableButton(root);
            if (ClickIfPossible(b, log, "FightFail.Close"))
            {
                s_settlementHandledThisRun = true;
                s_outcomeThisRun = RunOutcome.Fail;
                return true;
            }
            return false;
        }
        return false;
    }

    private static bool TryHandleRoundRecruit(Action<string> log)
    {
        if (!IsPanelVisible(PanelId.RoundRecruit)) return false;
        Transform root = TryGetPanelViewRoot(PanelId.RoundRecruit);
        if (root == null) return false;

        // 判断单选/多选：
        // - 单选（pickNum<=1）：点选项 Toggle 会自动 ConfirmPickedNoPrompt()，不需要也不应该点“确认”按钮
        // - 多选（pickNum>1）：需要点确认按钮
        int pickNum = 1;
        try
        {
            if (RoundSkillContext.Current != null) pickNum = RoundSkillContext.Current.pickNum;
        }
        catch { pickNum = 1; }
        bool isSingleMode = pickNum <= 1;

        // RoundRecruit 有“自动超时选择/开战自动选择”的兜底，但为了自动化稳定，这里再加一层兜底：
        // - 单选：优先尝试选项；只有长时间卡住才走 onConfirm 兜底（模拟“已选中但事件未触发”的极端情况）
        // - 多选：允许更快地走 onConfirm 兜底
        TryForceConfirmRoundRecruitIfStuck(log, root, isSingleMode);

        if (isSingleMode)
        {
            // 单选：只选项，不点确认
            if (TrySelectOneRoundRecruitOption(root, log))
            {
                s_roundRecruitTriedSelectThisCtx = true;
                return true;
            }
            // 兜底：点第一个非 Refresh 的可交互按钮（避免误点刷新）
            Button any = FindFirstInteractableButtonExcludeNames(root, new[] { "RefreshBtn", "toggleMainContentBtn" });
            return ClickIfPossible(any, log, "RoundRecruit.SingleFallbackClick");
        }

        // 多选：优先点确认，否则选项，最后再点确认
        Button confirm = FindConfirmLikeButton(root);
        if (confirm != null && confirm.gameObject != null && confirm.gameObject.activeInHierarchy && confirm.interactable)
        {
            if (ClickIfPossible(confirm, log, "RoundRecruit.Confirm")) return true;
        }

        if (TrySelectOneRoundRecruitOption(root, log)) return true;
        if (ClickIfPossible(confirm, log, "RoundRecruit.Confirm")) return true;

        Button any2 = FindFirstInteractableButtonExcludeNames(root, new[] { "RefreshBtn", "toggleMainContentBtn" });
        return ClickIfPossible(any2, log, "RoundRecruit.FallbackClick");
    }

    private static void TryForceConfirmRoundRecruitIfStuck(Action<string> log, Transform root, bool isSingleMode)
    {
        try
        {
            var ctx = RoundSkillContext.Current;
            if (ctx == null) return;

            // 以 ctx 引用作为“这一轮招募”的唯一标识
            int h = 0;
            try { h = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(ctx); } catch { h = ctx.GetHashCode(); }
            if (h != s_roundRecruitCtxHash)
            {
                s_roundRecruitCtxHash = h;
                s_roundRecruitFirstSeenAt = Time.realtimeSinceStartup;
                s_roundRecruitForcedThisRun = false;
                s_roundRecruitTriedSelectThisCtx = false;
            }

            if (s_roundRecruitForcedThisRun) return;

            // 给 UI 一点时间走正常逻辑（单选：Toggle->自动确认；多选：Toggle->Confirm；以及自身的 TimeoutAutoPick）。
            // 单选更像“点一下就走”，这里把强制兜底延后，避免抢先 onConfirm。
            float stuckSeconds = isSingleMode ? 6.0f : 2.0f;
            if (Time.realtimeSinceStartup - s_roundRecruitFirstSeenAt < stuckSeconds) return;

            if (ctx.options == null || ctx.options.Count <= 0 || ctx.onConfirm == null)
            {
                s_roundRecruitForcedThisRun = true;
                log?.Invoke("[AutoFight] RoundRecruit SKIP: ctx invalid (options/onConfirm missing).");
                return;
            }

            // 单选：若从未尝试过选项，则先尝试一次选项再等（避免直接 onConfirm）
            if (isSingleMode && !s_roundRecruitTriedSelectThisCtx && root != null)
            {
                if (TrySelectOneRoundRecruitOption(root, log))
                {
                    s_roundRecruitTriedSelectThisCtx = true;
                    // 再等下一次循环看面板是否自动关闭
                    return;
                }
            }

            int need = Mathf.Clamp(ctx.pickNum, 1, ctx.options.Count);
            var picked = new System.Collections.Generic.List<RoundSkillOption>(need);
            for (int i = 0; i < need; i++)
            {
                var opt = ctx.options[i];
                if (opt != null) picked.Add(opt);
            }
            if (picked.Count <= 0)
            {
                s_roundRecruitForcedThisRun = true;
                log?.Invoke("[AutoFight] RoundRecruit SKIP: no valid option.");
                return;
            }

            s_roundRecruitForcedThisRun = true;
            log?.Invoke($"[AutoFight] RoundRecruit FORCE onConfirm (fallback): pickNum={ctx.pickNum} picked={picked.Count} (options={ctx.options.Count})");
            ctx.onConfirm.Invoke(picked);

            // 跳过招募后，确保推进到“回合战斗开始”：
            // - 某些流程可能仍停留在准备阶段（StopArrange 未触发/攻击未开始），这里补一刀确保进入攻击态。
            TryAdvanceToAttackAfterRecruitSkip(log);
        }
        catch (Exception e)
        {
            log?.Invoke("[AutoFight] RoundRecruit FORCE EX: " + e.GetType().Name + ":" + e.Message);
        }
    }

    private static void TryAdvanceToAttackAfterRecruitSkip(Action<string> log)
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null) return;

            // 已在攻击态就不动
            if (fm.data.isStart) return;

            // 尝试结束准备并开始攻击（与“点击开始战斗”效果一致，但不依赖 UI）
            fm.OnStopArrange();
            fm.OnStartAttack();
            log?.Invoke("[AutoFight] AdvanceToAttack after recruit skip (OnStopArrange -> OnStartAttack).");
        }
        catch (Exception e)
        {
            log?.Invoke("[AutoFight] AdvanceToAttack EX: " + e.GetType().Name + ":" + e.Message);
        }
    }

    private static bool TrySelectOneRoundRecruitOption(Transform root, Action<string> log)
    {
        try
        {
            var items = root.GetComponentsInChildren<RoundSkillOptionItem>(true);
            if (items == null || items.Length == 0) return false;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                if (it == null || it.gameObject == null) continue;
                if (!it.gameObject.activeInHierarchy) continue;

                // option item 里有 Toggle，直接打开它（会触发 RoundSkillView.OnToggleSelect）
                var tg = it.GetComponentInChildren<Toggle>(true);
                if (tg == null) continue;
                if (!tg.isActiveAndEnabled) continue;
                if (tg.isOn) continue;

                tg.isOn = true;
                s_nextClickTime = Time.realtimeSinceStartup + CLICK_COOLDOWN;
                log?.Invoke($"[AutoFight] RoundRecruit.SelectOption toggle={tg.gameObject.name} item={it.gameObject.name} path={GetTransformPath(it.transform)}");
                return true;
            }
        }
        catch { }
        return false;
    }

    private static Button FindConfirmLikeButton(Transform root)
    {
        if (root == null) return null;
        try
        {
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null) return null;

            // 1) name contains confirm
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                string n = b.gameObject.name ?? "";
                if (n.IndexOf("refresh", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("confirm", StringComparison.OrdinalIgnoreCase) >= 0) return b;
            }

            // 2) text contains “确认”
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                string n = b.gameObject.name ?? "";
                if (n.IndexOf("refresh", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                // TMP / Text
                var tmp = b.GetComponentInChildren<TMPro.TMP_Text>(true);
                string t = tmp != null ? (tmp.text ?? "") : "";
                if (string.IsNullOrEmpty(t))
                {
                    var tx = b.GetComponentInChildren<UnityEngine.UI.Text>(true);
                    t = tx != null ? (tx.text ?? "") : "";
                }
                if (t.IndexOf("确认", StringComparison.OrdinalIgnoreCase) >= 0) return b;
                if (t.IndexOf("confirm", StringComparison.OrdinalIgnoreCase) >= 0) return b;
            }
        }
        catch { }
        return null;
    }

    private static Button FindFirstInteractableButtonExcludeNames(Transform root, string[] excludeExactNames)
    {
        if (root == null) return null;
        try
        {
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null) return null;
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
                string n = b.gameObject.name ?? "";
                bool excluded = false;
                if (excludeExactNames != null)
                {
                    for (int k = 0; k < excludeExactNames.Length; k++)
                    {
                        if (n == excludeExactNames[k])
                        {
                            excluded = true;
                            break;
                        }
                    }
                }
                if (excluded) continue;
                return b;
            }
        }
        catch { }
        return null;
    }

    private static bool TryHandleThreeChoice(Action<string> log)
    {
        if (!IsPanelVisible(PanelId.ThreeChoice)) return false;
        Transform root = TryGetPanelViewRoot(PanelId.ThreeChoice);
        if (root == null) return false;

        // ThreeChoiceItem 的点击按钮在 "middle/ChoiceBox/*/Box/bg"
        Transform choiceBox = root.Find("middle/ChoiceBox");
        if (choiceBox != null)
        {
            // 找第一个可点击的 bg Button
            var btns = choiceBox.GetComponentsInChildren<Button>(true);
            if (btns != null)
            {
                for (int i = 0; i < btns.Length; i++)
                {
                    var b = btns[i];
                    if (b == null) continue;
                    if (!b.gameObject.activeInHierarchy) continue;
                    if (!b.interactable) continue;
                    return ClickIfPossible(b, log, "ThreeChoice.BuyFirst");
                }
            }
        }

        // 兜底：点任意可交互按钮
        Button any = FindFirstInteractableButton(root, preferNameContains: "bg");
        return ClickIfPossible(any, log, "ThreeChoice.ClickAny");
    }

    // ===== Speed / Move (Arrange like AI) =====
    private static void ForceSpeedIfPossible(Action<string> log, float targetSpeed)
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null) return;
            if (!fm.data.isStart) return;
            if (fm.data.isPause) return;
            targetSpeed = Mathf.Clamp(targetSpeed, 1f, 10f);

            if (Mathf.Abs(Time.timeScale - targetSpeed) < 0.01f && Mathf.Abs(fm.data.fightTimeSpeed - targetSpeed) < 0.01f)
            {
                return;
            }

            // Editor 自动化：不走“解锁/广告”链路，直接把当前局倍速标记为已解锁并应用目标倍速
            fm.data.isSpeedUnlocked = true;
            fm.OnFightTimeSpeed(targetSpeed);
            log?.Invoke($"[AutoFight] ForceSpeed=x{targetSpeed:F2}");
        }
        catch { }
    }

    private static bool IsFightBgReady()
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null) return false;
            var bg = fm.data.fightBgData;
            if (bg == null) return false;
            return bg.itemDatasA != null && bg.itemDatasA.Count > 0;
        }
        catch { return false; }
    }

    private static void AttemptMoveToBuffTileIfPending(Action<string> log, bool immediate)
    {
        try
        {
            if (!s_pendingMoveToBuffTileThisRun) return;

            // 只在“准备阶段可操作”时挪：战斗内 fightBtn 可见且可点
            if (!IsFightArrangeInteractable()) return;

            // 避免弹窗期间挪动（可能影响选择/遮罩）
            if (IsPanelVisible(PanelId.RoundRecruit) || IsPanelVisible(PanelId.ThreeChoice)) return;
            // 强约束：玩家三选一结果未确认前，不执行我方布阵策略。
            if (IsPlayerRoundSkillPending()) return;

            // immediate=true 用于刚进战斗时的首次尝试；否则节流避免每帧刷日志
            if (!immediate)
            {
                // 简单节流：每 0.5s 最多尝试一次
                if (Time.realtimeSinceStartup < s_nextClickTime) return;
            }

            s_moveToBuffAttemptCount++;
            bool ok = s_settings.allyArrange.enable
                ? TryMoveSquadByAllyGreedy(log)
                : TryMoveSquadToBuffTile(log);
            if (ok)
            {
                s_pendingMoveToBuffTileThisRun = false;
            }
            else
            {
                // 不要刷屏：失败时仅在前几次打印
                if (s_moveToBuffAttemptCount <= 3)
                {
                    log?.Invoke($"[AutoFight] MoveToBuffTile attempt={s_moveToBuffAttemptCount} failed (will retry while arrange).");
                }
                // 下一次尝试延后一点
                s_nextClickTime = Time.realtimeSinceStartup + 0.5f;
            }
        }
        catch { }
    }

    private static bool IsFightArrangeInteractable()
    {
        try
        {
            if (!IsPanelVisible(PanelId.Fight)) return false;
            Transform fightRoot = TryGetPanelViewRoot(PanelId.Fight);
            if (fightRoot == null) return false;
            Button start = FindButton(fightRoot, "bottom/btnBox/fightBtn") ?? FindButtonByNameContains(fightRoot, "fightBtn");
            if (start == null || start.gameObject == null) return false;
            return start.gameObject.activeInHierarchy && start.interactable;
        }
        catch { return false; }
    }

    private static bool TryMoveSquadByAllyGreedy(Action<string> log)
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null || fm.data.fightBgData == null) return false;
            var bg = fm.data.fightBgData;
            var listA = bg.itemDatasA;
            if (listA == null || listA.Count == 0) return false;

            bool includeAdTiles = ShouldIncludeAdTilesThisRound(log);

            var roleCells = new List<FightBgItemData>();
            var targetCells = new List<FightBgItemData>();

            for (int i = 0; i < listA.Count; i++)
            {
                var cell = listA[i];
                if (cell == null || cell.camp != ERoleCamp.A) continue;

                if (cell.IsEmpty())
                {
                    roleCells.Add(cell);
                    continue;
                }

                bool isAdTile = cell.HasCard() && cell.cardRef != null && (ECardTriggerType)cell.cardRef.triggerType == ECardTriggerType.Ad && !cell.isUseCard;
                if (!includeAdTiles && isAdTile) continue;
                targetCells.Add(cell);
            }

            if (roleCells.Count <= 0 || targetCells.Count <= 0) return false;

            var cfg = new MonsterArrangeConfig
            {
                weightCounter = s_settings.allyArrange.weightCounter,
                weightStats = s_settings.allyArrange.weightStats,
                formationFront = s_settings.allyArrange.formationFront,
                formationMiddle = s_settings.allyArrange.formationMiddle,
                formationBack = s_settings.allyArrange.formationBack,
                heroValueMultiplier = s_settings.allyArrange.heroValueMultiplier,
                tieJitterPermille = s_settings.allyArrange.tieJitterPermille
            };

            var planner = new MonsterArrangeGreedyPlanner(fm.data, cfg, ERoleCamp.A);
            var plans = planner.BuildPlan(roleCells, targetCells);
            if (plans == null || plans.Count <= 0) return false;

            bool moved = false;
            var soliderCenter = UnityEngine.Object.FindObjectOfType<SoliderCenter>();
            for (int i = 0; i < plans.Count; i++)
            {
                var plan = plans[i];
                if (plan == null || plan.sourceCell == null || plan.targetCell == null) continue;
                if (!plan.sourceCell.IsEmpty()) continue;
                if (plan.targetCell.IsEmpty()) continue;

                plan.targetCell.CopyAndReset(plan.sourceCell);
                bool adUsed = TryAutoActivateAdCard(plan.targetCell, log);
                if (adUsed) s_adTileUseCountThisRun++;
                soliderCenter?.CheckCardTriggerOnAddRolePublic(plan.targetCell);
                soliderCenter?.CheckCardTriggerOnAddRolePublic(plan.sourceCell);
                moved = true;

                string adTag = adUsed ? " ad=1" : "";
                log?.Invoke($"[AutoFight] AllyGreedyMove {plan.sourceCell.XY}->{plan.targetCell.XY} score={plan.score:F2}{adTag}");
            }

            return moved;
        }
        catch (Exception e)
        {
            log?.Invoke("[AutoFight] AllyGreedyMove EX: " + e.GetType().Name + ":" + e.Message);
            return false;
        }
    }

    private static bool ShouldIncludeAdTilesThisRound(Action<string> log)
    {
        if (!s_settings.adTilePolicy.enable) return true;

        float hpPct = GetHomeHpPct(ERoleCamp.A);
        float p = hpPct <= s_settings.adTilePolicy.hpThresholdPct
            ? s_settings.adTilePolicy.adUseProbWhenLowHp
            : s_settings.adTilePolicy.adUseProbWhenHighHp;
        bool useAd = UnityEngine.Random.value <= Mathf.Clamp01(p);
        log?.Invoke($"[AutoFight] AdPolicy hpPct={hpPct:P0} threshold={s_settings.adTilePolicy.hpThresholdPct:P0} p={p:F2} useAd={useAd}");
        return useAd;
    }

    private static float GetHomeHpPct(ERoleCamp camp)
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null) return 1f;
            var home = camp == ERoleCamp.A ? fm.data.homeA : fm.data.homeB;
            if (home == null || home.LifeData == null) return 1f;
            float max = home.LifeData.maxHP;
            if (max <= 0f) return 1f;
            return Mathf.Clamp01(home.LifeData.currHP / max);
        }
        catch
        {
            return 1f;
        }
    }

    private static bool TryMoveSquadToBuffTile(Action<string> log)
    {
        try
        {
            var fm = FightMgr.Instance;
            if (fm == null || fm.data == null || fm.data.fightBgData == null) return false;
            var bg = fm.data.fightBgData;
            var list = bg.itemDatasA;
            if (list == null || list.Count == 0) return false;

            // 目标：优先选“非广告触发”的卡牌格（避免弹广告/打断），且未使用过；
            // 若本回合只有广告卡，则退化选择广告卡，并由自动化直接标记激活（避免弹广告）。
            FightBgItemData dst = null;
            int buffAll = 0;
            int buffAd = 0;
            for (int pass = 0; pass < 2 && dst == null; pass++)
            {
                bool wantEmpty = (pass == 0);
                for (int i = 0; i < list.Count; i++)
                {
                    var d = list[i];
                    if (d == null) continue;
                    if (d.camp != ERoleCamp.A) continue;
                    if (!d.HasCard() || d.cardRef == null) continue;
                    buffAll++;
                    if (d.isUseCard) continue;
                    // 避免广告触发卡
                    if ((ECardTriggerType)d.cardRef.triggerType == ECardTriggerType.Ad)
                    {
                        buffAd++;
                        continue;
                    }
                    if (wantEmpty && d.roles != null && d.roles.Count > 0) continue;
                    dst = d;
                    break;
                }
            }

            if (dst == null)
            {
                // 若只有广告卡，允许选一个广告卡（满足“每回合都使用增益卡”）
                if (buffAll > 0 && buffAd == buffAll)
                {
                    for (int pass = 0; pass < 2 && dst == null; pass++)
                    {
                        bool wantEmpty = (pass == 0);
                        for (int i = 0; i < list.Count; i++)
                        {
                            var d = list[i];
                            if (d == null) continue;
                            if (d.camp != ERoleCamp.A) continue;
                            if (!d.HasCard() || d.cardRef == null) continue;
                            if (d.isUseCard) continue;
                            if ((ECardTriggerType)d.cardRef.triggerType != ECardTriggerType.Ad) continue;
                            if (wantEmpty && d.roles != null && d.roles.Count > 0) continue;
                            dst = d;
                            break;
                        }
                    }
                    if (dst != null)
                    {
                        log?.Invoke($"[AutoFight] MoveToBuffTile: only Ad buff tiles found, will use Ad tile by auto-activating. buffAll={buffAll} buffAd={buffAd}");
                    }
                }
                if (dst == null)
                {
                    log?.Invoke($"[AutoFight] MoveToBuffTile: no buff tile found. buffAll={buffAll} buffAd={buffAd}");
                    return false;
                }
            }

            // 源：找一个有兵的小队（尽量来自“无卡牌格”）
            FightBgItemData src = null;
            for (int pass = 0; pass < 2 && src == null; pass++)
            {
                bool preferNoCard = (pass == 0);
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list[i];
                    if (s == null) continue;
                    if (s == dst) continue;
                    if (s.camp != ERoleCamp.A) continue;
                    if (s.roles == null || s.roles.Count == 0) continue;
                    if (preferNoCard && s.HasCard()) continue;
                    src = s;
                    break;
                }
            }
            if (src == null)
            {
                log?.Invoke("[AutoFight] MoveToBuffTile: no source squad found, skip.");
                return false;
            }

            // 执行移动：若 dst 为空地块（id==0 或 roles==0），用 CopyAndReset；否则交换（对齐拖拽逻辑）
            var soliderCenter = UnityEngine.Object.FindObjectOfType<SoliderCenter>();
            if (dst.id == 0 || dst.roles == null || dst.roles.Count == 0)
            {
                dst.CopyAndReset(src);
                // 若是广告卡，自动标记激活，避免弹广告阻塞回归（仍满足“本回合使用增益卡”）
                if (TryAutoActivateAdCard(dst, log)) s_adTileUseCountThisRun++;
                soliderCenter?.CheckCardTriggerOnAddRolePublic(dst);
                soliderCenter?.CheckCardTriggerOnAddRolePublic(src);
                log?.Invoke($"[AutoFight] MoveToBuffTile: moved squad {src.XY} -> buff {dst.XY} card={dst.cardRef.id}");
                return true;
            }

            // swap
            FightBgItemData tmp = new FightBgItemData();
            tmp.Init();
            tmp.Copy(src);
            src.CopyAndUseRole(dst);
            dst.CopyAndUseRole(tmp);
            if (TryAutoActivateAdCard(dst, log)) s_adTileUseCountThisRun++;
            soliderCenter?.CheckCardTriggerOnAddRolePublic(dst);
            soliderCenter?.CheckCardTriggerOnAddRolePublic(src);
            log?.Invoke($"[AutoFight] MoveToBuffTile: swapped {src.XY} <-> {dst.XY} card={dst.cardRef.id}");
            return true;
        }
        catch (Exception e)
        {
            log?.Invoke("[AutoFight] MoveToBuffTile EX: " + e.GetType().Name + ":" + e.Message);
            return false;
        }
    }

    private static bool TryAutoActivateAdCard(FightBgItemData dst, Action<string> log = null)
    {
        try
        {
            if (dst == null || dst.cardRef == null) return false;
            if ((ECardTriggerType)dst.cardRef.triggerType != ECardTriggerType.Ad) return false;
            int cap = s_settings.battleMaxAdCountPerRun;
            if (cap >= 0 && s_adTileUseCountThisRun >= cap)
            {
                if (!s_battleAdCapLoggedThisRun)
                {
                    s_battleAdCapLoggedThisRun = true;
                    log?.Invoke($"[AutoFight] 战斗内广告次数达到上限，忽略后续广告格。cap={cap}");
                }
                return false;
            }
            dst.isActivated = true;
            dst.hasWatchedAd = true;
            return true;
        }
        catch { return false; }
    }

    private static IEnumerator CloseFightAndBackToMain(Action<string> log, float timeoutSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < timeoutSeconds)
        {
            HandlePopups(log);
            if (IsPanelVisible(PanelId.Main))
            {
                yield break;
            }
            // 若战斗面板仍在，尝试点结算/胜败关闭；否则直接回主界面
            if (!IsAnyPanelVisible(PanelId.FightBalance, PanelId.FightWin, PanelId.FightFail) && !IsPanelVisible(PanelId.Fight))
            {
                PanelOpen.Main();
            }
            yield return null;
        }
        log?.Invoke("[AutoFight] TIMEOUT: failed to return to Main.");
    }

    private static void TryClickStartFightButton(Action<string> log)
    {
        if (!IsPanelVisible(PanelId.Fight)) return;

        // RoundRecruit/ThreeChoice 期间不要点（容易和弹窗交互抢输入）
        if (IsPanelVisible(PanelId.RoundRecruit) || IsPanelVisible(PanelId.ThreeChoice)) return;
        // 强约束：玩家三选一结果未确认前，不允许开始战斗。
        if (IsPlayerRoundSkillPending()) return;

        Transform fightRoot = TryGetPanelViewRoot(PanelId.Fight);
        if (fightRoot == null) return;
        Button start = FindButton(fightRoot, "bottom/btnBox/fightBtn") ?? FindButtonByNameContains(fightRoot, "fightBtn");

        // 注意：这个 fightBtn 的语义是“结束准备/开始本回合”，每回合都会重新可点（FightUIMgr.StartReady->interactable=true）。
        // 不能用 MapData.isStart 来判断是否需要点（MapData.isStart 跨回合可能一直为 true）。
        if (start != null && start.gameObject != null && start.gameObject.activeInHierarchy && start.interactable)
        {
            ClickIfPossible(start, log, "FightStartBtn(Ready)");
        }
    }

    private static bool ClickIfPossible(Button btn, Action<string> log, string tag)
    {
        if (btn == null) return false;
        if (btn.gameObject == null) return false;
        if (!btn.gameObject.activeInHierarchy) return false;
        if (!btn.interactable) return false;
        int id = 0;
        try { id = btn.GetInstanceID(); } catch { id = 0; }
        if (id != 0 && id == s_lastClickedBtnId && Time.realtimeSinceStartup < s_nextClickTime + 0.5f) return false;

        s_lastClickedBtnId = id;
        s_nextClickTime = Time.realtimeSinceStartup + CLICK_COOLDOWN;
        Click(btn, log, tag);
        return true;
    }

    private static Button FindFirstInteractableButton(Transform root, string preferNameContains = null)
    {
        if (root == null) return null;
        try
        {
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null || btns.Length == 0) return null;
            // 1) prefer name match
            if (!string.IsNullOrEmpty(preferNameContains))
            {
                for (int i = 0; i < btns.Length; i++)
                {
                    var b = btns[i];
                    if (b == null || b.gameObject == null) continue;
                    if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
                    string n = b.gameObject.name ?? "";
                    if (n.IndexOf(preferNameContains, StringComparison.OrdinalIgnoreCase) >= 0) return b;
                }
            }
            // 2) any interactable
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                if (!b.gameObject.activeInHierarchy || !b.interactable) continue;
                return b;
            }
        }
        catch { }
        return null;
    }

    /// <summary>
    /// 更鲁棒的“面板可见”判断：
    /// - 只以 View.activeInHierarchy 为准（渲染层真正可见才可点击）
    /// - 不依赖 BasePanel.IsShow，避免 IsShow/active 状态失配导致“假可见/假不可见”
    /// </summary>
    private static bool IsPanelVisible(PanelId id)
    {
        try
        {
            if (PanelMgr.Instance == null) return false;
            var dic = PanelMgr.Instance.GetPanelList();
            if (dic == null) return false;
            if (!dic.TryGetValue(id, out BasePanel p) || p == null) return false;
            var v = p.View;
            if (v == null || v.gameObject == null) return false;
            return v.gameObject.activeInHierarchy;
        }
        catch { return false; }
    }

    private static bool IsAnyPanelVisible(params PanelId[] ids)
    {
        if (ids == null) return false;
        for (int i = 0; i < ids.Length; i++)
        {
            if (IsPanelVisible(ids[i])) return true;
        }
        return false;
    }

    private static Button FindMainLevelFightButton(Action<string> log)
    {
        try
        {
            Transform mainRoot = TryGetPanelViewRoot(PanelId.Main);
            if (mainRoot == null) return null;

            // 只在当前 Main 面板根节点下找，避免拿到上一局残留/缓存的 MainLevelView。
            // 注意：Main 面板可能缓存多个 MainLevelView（不同 tab/历史实例），不能只取第一个，否则可能拿到 inactive 的。
            MainLevelView[] views = mainRoot.GetComponentsInChildren<MainLevelView>(true);
            if (views == null || views.Length == 0)
            {
                // 尝试先切到 Fight tab，再找一次
                TrySelectMainFightTab(log);
                views = mainRoot.GetComponentsInChildren<MainLevelView>(true);
            }
            if (views == null || views.Length == 0)
            {
                DumpButtonsContains(mainRoot, "fight", log);
                return null;
            }

            // 诊断：如果在 Main 面板根节点下存在多个 MainLevelView，很可能是缓存/残留导致自动化点错对象。
            // 这里打 Error（每局最多一次）并输出每个实例的 active/path，方便你直接定位。
            if (views.Length > 1 && !s_loggedMultiMainLevelViewThisRun)
            {
                s_loggedMultiMainLevelViewThisRun = true;
                DumpMultiMainLevelViewsError(mainRoot, views, log);
            }

            // 优先选 active 的 MainLevelView；否则退回第一个
            MainLevelView mlv = null;
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != null && views[i].gameObject != null && views[i].gameObject.activeInHierarchy)
                {
                    mlv = views[i];
                    break;
                }
            }
            if (mlv == null) mlv = views[0];
            if (mlv == null) return null;

            Button btn = FindButton(mlv.transform, "middle/fightBtn");
            if (btn != null && btn.gameObject.activeInHierarchy)
            {
                log?.Invoke($"[AutoFight] MainFightBtn found via path on MainLevelView active={mlv.gameObject.activeInHierarchy} path={GetTransformPath(mlv.transform)}");
                return btn;
            }

            Button byName = FindButtonByNameContains(mlv.transform, "fightBtn");
            if (byName != null && byName.gameObject.activeInHierarchy)
            {
                log?.Invoke($"[AutoFight] MainFightBtn found via scan on MainLevelView active={mlv.gameObject.activeInHierarchy} path={GetTransformPath(mlv.transform)}");
                return byName;
            }

            // 再兜底：在 mainRoot 下全局找 “fightBtn”（可能按钮不在 MainLevelView 上）
            Button global = FindButtonByNameContains(mainRoot, "fightBtn");
            if (global != null && global.gameObject.activeInHierarchy)
            {
                log?.Invoke($"[AutoFight] MainFightBtn found via global scan path={GetTransformPath(global.transform)}");
                return global;
            }

            DumpButtonsContains(mainRoot, "fight", log);
            return null;
        }
        catch
        {
            return null;
        }
    }

    private static void DumpMultiMainLevelViewsError(Transform mainRoot, MainLevelView[] views, Action<string> log)
    {
        try
        {
            int count = views != null ? views.Length : 0;
            string msg = $"[AutoFight] ERROR: Multiple MainLevelView found under PanelId.Main root. count={count} mainRootPath={GetTransformPath(mainRoot)}\n";
            for (int i = 0; i < count; i++)
            {
                var v = views[i];
                if (v == null || v.gameObject == null)
                {
                    msg += $"  - [{i}] <null>\n";
                    continue;
                }
                msg += $"  - [{i}] activeInHierarchy={v.gameObject.activeInHierarchy} name={v.gameObject.name} path={GetTransformPath(v.transform)}\n";
            }
            Debug.LogError(msg);
            log?.Invoke(msg);
        }
        catch { }
    }

    /// <summary>
    /// 强制选择主界面 Fight Tab（EMainTab.Fight=1）。
    /// </summary>
    private static void TrySelectMainFightTab(Action<string> log)
    {
        try
        {
            Transform mainRoot = TryGetPanelViewRoot(PanelId.Main);
            if (mainRoot == null) return;

            // 最稳：直接通过 TabControl 选中 index=(int)EMainTab.Fight
            // TabControl.SelectIndex 走内部 handler(MainMgr.OnChangeTab) 切换页面，不依赖按钮名字/层级。
            var tab = mainRoot.GetComponentInChildren<TabControl>(true);
            if (tab != null)
            {
                int fightIndex = (int)EMainTab.Fight; // 0=Store, 1=Fight, 2=Solider
                if (tab.TabBtn != null && tab.TabBtn.Count > fightIndex && fightIndex >= 0)
                {
                    tab.SelectIndex = fightIndex;
                    log?.Invoke($"[AutoFight] Select Main Tab -> Fight (index={fightIndex})");
                    return;
                }
            }

            // 兜底：按按钮 name 匹配 enum 值（MainViewBottom.Init 会把 btn.name 设为 (int)EMainTab）
            string fightName = ((int)EMainTab.Fight).ToString();
            Button byName = FindButtonByNameEquals(mainRoot, fightName);
            if (byName != null)
            {
                ClickIfPossible(byName, log, "Main.Tab(FightByName)");
            }
        }
        catch { }
    }

    private static void DumpButtonsContains(Transform root, string contains, Action<string> log, int limit = 20)
    {
        if (log == null || root == null || string.IsNullOrEmpty(contains)) return;
        try
        {
            int printed = 0;
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null) return;
            for (int i = 0; i < btns.Length && printed < limit; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                string n = b.gameObject.name ?? "";
                if (n.IndexOf(contains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    log.Invoke($"[AutoFight][DumpButtons] name={n} active={b.gameObject.activeInHierarchy} interactable={b.interactable} path={GetTransformPath(b.transform)}");
                    printed++;
                }
            }
        }
        catch { }
    }

    private static string GetTransformPath(Transform t)
    {
        if (t == null) return "<null>";
        string p = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            p = t.name + "/" + p;
        }
        return p;
    }

    private static Transform TryGetPanelViewRoot(PanelId id)
    {
        try
        {
            var dic = PanelMgr.Instance != null ? PanelMgr.Instance.GetPanelList() : null;
            if (dic == null) return null;
            if (!dic.TryGetValue(id, out var p) || p == null) return null;
            var v = p.View;
            if (v == null || v.gameObject == null) return null;
            return v.transform;
        }
        catch
        {
            return null;
        }
    }

    private static int GetCurrentLevel()
    {
        try
        {
            if (LevelMgr.Instance != null && LevelMgr.Instance.data != null && LevelMgr.Instance.data.levelRef != null)
            {
                return Mathf.Max(0, LevelMgr.Instance.data.levelRef.level);
            }
        }
        catch { }
        return 0;
    }

    private static int GetCurrentRoundCount()
    {
        try
        {
            if (FightMgr.Instance != null && FightMgr.Instance.data != null && FightMgr.Instance.data.enemyData != null)
            {
                return Mathf.Max(0, FightMgr.Instance.data.enemyData.choiceNums);
            }
        }
        catch { }
        return 0;
    }

    private static IEnumerator WaitPanelShown(PanelId id, Action<string> log, float timeoutSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < timeoutSeconds)
        {
            try
            {
                // HasPanel 只看 IsShow；这里用更鲁棒的“可见判定”
                if (IsPanelVisible(id))
                {
                    yield break;
                }
            }
            catch { }
            yield return null;
        }
        log?.Invoke($"[AutoFight] TIMEOUT: Panel not shown id={id} timeout={timeoutSeconds}s");
    }

    private static IEnumerator WaitUntil(Func<bool> cond, Action<string> log, float timeoutSeconds, string tag)
    {
        float t0 = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - t0 < timeoutSeconds)
        {
            bool ok = false;
            try { ok = cond != null && cond(); } catch { ok = false; }
            if (ok) yield break;
            yield return null;
        }
        log?.Invoke($"[AutoFight] TIMEOUT: {tag} timeout={timeoutSeconds}s");
    }

    private static IEnumerator WaitAndHandleFirstRoundRecruit(Action<string> log, float waitSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        bool seenRecruit = false;
        while (Time.realtimeSinceStartup - t0 < Mathf.Max(0f, waitSeconds))
        {
            if (s_stopRequested) yield break;

            bool rr = IsPanelVisible(PanelId.RoundRecruit);
            bool tc = IsPanelVisible(PanelId.ThreeChoice);
            if (rr || tc)
            {
                seenRecruit = true;
                HandlePopups(log);
            }
            else if (seenRecruit)
            {
                // 已经出现并处理完，提前结束等待。
                yield break;
            }

            yield return null;
        }
    }

    private static IEnumerator WaitPlayerRoundSkillResolved(Action<string> log, float timeoutSeconds)
    {
        float t0 = Time.realtimeSinceStartup;
        bool waitingLogged = false;
        while (Time.realtimeSinceStartup - t0 < Mathf.Max(0f, timeoutSeconds))
        {
            if (s_stopRequested) yield break;

            bool pending = IsPlayerRoundSkillPending();
            bool rr = IsPanelVisible(PanelId.RoundRecruit);
            bool tc = IsPanelVisible(PanelId.ThreeChoice);
            if (!pending && !rr && !tc)
            {
                yield break;
            }

            if (!waitingLogged)
            {
                waitingLogged = true;
                log?.Invoke("[AutoFight] Waiting player round-skill confirm before start.");
            }
            HandlePopups(log);
            yield return null;
        }
        if (IsPlayerRoundSkillPending())
        {
            log?.Invoke("[AutoFight] WARN: player round-skill still pending after wait timeout.");
        }
    }

    private static bool IsPlayerRoundSkillPending()
    {
        try
        {
            // 仅在三选一相关面板可见时视为“待确认”。
            // 这样可避免 RoundSkillContext 静态残留导致后续回合被永久阻塞。
            bool rr = IsPanelVisible(PanelId.RoundRecruit);
            bool tc = IsPanelVisible(PanelId.ThreeChoice);
            if (!rr && !tc) return false;
            return RoundSkillContext.Current != null || rr || tc;
        }
        catch
        {
            return false;
        }
    }

    private static Button FindButton(Transform root, string relativePath)
    {
        if (root == null || string.IsNullOrEmpty(relativePath)) return null;
        Transform t = root.Find(relativePath);
        if (t == null) return null;
        return t.GetComponent<Button>();
    }

    private static Button FindButtonByNameEquals(Transform root, string exactName)
    {
        if (root == null || string.IsNullOrEmpty(exactName)) return null;
        try
        {
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null) return null;
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                if ((b.gameObject.name ?? "") == exactName) return b;
            }
        }
        catch { }
        return null;
    }

    private static Button FindButtonByNameContains(Transform root, string namePart)
    {
        if (root == null || string.IsNullOrEmpty(namePart)) return null;
        try
        {
            var btns = root.GetComponentsInChildren<Button>(true);
            if (btns == null) return null;
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (b == null || b.gameObject == null) continue;
                var n = b.gameObject.name ?? "";
                if (n.IndexOf(namePart, StringComparison.OrdinalIgnoreCase) >= 0) return b;
            }
        }
        catch { }
        return null;
    }

    private static void Click(Button btn, Action<string> log, string tag)
    {
        if (btn == null)
        {
            log?.Invoke($"[AutoFight] CLICK FAIL: {tag} btn is null");
            return;
        }
        try
        {
            log?.Invoke($"[AutoFight] CLICK: {tag} name={btn.gameObject.name} activeInHierarchy={btn.gameObject.activeInHierarchy} interactable={btn.interactable}");
            btn.onClick?.Invoke();
        }
        catch (Exception e)
        {
            log?.Invoke($"[AutoFight] CLICK EX: {tag} ex={e.GetType().Name}:{e.Message}\n{e.StackTrace}");
        }
    }
}
#endif

