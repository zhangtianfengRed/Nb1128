using DG.Tweening;
using Spine.Unity;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-09-16 10:02
/// </summary>
public class BaseMonster : BaseLiving
{
    //
    protected Color initColor;//初始色值
    protected Color currColor;//当前色值
    protected Color hitColor;//当前色值
    //
    private Collider coll;
    private Rigidbody rb;
    private BadNorthReusable.BadNorthBattleAnimator badNorthAnimation;
    private BadNorthReusable.BattleUnitTint battleTint;
    private KingsLeague.KingsLeagueBattleAnimator kingsLeagueAnimation;
    // private Vector3 currPos;

    public override void Show()
    {
        base.Show();
        FightMgr.Instance.AddLife(this);
        this.OnChangeOrder();
        if (battleTint != null) battleTint.Apply(this.Camp == ERoleCamp.A);
        if (kingsLeagueAnimation != null) kingsLeagueAnimation.SetTeam(this.Camp == ERoleCamp.A);
        // this.OnChangeHpBar(null);

        // this.SetState(EFightRoleState.Run);

        // this.OnChangeAnim(RoleActionType.Move);
        // this.spineAnimation.Show();
    }
    public override void Hide()
    {
        base.Hide();
        FightMgr.Instance.RemoveLife(this);
        this.transform.DOKill();
        if (kingsLeagueAnimation != null) kingsLeagueAnimation.Cancel();
        // this.spineAnimation.Hide();
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void InitFun()
    {
        base.InitFun();
        this.coll = this.gameObject.GetComponent<Collider>();
        this.rb = this.gameObject.GetComponent<Rigidbody>();
        // this.rb2d.WakeUp();

        // this.rb.velocity = new Vector2(NumberUtils.GetSuccessProbability() ? -0.0001f : 0.0001f, NumberUtils.GetSuccessProbability() ? -0.0001f : 0.0001f);
        if (this.coll != null)
            this.coll.enabled = false;
    }
    protected override void InitAnimation()
    {
        badNorthAnimation = GetComponentInChildren<BadNorthReusable.BadNorthBattleAnimator>(true);
        kingsLeagueAnimation = GetComponentInChildren<KingsLeague.KingsLeagueBattleAnimator>(true);
        if (body != null)
        {
            battleTint = body.GetComponent<BadNorthReusable.BattleUnitTint>();
            if (battleTint == null) battleTint = body.gameObject.AddComponent<BadNorthReusable.BattleUnitTint>();
            var soldier = livingData as SoliderData;
            battleTint.Apply((soldier != null ? soldier.camp : Camp) == ERoleCamp.A);
        }
        // this.flashWhite = this.gameObject.AddComponent<FlashWhiteMaterialMonster>();
        // (this.flashWhite as FlashWhiteMaterialMonster).SetFlashMaterialUrl(this.ItemData.Ref.material);
        // this.flashWhite.Init();

        // Animation component may be on an inactive child when reused from pool.
        SkeletonAnimation skeletonAnimation = this.gameObject.GetComponentInChildren<SkeletonAnimation>(true);
        SkeletonGraphic skeletonGraphic = skeletonAnimation == null ? this.gameObject.GetComponentInChildren<SkeletonGraphic>(true) : null;
        Animator unityAnimator = null;
        Component animationComponent = kingsLeagueAnimation != null ? (Component)kingsLeagueAnimation
            : skeletonAnimation != null ? (Component)skeletonAnimation : skeletonGraphic;
        if (animationComponent == null)
        {
            unityAnimator = this.gameObject.GetComponentInChildren<Animator>(true);
            animationComponent = unityAnimator;
        }
        unityAnimator = animationComponent as Animator;

        if (animationComponent == null)
        {
            Debug.LogError(
                $"[BaseMonster.InitAnimation] Missing Animator/Spine animation component in children.\n" +
                $"prefab={GetPrefabHint()} go={this.gameObject.name} path={GetTransformPath(this.transform)}"
            );
            this.animator = null;
            return;
        }

        GameObject animationObj = animationComponent.gameObject;
        if (!animationObj.activeInHierarchy)
        {
            Debug.LogError(
                $"[BaseMonster.InitAnimation] Animation GameObject is inactive in hierarchy (pooled state leak?).\n" +
                $"prefab={GetPrefabHint()} go={this.gameObject.name} animationPath={GetTransformPath(animationObj.transform)} " +
                $"activeSelf={animationObj.activeSelf} rootActiveSelf={this.gameObject.activeSelf}"
            );
        }
        if (!animationObj.activeSelf)
        {
            animationObj.SetActive(true);
        }

        if (unityAnimator != null && unityAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                $"[BaseMonster.InitAnimation] Animator.runtimeAnimatorController is null.\n" +
                $"prefab={GetPrefabHint()} go={this.gameObject.name} animatorPath={GetTransformPath(unityAnimator.transform)}"
            );
            // 允许继续：BaseAnimator/AnimatorUtils 都做了判空兜底
        }

        GameObject animatorObj = animationObj;
        this.animator = animatorObj.GetComponent<MonsterAnimator>();
        if (this.animator == null)
        {
            this.animator = animatorObj.AddComponent<MonsterAnimator>();
        }
        this.animator.Init();
        kingsLeagueAnimation = animatorObj.GetComponent<KingsLeague.KingsLeagueBattleAnimator>();
        if (kingsLeagueAnimation != null)
        {
            var soldier = livingData as SoliderData;
            kingsLeagueAnimation.SetTeam((soldier != null ? soldier.camp : Camp) == ERoleCamp.A);
        }
        badNorthAnimation = animatorObj.GetComponent<BadNorthReusable.BadNorthBattleAnimator>();
        this.animator.SetAttackBack(this.OnStartAttack);

        this.currColor = this.initColor = Color.white;
        base.InitAnimation();
        // this.sortingGroup = this.transform.Find("body").gameObject.AddComponent<SortingGroup>();

    }

