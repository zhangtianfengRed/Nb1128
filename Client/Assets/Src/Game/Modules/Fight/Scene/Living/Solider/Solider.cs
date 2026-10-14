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

    protected override void InitFun()
    {

        base.InitFun();
        this.camp = ItemData.camp;
        this.name = "solider" + this.id;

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
        if (this.livingDrag != null)
        {
            this.livingDrag.Hide();
        }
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