using UnityEngine;
/// <summary>
/// 敌方
/// 长工
/// 2023-08-17 11:27
/// </summary>
public class EnemyCenter : BaseFightCenter
{
    public bool TrySpawnBattleReinforcement(FightBgItemData cell, SoliderRef reference)
    {
        BaseLivingCenter center = cell.camp == ERoleCamp.A ? (BaseLivingCenter)this.soliderCenter : this.monsterCenter;
        return center != null && center.TrySpawnBattleReinforcement(cell, reference);
    }

    //
    private HeroCenter heroCenter;
    private MonsterCenter monsterCenter;
    private HomeCenter homeCenter;
    public SoliderCenter soliderCenter; // 改为public以便外部访问

    public override void Init()
    {
        base.Init();

        this.heroCenter = this.transform.Find("Heros").gameObject.AddComponent<HeroCenter>();
        this.heroCenter.Init();
        if (GuideMgr.Instance.IsFirstFight())
        {
            this.monsterCenter = this.transform.Find("Monsters").gameObject.AddComponent<GuideMonsterCenter>();
        }
        else
        {
            this.monsterCenter = this.transform.Find("Monsters").gameObject.AddComponent<MonsterCenter>();
        }

        this.monsterCenter.Init();
        this.homeCenter = this.transform.Find("Home").gameObject.AddComponent<HomeCenter>();
        this.homeCenter.Init();
        if (GuideMgr.Instance.IsFirstFight())
        {
            this.soliderCenter = this.transform.Find("Heros").gameObject.AddComponent<GuideSoliderCenter>();
        }
        else
        {
            this.soliderCenter = this.transform.Find("Heros").gameObject.AddComponent<SoliderCenter>();
        }
        this.soliderCenter.Init();

    }
    public override void Show()
    {
        base.Show();
        this.heroCenter.Show();
        this.monsterCenter.Show();
        this.homeCenter.Show();
        this.soliderCenter.Show();

    }
    public override void Hide()
    {
        base.Hide();
        this.heroCenter.Hide();
        this.monsterCenter.Hide();
        this.homeCenter.Hide();
        this.soliderCenter.Hide();

    }
    public override void OnEnterLevelResult(bool flag)
    {
        base.OnEnterLevelResult(flag);
        this.heroCenter.OnEnterLevelResult(flag);
        this.monsterCenter.OnEnterLevelResult(flag);
        this.homeCenter.OnEnterLevelResult(flag);
        this.soliderCenter.OnEnterLevelResult(flag);
    }
    public override void OnStartNextLevelStep()
    {
        base.OnStartNextLevelStep();
        this.monsterCenter.OnStartNextLevelStep();
        this.heroCenter.OnStartNextLevelStep();
        this.homeCenter.OnStartNextLevelStep();
        this.soliderCenter.OnStartNextLevelStep();
    }
    public override void OnChangeJoyStick(Vector2 vector2)
    {
        base.OnChangeJoyStick(vector2);
        this.heroCenter.OnChangeJoyStick(vector2);
        // this.monsterCenter.OnChangeJoyStick(vector2);

    }
    public override void OnStartArrange()
    {
        base.OnStartArrange();
        try { this.mapData?.enemyData?.ClearRoundPlayerInitUnitSnapshot(); } catch { }

        // 微信小游戏无行号：分段捕获，定位到底是哪个 center / RoundSkill 抛空指针

        // RoundSkill：必须在 MonsterCenter/SoliderCenter 重建阵容之前触发。
        // 否则敌方（camp B）本轮已完成重建，后续即便 AI 选中了也只会写数据，导致“这一轮看起来没选”。
        try
        {
            if (FightMgr.Instance == null)
            {
                Debug.LogError("[EnemyCenter.OnStartArrange] FightMgr.Instance is null");
            }
            else if (FightMgr.Instance.roundSkillMgr == null)
            {
                Debug.LogError("[EnemyCenter.OnStartArrange] FightMgr.roundSkillMgr is null");
            }
            else
            {
                FightMgr.Instance.roundSkillMgr.TryStartForRound(this.soliderCenter);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStartArrange] step=roundSkillMgr.TryStartForRound failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        try
        {
            if (this.heroCenter == null) Debug.LogError("[EnemyCenter.OnStartArrange] heroCenter is null");
            this.heroCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStartArrange] step=heroCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        try
        {
            if (this.homeCenter == null) Debug.LogError("[EnemyCenter.OnStartArrange] homeCenter is null");
            this.homeCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStartArrange] step=homeCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        try
        {
            if (this.soliderCenter == null) Debug.LogError("[EnemyCenter.OnStartArrange] soliderCenter is null");
            this.soliderCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStartArrange] step=soliderCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

        // 初始化单位生成顺序：先玩家方（soliderCenter），再敌方（monsterCenter）
        // 便于敌方按玩家本轮初始化单位战力做近似匹配。
        try
        {
            if (this.monsterCenter == null) Debug.LogError("[EnemyCenter.OnStartArrange] monsterCenter is null");
            this.monsterCenter?.OnStartArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStartArrange] step=monsterCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }

    }
    public override void OnStopArrange()
    {
        base.OnStopArrange();
        try
        {
            if (this.monsterCenter == null) Debug.LogError("[EnemyCenter.OnStopArrange] monsterCenter is null");
            this.monsterCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStopArrange] step=monsterCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.heroCenter == null) Debug.LogError("[EnemyCenter.OnStopArrange] heroCenter is null");
            this.heroCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStopArrange] step=heroCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.homeCenter == null) Debug.LogError("[EnemyCenter.OnStopArrange] homeCenter is null");
            this.homeCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStopArrange] step=homeCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
        try
        {
            if (this.soliderCenter == null) Debug.LogError("[EnemyCenter.OnStopArrange] soliderCenter is null");
            this.soliderCenter?.OnStopArrange();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[EnemyCenter.OnStopArrange] step=soliderCenter failed ex={e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        }
    }

    public override void OnStartAttack()
    {
        this.monsterCenter.OnStartAttack();
        this.heroCenter.OnStartAttack();
        this.homeCenter.OnStartAttack();
        this.soliderCenter.OnStartAttack();
    }
    public override void OnStopAttack()
    {
        this.monsterCenter.OnStopAttack();
        this.heroCenter.OnStopAttack();
        this.homeCenter.OnStopAttack();
        this.soliderCenter.OnStopAttack();
    }
    public override void OnLevelStepEnd()
    {
        base.OnLevelStepEnd();
        this.heroCenter.OnLevelStepEnd();
        this.monsterCenter.OnLevelStepEnd();
        this.homeCenter.OnLevelStepEnd();
        this.soliderCenter.OnLevelStepEnd();
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
        this.heroCenter.OnStartFight();
        this.monsterCenter.OnStartFight();
        this.homeCenter.OnStartFight();
        this.soliderCenter.OnStartFight();

    }
    public override void OnEndFight()
    {
        base.OnEndFight();
        this.heroCenter.OnEndFight();
        this.monsterCenter.OnEndFight();
        this.homeCenter.OnEndFight();
        this.soliderCenter.OnEndFight();
    }
}