    private static string GetTransformPath(Transform tf)
    {
        if (tf == null) return "<null>";
        System.Text.StringBuilder sb = new System.Text.StringBuilder(128);
        sb.Append(tf.name);
        Transform p = tf.parent;
        while (p != null)
        {
            sb.Insert(0, "/");
            sb.Insert(0, p.name);
            p = p.parent;
        }
        return sb.ToString();
    }

    private string GetPrefabHint()
    {
        // 这里优先输出业务侧能定位到资产的字段：SoliderData.linkUrl（形如 Prefab/Fight/Unit/2/Red_Shield01）
        // 同时输出 RefId/camp，便于在配置表与运行时数据间交叉定位。
        try
        {
            if (this.livingData is SoliderData sd)
            {
                int refId = 0;
                try { refId = sd.Ref != null ? sd.Ref.id : sd.RefId; } catch { refId = sd.RefId; }
                return $"linkUrl={(sd.linkUrl ?? "<null>")} refId={refId} camp={sd.camp}";
            }
        }
        catch
        {
            // ignore
        }
        // 非士兵/怪物数据：至少输出类型与实例名
        string t = "<null>";
        try { t = this.livingData != null ? this.livingData.GetType().Name : "<null>"; } catch { t = "<error>"; }
        return $"livingDataType={t}";
    }
    // protected MonsterData GetData()
    // {
    //     return this.livingData as MonsterData;
    // }
    // protected override void OnIdle()
    // {
    //     // this.spineAnimation.PlayAnim(ERoleStateType.Idle, true);
    // }
    // protected override void OnAttack()
    // {
    //     // this.skeletonAnimation.AnimationName = ERoleStateType.Attack.ToString();
    //     // this.spineAnimation.PlayAnim(ERoleStateType.Attack, this.OnIdle);

    //     base.OnAttack();
    //     this.OnChangeAngles(this.target.transform.position - this.transform.position);
    // }

