using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-15 15:35
/// </summary>
public class Monsters : BaseMonster
{
    public MonsterData ItemData => this.livingData as MonsterData;

    //
    // private MeshRenderer meshRenderer;
    // protected bool isComeback;//回防
    //
    // private List<Vector3> waypoints;

    protected override void InitFun()
    {

        base.InitFun();
        // this.skeletonAnimation = this.GetComponent<SkeletonAnimation>();

        // this.meshRenderer = this.gameObject.GetComponent<MeshRenderer>();
        // this.OnChangeOrder();

        // this.InitMoveR();
        this.camp = ERoleCamp.B;
        this.name = "monster" + this.id;

        this.transform.localScale *= this.ItemData.bodySize;
        // this.rbody = this.gameObject.AddComponent<Rigidbody2D>();
        // this.rbody.gravityScale = 0;
        // this.rbody.constraints = RigidbodyConstraints2D.FreezeRotation;
        // this.rbody.drag = 1000;
        // this.rbody.mass = this.GetData().Ref.mass;

        // FunctionUtils.SetLayer(this.gameObject, FightEnum.MonsterLayer);
        this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/LifeHpBar2";

    }

    public override void Show()
    {
        base.Show();
    }
    public override void Hide()
    {
        TimeManager.Instance.RemoveLoop(this.OnRemoveMonster);

        base.Hide();

        // 兜底：若某些流程直接 Hide（并取消定时器），这里也必须失活，否则会残留在场景中。
        if (this.gameObject != null)
        {
            this.gameObject.SetActive(false);
        }
    }
    // protected override void OnMove(float deltaTime)
    // {
    //     base.OnMove(deltaTime);
    //     Vector3 tagetPos = this.GetPos(this.target.transform.position);
    //     this.OnMovePos(deltaTime, tagetPos);
    // }

    /// <summary>
    /// 
    /// </summary>
    // protected override void OnAttackMove(float deltaTime)
    // {
    //     Vector3 tagetPos;
    //     base.OnAttackMove(deltaTime);
    //     tagetPos = this.GetPos(this.target.transform.position);
    //     if (Vector3.Distance(this.livingData.originPos, tagetPos) > this.GetWarnRange())
    //     {
    //     }
    // }
    // public override void SetState(EFightRoleState state)
    // {
    //     base.SetState(state);
    //     if (state == EFightRoleState.Run)
    //     {
    //         // this.isComeback = false;
    //         // this.OnChangeAngles(this.GetData().targetPos - this.transform.position);

    //     }
    // }
    // protected override void OnChangeOrder()
    // {
    //     int order = 1000 - Mathf.CeilToInt(this.transform.position.y * 100);
    //     if (order < 1)
    //     {
    //         order = 1;
    //     }
    //     this.meshRenderer.sortingOrder = order;
    // }
    // protected override float ChangeAngle(float changeX, float changeY)
    // {
    //     float angle = 0;
    //     if (changeX < 0)
    //     {
    //         angle = 180;
    //     }
    //     return angle;
    // }
    public override void OnDie()
    {
        base.OnDie();

        // this.OnRemoveMonster();
        // 尸体回收不应被暂停/倍速卡住：使用 unscaled 时间
        TimeManager.Instance.OnceUnscaled(1.5f, this.OnRemoveMonster);

        // this.Hide();

        this.OnAddProps();
        // StartCoroutine(OnFadeOut());
    }
    /// <summary>
    /// 淡出
    /// </summary>
    IEnumerator OnFadeOut()
    {
        SpriteRenderer spriteRenderer = this.transform.Find("Shadow").GetComponent<SpriteRenderer>();
        spriteRenderer.gameObject.SetActive(false);

        // this.sortingGroup.sortingOrder = this.sortingGroup.sortingOrder - 100;
        // this.transform.position = this.transform.position + new Vector3(0, 0, 5f);
        // yield return new WaitForSeconds(2f);
        yield break;

        // float time = 1.0f;
        // MeshRenderer meshRenderer = this.meshRenderer;
        // Color color = new Color(this.initColor.r, this.initColor.g, this.initColor.b);
        // color.a = 0;
        // meshRenderer.material.DOKill();
        // spriteRenderer.material.DOColor(color, 1.0f);
        // meshRenderer.material.DOFade(0, time);
        // DOTween.ToAlpha(() => meshRenderer.material.GetColor("_OutlineColor"), delegate (Color x)
        // {
        //     meshRenderer.material.SetColor("_OutlineColor", x);
        // }, 0, time);

        // spriteRenderer.DOFade(0, time);
        // Transform body = this.transform.Find("body");
        // for (int i = 0; i < body.childCount; i++)
        // {
        //     body.GetChild(i).GetComponent<SpriteRenderer>().DOFade(0, time);
        // }
    }

    private void OnRemoveMonster()
    {
        // Monsters 不是 Solider，不能走 SoliderMgr.OnRemoveSolider(...)（会编译报类型不匹配）。
        // 这里直接做“隐藏 + 失活”即可：OnDie 已经在碰撞检测里把对象从 livings 列表移除。
        this.Hide();
        if (this.gameObject != null)
        {
            this.gameObject.SetActive(false);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddProps()
    {
        // 历史遗留：掉落/积分相关逻辑当前未启用（原实现已整体注释）。
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddProp()
    {
        PropResourceData data = new PropResourceData();
        data.type = EPropType.Resource;
        data.num = 1;
        data.pos = this.transform.position;
        // data.Ref = CompoundMgr.Instance.GetRandCardRef();
        PropMgr.Instance.OnAddProp(data);
    }

    /// <summary>
    /// 
    /// </summary>
    protected override void OnAttack()
    {
        // this.skeletonAnimation.AnimationName = ERoleStateType.Attack.ToString();
        base.OnAttack();
        // this.OnHurt();
        // this.OnChangeAngles(this.target.transform.position - this.transform.position);

    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnHurt()
    // {
    //     HurtData hurtData = new HurtData();
    //     hurtData.hurtVal = this.GetAtt();
    //     hurtData.hurtType = EHurtType.All;

    //     this.target.ChangeHp(hurtData);
    // }
    /// <summary>
    /// 
    /// </summary>
    // public override void SetPoints(Vector3 points)
    // {
    //     base.SetPoints(points);
    //     if (this.GetData().targetPos.x < points.x)
    //     {
    //         this.OnBeHitDamage();
    //     }
    // }
}