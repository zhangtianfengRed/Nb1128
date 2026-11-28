using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-05-04 11:14
/// </summary>
public class Solider : BaseSolider
{
    public SoliderData ItemData => this.livingData as SoliderData;
    //
    private LivingDrag livingDrag;
    private LivingTag livingTag;
    private bool shadowOpening;
    private float shadowElapsed;
    private Renderer[] shadowRenderers;
    private bool[] shadowRendererStates;
    private BaseLiving shadowTarget;
    internal bool IsShadowOpening => shadowOpening;
    public bool IsShadowPhased => shadowOpening && shadowElapsed >= .55f && shadowElapsed < 1.30f;

    protected override void InitFun()
    {

        base.InitFun();
        this.camp = ItemData.camp;
        this.name = "solider" + this.id;

        if (this.camp == ERoleCamp.A && this.body != null && this.ItemData.Ref != null
            && !this.ItemData.Ref.isHero && this.ItemData.Ref.quality == 2)
        {
            Vector3 size = this.ItemData.originBodySize;
            size.x *= 2f;
            size.y *= 2f;
            this.ItemData.originBodySize = size;
            this.body.localScale = size;
        }

        // 单位自带技能（tb_unit_ref.json 的 skill 字段）
        // - 被动技能：直接安装到单位身上
        // - 主动技能：若单位是 SkillSolider（远程等），会由 SkillSolider 再走释放逻辑；这里不负责主动释放
        if (this.ItemData != null && this.ItemData.Ref != null)
        {
            if (this.ItemData.Ref.skill != 0)
            {
                SkillRef skillRef = SkillMgr.Instance.GetRef(this.ItemData.Ref.skill);
                HeroSkillInstaller.TryInstall(this, skillRef);
            }
            if (this.ItemData.Ref.skill2 != 0)
            {
                SkillRef skillRef2 = SkillMgr.Instance.GetRef(this.ItemData.Ref.skill2);
                HeroSkillInstaller.TryInstall(this, skillRef2);
            }
            if (this.ItemData.Ref.skill3 != 0)
            {
                SkillRef skillRef3 = SkillMgr.Instance.GetRef(this.ItemData.Ref.skill3);
                HeroSkillInstaller.TryInstall(this, skillRef3);
            }
            if (this.ItemData.Ref.skill4 != 0)
            {
                SkillRef skillRef4 = SkillMgr.Instance.GetRef(this.ItemData.Ref.skill4);
                HeroSkillInstaller.TryInstall(this, skillRef4);
            }
        }


        if (this.camp == ERoleCamp.B)
        {
            this.OnChangeAngles(Vector2.left);
            this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/LifeHpBar2";

        }
        else
        {
            this.OnChangeAngles(Vector2.right);
            this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/LifeHpBar1";

            // this.livingDrag = this.gameObject.AddComponent<LivingDrag>();
            // this.livingDrag.Init();

            // 拖拽入口迁移到士兵身上：任意士兵拖拽 => 小队拖拽
            if (this.GetComponent<SquadDragOnSolider>() == null)
            {
                this.gameObject.AddComponent<SquadDragOnSolider>();
            }
        }
    }

    public override void Show()
    {
        base.Show();
        if (this.camp == ERoleCamp.A)
        {
            this.OnChangeAngles(Vector2.right);
        }
        else
        {
            this.OnChangeAngles(Vector2.left);
        }
        this.OnChangeBody();
        if (this.livingDrag)
        {
            this.livingDrag.Show();
        }
    }
    public override void Hide()
    {
        this.EndShadowOpening();
        TimeManager.Instance.RemoveLoop(this.OnRemoveMonster);

        // 红方（以及部分合成/清理流程）可能会在回收前先把 ItemData.bgItemData 置空（例如 EnemyMgr.OnRemoveData）。
        // 这里必须判空，否则会抛异常导致后续 SetActive(false) 无法执行，表现为“尸体不消失”。
        if (this.ItemData != null && this.ItemData.bgItemData != null)
        {
            this.ItemData.bgItemData.RemoveRole(this);
        }
        base.Hide();

        // 兜底：有些流程会直接调用 Hide()（并顺带取消死亡回收定时器），
        // 如果这里不失活，就会出现“有的尸体能消失、有的消失不了（后死的不消失）”的残留现象。
        if (this.gameObject != null)
        {
            this.gameObject.SetActive(false);
        }
    }
    public override void OnDie()
    {
        this.EndShadowOpening();
        base.OnDie();

        // this.OnRemoveMonster();
        // 尸体回收不应被暂停/倍速卡住：使用 unscaled 时间
        TimeManager.Instance.OnceUnscaled(1.5f, this.OnRemoveMonster);
        if (this.livingTag)
        {
            this.livingTag.Hide();
        }
        // this.Hide();

        // this.OnAddProps();
        // StartCoroutine(OnFadeOut());
    }

