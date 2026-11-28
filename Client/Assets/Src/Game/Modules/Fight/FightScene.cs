using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-09-19 18:25
/// </summary>
public class FightScene : BaseScene
{
    protected MapData mapData;
    private FightMgr fightCheckOwner;
    private GameObject fightCheckSceneContainer;
    //
    private EnemyCenter enemyCenter;
    private BulletCenter bulletCenter;
    // private BarbetteCenter barbetteCenter;
    private PropCenter propCenter;
    private SkillCenter skillCenter;
    private FightBgCenter fightBgCenter;
    private BuffCenter buffCenter;
    private FightBloodStains bloodStains;
    // private HomeCenter homeCenter;

    public override void Init()
    {
        base.Init();

        // GameObject gameObject = new GameObject();
        // gameObject.transform.SetParent(this.transform);
        // gameObject.name = "Others";
        this.bloodStains = GetComponent<FightBloodStains>();
        this.fightCheckOwner = FightMgr.Instance;
        this.mapData = this.fightCheckOwner.data;
        this.fightCheckSceneContainer = this.transform.Find("Others").gameObject;
        this.mapData.enemyData.sceneContainer = this.fightCheckSceneContainer;


        this.enemyCenter = this.gameObject.AddComponent<EnemyCenter>();
        this.enemyCenter.Init();
        this.bulletCenter = this.gameObject.AddComponent<BulletCenter>();
        this.bulletCenter.Init();
        // this.barbetteCenter = this.gameObject.AddComponent<BarbetteCenter>();
        // this.barbetteCenter.Init();
        this.propCenter = this.gameObject.AddComponent<PropCenter>();
        this.propCenter.Init();
        this.skillCenter = this.gameObject.AddComponent<SkillCenter>();
        this.skillCenter.Init();
        this.fightBgCenter = this.gameObject.AddComponent<FightBgCenter>();
        this.fightBgCenter.Init();
        this.buffCenter = this.gameObject.AddComponent<BuffCenter>();
        this.buffCenter.Init();
        // this.homeCenter = this.gameObject.AddComponent<HomeCenter>();
        // this.homeCenter.Init();

        // this.parent = this.gameObject;
    }
    public override void Show()
    {
        // this.transform.localScale = Vector3.one;

        base.Show();
        // this.homeCenter.Show();
        this.enemyCenter.Show();
        this.bulletCenter.Show();
        // this.barbetteCenter.Show();
        this.propCenter.Show();
        this.skillCenter.Show();
        this.fightBgCenter.Show();
        this.buffCenter.Show();

        GameUI.Instance.OnResetCamera();
        this.transform.position = Vector3.zero;
        this.gameObject.SetActive(true);
        // TimeManager.Instance.RemoveTask(this.DoHide);



    }
    public override void Hide()
    {
        this.bloodStains?.Clear();
        this.fightCheckOwner?.StopFightCheckForScene(this.fightCheckSceneContainer);
        // this.homeCenter.Hide();
        this.enemyCenter.Hide();
        this.bulletCenter.Hide();
        // this.barbetteCenter.Hide();
        this.propCenter.Hide();
        this.skillCenter.Hide();
        this.fightBgCenter.Hide();
        this.buffCenter.Hide();

        base.Hide();

        // this.transform.localScale = Vector3.zero;
        this.gameObject.SetActive(false);

        // TimeManager.Instance.Once(0.5f, this.DoHide);
        // this.transform.position = new Vector3(300, 0, 0);


    }
#if UNITY_EDITOR
    private void Update()
    {
        if (!this.isShow || !Input.GetKeyDown(KeyCode.Space)) return;

        FightMgr fight = this.fightCheckOwner;
        MapData data = fight?.data;
        if (data == null || data != this.mapData || !data.isStart ||
            data.enemyData?.sceneContainer != this.fightCheckSceneContainer ||
            data.homeA == null || data.homeB == null ||
            data.homeA.State == EFightRoleState.Die || data.homeB.State == EFightRoleState.Die ||
            data.fightStatisticsDate == null || data.fightStatisticsDate.levelResult != 0) return;

        fight.OnEndFight(EFightBalanceType.Win);
        fight.OnEnterLevelResult(true);
        PanelOpen.FightBalance(EFightBalanceType.Win);
    }
#endif

