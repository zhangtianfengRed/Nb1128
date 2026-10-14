using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-08-17 11:14
/// </summary>
public class FightPanel : BasePanel
{
    private int analyticsFrameToken;
    public override void Init()
    {
        base.Init();
        this.InitView<FightView>("Fight/FightUI", GameUI.Instance.sceneUI);

        this.InitScenes<FightScene>("Prefab/Fight/FightScenes", "Fight");

    }
    /// <summary>
    /// 
    /// </summary>
    private FightScene GetScene()
    {
        return this.scene as FightScene;
    }
    private FightView GetView()
    {
        return this.view as FightView;
    }
    public override void Show()
    {
        // FightMgr.Instance.OnPrepare();

        base.Show();

        // FightMgr.Instance.ChangeJoyStick += this.OnChangeJoyStick;
        FightMgr.Instance.StartFight += OnStartFight;
        FightMgr.Instance.EndFight += OnEndFight;
        // FightMgr.Instance.StartNextLevelStep += this.OnStartNextLevelStep;
        FightMgr.Instance.StartAttack += this.OnStartAttack;
        FightMgr.Instance.StopAttack += this.OnStopAttack;
        FightMgr.Instance.LevelStepEnd += this.OnLevelStepEnd;
        // FightMgr.Instance.LevelStepStart += this.OnLevelStepStart;
        FightMgr.Instance.EnterLevelResult += this.OnEnterLevelResult;
        FightMgr.Instance.StartArrange += this.OnStartArrange;
        FightMgr.Instance.StopArrange += this.OnStopArrange;

        FightUIMgr.Instance.ChangeJoyStick += this.OnChangeJoyStick;


        // float time = 2f;
        // LoadingView.ShowView(time, OnShow);
        // 延迟到下一帧（unscaled）再真正开始战斗：
        // - 避免进入战斗时仍有 Loading/过渡 UI 覆盖，导致 RoundSkill 等战斗内 UI 在遮罩期提前弹出/超时
        // - 也避免 PanelOpen.Fight() 调用链中“同步触发大量战斗逻辑”造成的时序问题
        // 兜底：先移除旧的同回调任务，防止历史残留导致“回到主界面后又启动战斗”
        TimeManager.Instance.RemoveLoop(this.OnStart);
        TimeManager.Instance.OnceUnscaled(0f, this.OnStart);
    }
    public override void Hide()
    {
        analyticsFrameToken++;
        TencentAdsMgr.Instance.TrackLevelResult(EFightBalanceType.Out);
        base.Hide();

        // 兜底：若面板 Show 后立刻被关闭（切场/返回/异常退出），
        // OnceUnscaled(0) 仍可能在下一帧触发，导致退出后又启动战斗逻辑。
        TimeManager.Instance.RemoveLoop(this.OnStart);

        // 离开战斗：切回主界面背景音乐（6001）
        SoundMgr.Instance.OnChangeBgMusic(true);

        // FightMgr.Instance.ChangeJoyStick -= this.OnChangeJoyStick;
        FightMgr.Instance.StartFight -= OnStartFight;
        FightMgr.Instance.EndFight -= OnEndFight;
        // FightMgr.Instance.StartNextLevelStep -= this.OnStartNextLevelStep;
        FightMgr.Instance.StartAttack -= this.OnStartAttack;
        FightMgr.Instance.StopAttack -= this.OnStopAttack;
        FightMgr.Instance.LevelStepEnd -= this.OnLevelStepEnd;
        // FightMgr.Instance.LevelStepStart -= this.OnLevelStepStart;
        FightMgr.Instance.EnterLevelResult -= this.OnEnterLevelResult;
        FightMgr.Instance.StartArrange -= this.OnStartArrange;
        FightMgr.Instance.StopArrange -= this.OnStopArrange;
        FightUIMgr.Instance.ChangeJoyStick -= this.OnChangeJoyStick;

        // FightMgr.Instance.OnEndFight();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStart()
    {
        // 关键兜底：若面板已被关闭/隐藏（例如切场到 Main），则直接忽略这次“下一帧启动”回调。
        // 这能防止定时器晚到导致在主界面环境启动战斗链路，引发空指针/状态错乱。
        if (!this.isShow)
        {
            return;
        }

        // 进入战斗：切换战斗背景音乐（6002）
        try
        {
            SoundMgr.Instance.OnChangeBgMusic(false);
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStart] step=ChangeBgMusic failed\n" +
                $"ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
            return;
        }

        try
        {
            var fm = FightMgr.Instance;
            // 关键状态打印：用于判断是否出现“Mgr 未初始化/被清空”的异常
            bool dataNull = (fm == null || fm.data == null);
            bool enemyMgrNull = (fm == null || fm.enemyMgr == null);
            bool collMgrNull = (fm == null || fm.currCollMgr == null);
            if (fm == null || dataNull || enemyMgrNull || collMgrNull)
            {
                Debug.LogError(
                    "[FightPanel.OnStart] FightMgr not ready before OnStartFight\n" +
                    $"FightMgrNull={(fm == null)} dataNull={dataNull} enemyMgrNull={enemyMgrNull} currCollMgrNull={collMgrNull}"
                );
            }

            fm.OnStartFight();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStart] step=OnStartFight failed\n" +
                $"ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
            return;
        }