    private void OnRemoveMonster()
    {
        SoliderMgr.Instance.OnRemoveSolider(this);
        // this.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeTag()
    {
        if (this.livingTag == null)
        {
            string url = "Prefab/Fight/RoleTag";
            this.livingTag = UIMgr.Instance.AddPrefab<LivingTag>(url, this.gameObject);
            this.livingTag.Show(this.ItemData);
        }
        this.livingTag.OnChange();
    }
    public override void OnStartFight()
    {
        // this.currPos = this.transform.position;
        this.ItemData.currPos = this.transform.position;
        this.ItemData.UpdataAttribute();
        base.OnStartFight();
        this.EndShadowOpening();
        this.shadowOpening = this.ItemData.Ref.soliderType == 1010;
        if (this.shadowOpening)
        {
            Transform visual = this.GetBattleVisual() ?? this.body;
            this.shadowRenderers = visual != null ? visual.GetComponentsInChildren<Renderer>(true) : null;
            this.shadowRendererStates = this.shadowRenderers != null ? new bool[this.shadowRenderers.Length] : null;
            this.SetTarget(null);
            this.OnChangeAnim(RoleActionType.idle);
        }
        if (this.livingDrag != null)
        {
            this.livingDrag.Hide();
        }
    }

    public override void OnStopFight()
    {
        this.EndShadowOpening();
        base.OnStopFight();
    }

    protected override void OnDisable()
    {
        this.EndShadowOpening();
        base.OnDisable();
    }

    public override bool IsCanBeAtt() => !this.IsShadowPhased && base.IsCanBeAtt();

    internal bool TickShadowOpening(float delta, System.Collections.Generic.List<BaseLiving> enemies)
    {
        if (!this.shadowOpening) return false;
        if (this.shadowElapsed == 0f && this.SelectShadowTarget(enemies) == null)
        {
            this.EndShadowOpening();
            return false;
        }

        float previous = this.shadowElapsed;
        this.shadowElapsed += delta;
        if (previous < .55f && this.shadowElapsed >= .55f && this.shadowRenderers != null)
        {
            for (int i = 0; i < this.shadowRenderers.Length; i++)
            {
                Renderer renderer = this.shadowRenderers[i];
                if (renderer == null) continue;
                this.shadowRendererStates[i] = renderer.forceRenderingOff;
                renderer.forceRenderingOff = true;
            }
        }
        if (previous < 1.30f && this.shadowElapsed >= 1.30f)
        {
            this.RestoreShadowRenderers();
            this.shadowTarget = this.SelectShadowTarget(enemies);
            if (this.shadowTarget == null)
            {
                this.EndShadowOpening();
                return false;
            }
            Vector3 position = this.shadowTarget.transform.position;
            Vector2 forward = this.shadowTarget.Target != null
                ? (Vector2)(this.shadowTarget.Target.transform.position - position)
                : (this.shadowTarget.Camp == ERoleCamp.A ? Vector2.right : Vector2.left);
            if (forward.sqrMagnitude < .001f) forward = this.shadowTarget.Camp == ERoleCamp.A ? Vector2.right : Vector2.left;
            forward.Normalize();
            float lateral = ((this.GetInstanceID() & int.MaxValue) % 5 - 2) * .07f;
            Vector2 landing = (Vector2)position - forward * .55f + new Vector2(-forward.y, forward.x) * lateral;
            this.transform.position = new Vector3(landing.x, landing.y, this.transform.position.z);
            this.OnChangeOrder();
            this.OnChangeAngles((Vector2)position - landing);
        }

        if (this.shadowElapsed < 1.85f) return true;
        BaseLiving target = this.shadowTarget;
        if (target == null || target.State == EFightRoleState.Die || !target.IsCanBeAtt())
            target = this.SelectShadowTarget(enemies);
        this.EndShadowOpening();
        this.SetTarget(target);
        return false;
    }

    private BaseLiving SelectShadowTarget(System.Collections.Generic.List<BaseLiving> enemies)
    {
        BaseLiving best = null;
        bool bestRanged = false;
        float bestDistance = float.PositiveInfinity;
        foreach (BaseLiving enemy in enemies)
        {
            if (enemy == null || enemy is BaseHome || !enemy.isActiveAndEnabled || enemy.State == EFightRoleState.Die
                || !enemy.IsCanBeAtt() || enemy.livingData == null) continue;
            bool ranged = enemy.livingData.attType == EAttackType.Remote;
            float distance = (enemy.transform.position - this.transform.position).sqrMagnitude;
            if (best != null && (ranged == bestRanged ? distance >= bestDistance : !ranged)) continue;
            best = enemy;
            bestRanged = ranged;
            bestDistance = distance;
        }
        return best;
    }

    private void RestoreShadowRenderers()
    {
        if (this.shadowRenderers == null) return;
        for (int i = 0; i < this.shadowRenderers.Length; i++)
        {
            if (this.shadowRenderers[i] != null)
                this.shadowRenderers[i].forceRenderingOff = this.shadowRendererStates[i];
        }
    }

    private void EndShadowOpening()
    {
        if (this.IsShadowPhased) this.RestoreShadowRenderers();
        this.shadowOpening = false;
        this.shadowElapsed = 0f;
        this.shadowTarget = null;
        this.shadowRenderers = null;
        this.shadowRendererStates = null;
    }

    /// <summary>
    /// 
    /// </summary>
    // public void OnMoveLevels(Vector3 pos, float time)
    // {
    //     this.RemoveBar();
    //     FightMgr.Instance.RemoveLife(this);
    //     this.transform.DOKill();
    //     this.OnMove();
    //     float speed = this.animator.AnimatorSpeed;
    //     this.animator.AnimatorSpeed = speed * 3f;
    //     this.OnChangeOrder(pos.y);
    //     this.transform.DOMove(pos, time).OnComplete(() =>
    //     {
    //         FightMgr.Instance.AddLife(this);
    //         this.state = EFightRoleState.Wait;
    //         // this.OnChangeOrder();
    //         this.animator.AnimatorSpeed = speed;

    //     });
    // }

}