    // protected override void OnMove()
    // {
    //     this.OnChangeAngles(this.target.transform.position - this.transform.position);
    //     base.OnMove();
    // }
    public override void SetTarget(BaseLiving target)
    {
        // 技能表现锁：技能动作期间忽略碰撞/索敌系统的持续刷新，避免动画被强制切换为 walk/attack
        if (this.livingData != null && this.livingData.lockTargetBySkill)
        {
            return;
        }

        base.SetTarget(target);
        if (target != null)
        {
            if (this.stopTime < 0)
            {
                if (this.IsKillTarget())
                {
                    // Debug.Log("IsKillTarget");
                    this.ToStartAttack();
                }
                else
                {
                    if (this.state != EFightRoleState.Run)
                        this.SetState(EFightRoleState.Run);
                }
            }
            else
            {
                if (this.state == EFightRoleState.attackWait)
                {
                    if (!this.IsKillTarget())
                        this.OnMove();
                }
                else
                {
                    if (this.state != EFightRoleState.Run)
                        this.SetState(EFightRoleState.Run);
                }
            }
            this.OnChangeAngles(this.target.transform.position - this.transform.position);
        }
        else
        {
            if (this.state != EFightRoleState.Wait)
                this.SetState(EFightRoleState.Wait);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual bool IsKillTarget()
    {
        float range = this.GetAttRange();
        if (this.target.livingData.livingType == ELivingType.Camp)
        {
            range = 0.2f;
        }
        else if (this.state == EFightRoleState.Attack || this.state == EFightRoleState.attackWait)
        {
            // 攻击中/攻击等待时允许一定的“距离松弛”，用于站位散开等强制位移，避免频繁触发追击
            range += this.GetAttackRangeComp();
        }
        Vector3 tagetPos = this.GetPos(this.target.transform.position);
        return Vector2.Distance(this.transform.position, tagetPos) <= range;
    }

    /// <summary>
    /// 攻击距离补偿（默认 0）。用于攻击时的强制散开/轻微位移，避免频繁追击导致战位抖动。
    /// </summary>
    protected virtual float GetAttackRangeComp()
    {
        return 0f;
    }
    protected override void OnNextAttack()
    {
        this.target = null;
        this.SetState(EFightRoleState.Wait);

        // if (this.IsDie(this.target))
        // {
        //     this.SetState(EFightRoleState.Wait);
        //     return;
        // }
        // base.OnNextAttack();
    }
    protected virtual void ToStartAttack()
    {
        if (this.target.livingData.livingType == ELivingType.Camp)
        {
            HurtData hurtData = new HurtData();
            hurtData.hurtVal = 1;
            this.target.ChangeHp(hurtData);

            this.SetState(EFightRoleState.Die);
            return;
        }
        this.SetState(EFightRoleState.Attack);
        // if (this.IsDie(this.target))
        // {
        //     this.SetState(EFightRoleState.Wait);
        //     return;
        // }
        // base.OnNextAttack();
    }

    /// <summary>
    /// 
    /// </summary>
    protected bool IsDie(BaseLiving living)
    {
        if (living == null || living.State == EFightRoleState.Die)
        {
            return true;
        }
        return false;

    }
    // protected override void OnMove()
    // {
    //     this.OnChangeAngles(this.target.transform.position - this.transform.position);
    //     base.OnMove();
    // }
    /// <summary>
    /// 
    /// </summary>
    public virtual void OnChangeBlackColor(string colorStr)
    {
        this.currColor = ColorUtils.GetColorByStr(colorStr);
        this.OnChangeSpriteRenderer(this.currColor);
        // HtmlUtils.GetHtmlTextByColor
        // this.currColor = new Color(this.initColor.r, this.initColor.b, this.initColor.b + b / 255f);
        // this.spriteRenderer.color = this.currColor;
        // this.meshRenderer.material.SetColor("_Black", new Color(0, 0, b / 255f));

    }
    public void OnResetBlackColor()
    {
        this.currColor = this.initColor;
        // this.meshRenderer.material.SetColor("_Black", new Color(0, 0, 0));
        // this.spriteRenderer.color = this.currColor;
        this.OnChangeSpriteRenderer(this.currColor);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnChangeSpriteRenderer(Color color)
    {
        if (kingsLeagueAnimation != null)
        {
            kingsLeagueAnimation.ApplyEffect(color);
            return;
        }
        if (battleTint != null)
        {
            battleTint.ApplyEffect(color);
            return;
        }
        Transform body = this.body;
        SpriteRenderer[] sprites = body.GetComponentsInChildren<SpriteRenderer>();
        foreach (var item in sprites)
        {
            item.color = color;
        }

    }

    protected override void OnChangeAngles(Vector2 dir)
    {
        if (badNorthAnimation == null && kingsLeagueAnimation == null)
        {
            base.OnChangeAngles(dir);
            return;
        }
        if (dir == Vector2.zero || body == null) return;
        Vector3 size = livingData.originBodySize;
        size.x = Mathf.Abs(size.x) * (dir.x < 0f ? -1f : 1f);
        body.localScale = size;
        if (badNorthAnimation != null) badNorthAnimation.SetDirection(dir);
        if (kingsLeagueAnimation != null) kingsLeagueAnimation.SetDirection(dir);
    }

    protected override void OnMove(float deltaTime)
    {
        if (this.IsDie(this.target))
        {
            // this.SetState(EFightRoleState.Wait);
            this.state = EFightRoleState.Wait;
            return;
        }
        base.OnMove(deltaTime);
        Vector3 tagetPos = this.GetPos(this.target.transform.position);
        // if (this.IsMoveY())
        // {
        this.OnMovePos(deltaTime, tagetPos);
        // }
        // else
        {
            // this.OnMovePos(tagetPos.x > this.transform.position.x ? -deltaTime : deltaTime);
        }
        if (this.IsKillTarget())
        {
            // this.isComeback = true;
            // Vector3 dir = this.livingData.originPos - this.transform.position;
            // float angle = this.ChangeAngle(dir.x, dir.y);
            // Debug.Log(angle);
            // transform.localEulerAngles = new Vector3(0, angle, 0);
            // this.SetState(EFightRoleState.Attack);
            this.ToStartAttack();
            // 
            // this.OnNextAttack();
            // return;
        }
    }

    public override void OnDie()
    {
        // this.Hide();
        base.OnDie();

        // Debug.Log("OnDie==" + this.name);

        this.RemoveBar();
        // this.AddHitEffect();
        this.OnDead();
        // this.coll.enabled = false;
        // SpriteRenderer spriteRenderer = this.transform.Find("shadow").GetComponent<SpriteRenderer>();
        // spriteRenderer.gameObject.SetActive(false);

        // this.OnProp();
        SoundMgr.Instance.Play(SoundId.Monster_Die);

    }
    public override void ChangeHp(HurtData val)
    {

        base.ChangeHp(val);

        // FightUIMgr.Instance.OnChangeExp((int)val.hurtVal);

        // if (this.state == EFightRoleState.Die)
        // {
        //     return;
        // }
        // // this.PlaySound();
        // SoundMgr.Instance.PlayByType(val.soundType);
        // this.OnHit();
        // FightStatisticsMgr.Instance.OnChangeIntegral((int)val.hurtVal);
        // FunctionUtils.Vibrate();
        // this.AddHitEffect();
    }
    public override void OnChangeOrder()
    {
        // int order = 1000 - Mathf.CeilToInt(this.transform.position.y * 100);
        // if (order < 1)
        // {
        //     order = 1;
        // }
        base.OnChangeOrder();
        // this.sortingGroup.sortingOrder -= 2000;
    }

    public override GameObject AddEffect(string url, bool isUp = true)
    {
        if (url == "") return null;
        // GameObject parent = this.body.gameObject;
        GameObject parent = this.gameObject;
        // if (parent == null)
        // {
        //     return null;
        // }
        // string url = "Particles/Elechain";
        // string url = "Particles/Healing";
        GameObject obj = UIMgr.Instance.AddPrefab(url, parent);
        // obj.GetComponent<SortingGroup>().sortingOrder = this.spriteRenderer.sortingOrder + (isUp ? 1 : -1);
        return obj;
    }

    // protected override void OnChangeHpBar(HurtData hurtData)
    // {
    //     this.hpTxt.text = NumberUtils.FormatNumber(this.lifeData.currHP);
    // }

    public override Vector3 GetAttPos()//攻擊點
    {
        Vector3 nativeOrigin;
        if (kingsLeagueAnimation != null && kingsLeagueAnimation.TryGetShotOrigin(out nativeOrigin)) return nativeOrigin;
        if (badNorthAnimation != null && badNorthAnimation.TryGetShotOrigin(out nativeOrigin)) return nativeOrigin;
        return this.body.Find("attPoint").position;
    }
    public override bool IsCanAtt()    /// 是否能攻擊
    {
        return base.IsCanAtt();
    }
    // public override bool IsCanBeAtt()
    // {
    //     return this.transform.position.x < FightMgr.Instance.data.enemyData.monsterAttackedPoint.x;
    // }
    // protected bool IsMoveY()
    // {
    //     return this.transform.position.x < FightMgr.Instance.data.enemyData.monsterMovePoint.x;
    // }

    public virtual void PlaySound()
    {
        SoundMgr.Instance.PlayByType(this.livingData.soundType);
    }
    public virtual void OnStartFight()
    {
        // this.currPos = this.transform.position;
        // this.OnReset();
        // this.coll.enabled = false;
        // this.rb.velocity = Vector2.zero;
        this.UpdataAttribute();
    }

    public virtual void OnStopFight()
    {
        // this.transform.position = this.currPos;
        this.SetState(EFightRoleState.Idle);
        this.RemoveBar();
        // this.coll.enabled = true;
    }

}