        try
        {
            FightMgr.Instance.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStart] step=OnStartArrange failed\n" +
                $"ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
            return;
        }

        // PanelOpen.FightMall();
        // FightMgr.Instance.OnStartNextLevelStep();

        // FightMgr.Instance.OnStartAttack();

        // PanelOpen.ThreeChoice();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeJoyStick(Vector2 vector2)
    {
        this.GetScene().OnChangeJoyStick(vector2);
    }
    private void OnEnterLevelResult(bool flag)
    {
        this.GetScene().OnEnterLevelResult(flag);
        this.GetView().OnEnterLevelResult(flag);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartNextLevelStep()
    {
        this.GetScene().OnStartNextLevelStep();
        this.GetView().OnStartNextLevelStep();

        // FightPVPStartEffect.GetView(FightMgr.Instance.OnStartAttack, 3);
        // CountdownView.ShowView(FightMgr.Instance.OnStartAttack, 3);
        // if (!GuideMgr.Instance.OnStartGuideById(EGuideId.StartId, FightMgr.Instance.OnStartAttack))
        {
            // FightMgr.Instance.OnStartFight();
            // TimeManager.Instance.FrameOnce(1, FightMgr.Instance.OnStartAttack);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnStartArrange()
    {
        // 微信小游戏无行号：这里分段捕获，定位是 Scene 还是 View 侧抛异常
        var sc = this.GetScene();
        var vw = this.GetView();
        if (sc == null)
        {
            Debug.LogError("[FightPanel.OnStartArrange] scene is null");
        }
        if (vw == null)
        {
            Debug.LogError("[FightPanel.OnStartArrange] view is null");
        }
        try
        {
            sc?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStartArrange] step=scene.OnStartArrange failed\n" +
                $"sceneNull={(sc == null)} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
        }
        try
        {
            vw?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStartArrange] step=view.OnStartArrange failed\n" +
                $"viewNull={(vw == null)} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
        }

        // The arrange phase has created the map, units and interaction UI.  Report
        // immediately: direct-play preloading can be judged as timed out before a
        // deferred frame callback is executed by the host container.
        DouyinSDKMgr.Instance.ReportFeedBattleReady();
    }
    private void OnStopArrange()
    {
        // 分段捕获：避免任一侧 NRE 直接中断，导致“点击开始后卡死/不能操作”
        var sc = this.GetScene();
        var vw = this.GetView();
        if (sc == null) Debug.LogError("[FightPanel.OnStopArrange] scene is null");
        if (vw == null) Debug.LogError("[FightPanel.OnStopArrange] view is null");
        try
        {
            sc?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStopArrange] step=scene.OnStopArrange failed\n" +
                $"sceneNull={(sc == null)} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
        }
        try
        {
            vw?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "[FightPanel.OnStopArrange] step=view.OnStopArrange failed\n" +
                $"viewNull={(vw == null)} ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}"
            );
        }
    }
    public void OnStartAttack()
    {
        this.GetScene().OnStartAttack();
        this.GetView().OnStartAttack();
    }
    public void OnStopAttack()
    {
        this.GetScene().OnStopAttack();
        this.GetView().OnStopAttack();
    }
    public void OnLevelStepEnd()
    {
        this.GetScene().OnLevelStepEnd();
        this.GetView().OnLevelStepEnd();
    }
    public void OnLevelStepStart()
    {
        this.GetScene().OnLevelStepStart();
        this.GetView().OnLevelStepStart();
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnStartFight()
    {
        this.GetScene().OnStartFight();
        this.GetView().OnStartFight();
        this.GetView().StartCoroutine(ReportBattleFirstFrame(++analyticsFrameToken));
        // this.bulletCenter.OnStartFight();

        // FightMgr.Instance.OnStartNextLevelStep();

        // PanelOpen.FightMall();
    }
    private System.Collections.IEnumerator ReportBattleFirstFrame(int token)
    {
        yield return new WaitForEndOfFrame();
        if (token == analyticsFrameToken && this.isShow && FightMgr.Instance.data.isStart)
            TencentAdsMgr.Instance.TrackLevelEnter();
    }
    public void OnEndFight()
    {
        this.GetScene().OnEndFight();
        this.GetView().OnEndFight();
        // this.bulletCenter.OnEndFight();
    }
}