    private void OnDestroy()
    {
        this.fightCheckOwner?.StopFightCheckForScene(this.fightCheckSceneContainer);
    }

    public void OnEnterLevelResult(bool flag)
    {
        this.enemyCenter.OnEnterLevelResult(flag);
        this.fightBgCenter.OnEnterLevelResult(flag);

    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartNextLevelStep()
    {
        // this.homeCenter.OnStartNextLevelStep();
        this.enemyCenter.OnStartNextLevelStep();
        this.fightBgCenter.OnStartNextLevelStep();
    }
    public void OnChangeJoyStick(Vector2 vector2)
    {
        this.enemyCenter.OnChangeJoyStick(vector2);
        this.fightBgCenter.OnChangeJoyStick(vector2);
    }

    public void OnStartArrange()
    {
        try
        {
            if (this.enemyCenter == null)
            {
                Debug.LogError("[FightScene.OnStartArrange] enemyCenter is null");
            }
            this.enemyCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightScene.OnStartArrange] step=enemyCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        try
        {
            if (this.fightBgCenter == null)
            {
                Debug.LogError("[FightScene.OnStartArrange] fightBgCenter is null");
            }
            this.fightBgCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightScene.OnStartArrange] step=fightBgCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

    }
    public void OnStopArrange()
    {
        // 分段捕获：避免任一模块异常直接中断，导致“点击开始后流程卡住”
        try
        {
            if (this.enemyCenter == null) Debug.LogError("[FightScene.OnStopArrange] enemyCenter is null");
            this.enemyCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightScene.OnStopArrange] step=enemyCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.fightBgCenter == null) Debug.LogError("[FightScene.OnStopArrange] fightBgCenter is null");
            this.fightBgCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[FightScene.OnStopArrange] step=fightBgCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

    }
    public void OnStartAttack()
    {
        this.bloodStains?.BeginFight();
        // this.homeCenter.OnStartAttack();
        this.enemyCenter.OnStartAttack();
        this.fightBgCenter.OnStartAttack();
    }
    public void OnStopAttack()
    {
        this.bloodStains?.Clear();

        // this.homeCenter.OnStopAttack();
        this.enemyCenter.OnStopAttack();
        this.fightBgCenter.OnStopAttack();
        this.bulletCenter.OnStopAttack();
    }
    public void OnLevelStepStart()
    {
        this.propCenter.OnLevelStepStart();
        this.enemyCenter.OnLevelStepStart();
        this.fightBgCenter.OnLevelStepStart();
    }
    public void OnLevelStepEnd()
    {
        this.propCenter.OnLevelStepEnd();
        this.enemyCenter.OnLevelStepEnd();
        this.fightBgCenter.OnLevelStepEnd();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnStartFight()
    {
        this.transform.Find("Preload").gameObject.SetActive(false);

        // this.homeCenter.OnStartFight();
        this.fightBgCenter.OnStartFight();
        this.enemyCenter.OnStartFight();
        this.bulletCenter.OnStartFight();
        // this.barbetteCenter.OnStartFight();
        this.propCenter.OnStartFight();
        this.skillCenter.OnStartFight();
        this.buffCenter.OnStartFight();

    }
    public void OnEndFight()
    {
        this.bloodStains?.Clear();
        // this.homeCenter.OnEndFight();
        this.enemyCenter.OnEndFight();
        this.bulletCenter.OnEndFight();
        // this.barbetteCenter.OnEndFight();
        this.propCenter.OnEndFight();
        this.skillCenter.OnEndFight();
        this.fightBgCenter.OnEndFight();
        this.buffCenter.OnEndFight();
    }
}
