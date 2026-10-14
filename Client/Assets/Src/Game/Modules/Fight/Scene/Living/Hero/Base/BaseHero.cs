using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-09-16 10:44
/// </summary>
public class BaseHero : BaseLiving
{
    public HeroData ItemData => this.livingData as HeroData;
    //
    private Rigidbody2D rb2D;

    public override void Show()
    {
        base.Show();


        this.gameObject.SetActive(true);
        this.InitData();
        this.OnReset();
        // this.initBar();


        // this.heroTail.Show();
        // this.OnStartFight();
        // this.OnChangeWeaponColor(Color.white);
        // FightUIMgr.Instance.OnChangeHp((int)this.lifeData.maxHP, (int)this.lifeData.maxHP, this.camp);

    }
    public override void Hide()
    {
        // this.stateController.OnResetAnimation();
        // this.OnEndFight();
        this.transform.DOKill();
        base.Hide();
        // this.heroTail.Hide();
        // this.OnLevelStepEnd();
    }

    protected override void InitFun()
    {
        base.InitFun();

        this.lifeData.siblingIndex = 10;

        this.livingData.originPos = this.transform.position;
        this.livingData.originRotation = this.transform.localEulerAngles;
        // this.upEffect = new GameObject();
        // this.upEffect.transform.SetParent(this.transform, false);
        // this.upEffect.AddComponent<SortingGroup>();
        // this.upEffect.name = "upEffect";

        // this.downEffect = new GameObject();
        // this.downEffect.transform.SetParent(this.transform, false);
        // this.downEffect.AddComponent<SortingGroup>();
        // this.downEffect.name = "downEffect";

        this.sortingGroup = this.gameObject.GetComponentInChildren<SortingGroup>();

        // this.box = this.transform.Find("WeaponBox");

        // this.rBody.gravityScale = 0;
        this.lifeData.barUrl = UIMgr.URL_UI + "Fight/HP/LifeHpBar1";
        this.rb2D = this.transform.GetComponent<Rigidbody2D>();
    }

    protected override void InitAnimation()
    {

        // this.flashWhite = this.gameObject.AddComponent<FlashWhiteMaterialHero>();
        // this.flashWhite.SetOriginalMaterial(this.bgMaterial);
        // (this.flashWhite as FlashWhiteMaterialHero).materialBody = this.transform.Find("Body/img");
        // this.flashWhite.Init();

        // this.animator = this.gameObject.GetComponentInChildren<Animator>().AddComponent<HeroAnimator>();
        base.InitAnimation();

    }
    // private void InitTail()
    // {
    //     string url = this.ItemData.Ref.tailLink;
    //     GameObject obj = UIMgr.Instance.AddPrefab(url, this.transform.parent.gameObject);
    //     BaseHeroTail role = obj.AddComponent<BaseHeroTail>();
    //     role.transform.position = this.transform.position;
    //     role.Init(this);
    //     this.heroTail = role;
    // }
    /// <summary>
    /// 
    /// </summary>
    // public void SetTail(BaseHeroTail role)
    // {
    //     this.heroTail = role;

    // }
    /// <summary>
    /// 
    /// </summary>
    // public HeroData GetData()
    // {
    //     return this.livingData as HeroData;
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
    protected override void OnStartAttack()
    {
        // this.animator.Play(ERoleStateType.Eat.ToString(), 0, 0f);
        // Debug.Log(this.stopTime);
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        base.OnStartAttack();
        if (this.target == null || this.target.State == EFightRoleState.Die)
        {
            BaseLiving baseLiving = EnemyFindTarget.Instance.GetTarget(this);
            if (baseLiving != null)
            {
                this.SetTarget(baseLiving);
            }
            else
            {
                this.target = null;
                this.SetState(EFightRoleState.Wait);
                return;
            }
        }
        // this.OnBulletAttack();

    }
    // private void OnBulletAttack()
    // {
    //     this.AddBullet(this.target);
    //     this.SetState(EFightRoleState.attackWait);
    //     if (this.ItemData.skillAttribute.extraTarget != 0)
    //     {
    //         // int len = this.ItemData.skillAttribute.extraTarget;
    //         List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTargets(ERoleCamp.B, this.GetAttPos());
    //         StartCoroutine(OnBrushBatch(targets, this.target, this.ItemData.skillAttribute.extraTarget));
    //     }
    // }
    // protected virtual void AddBullet(BaseLiving target)
    // {
    //     if (target == null)
    //     {
    //         return;
    //     }
    //     BulletData data = this.ItemData.GetBulletData(target);
    //     data.fromTarget = this;
    //     data.startPos = this.GetBulletStartPos();
    //     // data.target = this.target;
    //     // data.type = EBulletType.Multishot;
    //     data.sound = this.ItemData.Ref.sound;
    //     BulletMgr.Instance.OnAddBullet(data);
    // }
    // IEnumerator OnBrushBatch(List<BaseLiving> targets, BaseLiving target, int len)
    // {
    //     // int len = 0;
    //     int num = 0;
    //     foreach (var item in targets)
    //     {
    //         if (this.target == item)
    //         {
    //             continue;
    //         }
    //         if (item.State == EFightRoleState.Die) continue;

    //         yield return new WaitForSeconds(0.05f);
    //         num++;
    //         this.AddBullet(item);
    //         if (num == len)
    //         {
    //             break;
    //         }
    //     }
    // }

    public override void ChangeHp(HurtData val)
    {

        float hurtVal = val.hurtVal;
        if (hurtVal > 0)
        {
            // if (Time.time - this.reduceHpTime < 0.1f)//扣血间隔无敌
            // {
            //     return;
            // }
        }

        // FightDragMgr.Instance.OnChangeHp(hurtVal);

        base.ChangeHp(val);
        // FightUIMgr.Instance.OnChangeHp((int)this.lifeData.currHP, (int)this.lifeData.maxHP, this.camp);
        // this.reduceHpTime = Time.time;
        if (this.state == EFightRoleState.Die)
        {
            return;
        }
        // this.AddHitEffect2(this.gameObject);
        this.AddHitEffect();
        // this.ItemData.gridItem.OnVelocity(val.power);

    }
    protected override void initBar()
    {
        base.initBar();
        this.lifeBar.SetName(this.ItemData.name);
        this.lifeBar.transform.localScale = this.ItemData.currRef.scale * Vector3.one;
    }
    protected virtual void AddHitEffect2(GameObject parent)
    {
        if (parent == null)
        {
            return;
        }
        // MeshRenderer spriteRenderer = parent.GetComponent<MeshRenderer>();
        // Debug.Log(spriteRenderer.material.color);
        // spriteRenderer.material.DOKill();
        // spriteRenderer.material.DOColor(Color.red, 0.1f);
        // spriteRenderer.material.DOColor(Color.white, 0.05f).SetDelay(0.1f);

        // this.skeletonAnimation
        // string url = "Particles/Hero01Hit";
        // GameObject obj = UIMgr.Instance.ShowItem(url, parent);
        // obj.GetComponent<Renderer>().sortingOrder = parent.GetComponent<Renderer>().sortingOrder;
        // this.Hide();
        // this.Dispose();
    }
    public override void SetState(EFightRoleState state)
    {
        base.SetState(state);

    }

    public override void OnDie()
    {
        base.OnDie();

        this.OnDead();

        // HeroMgr.Instance.OnRemoveHero(this);
    }
    public override Vector3 GetHpPos()
    {
        Vector3 vector3 = this.transform.position;
        // vector3.y += this.LifeData.hpHeight;
        return vector3;
    }
    public override void OnChangeOrder()
    {
        base.OnChangeOrder();

        // int order = this.sortingGroup.sortingOrder;
        // this.upEffect.GetComponent<SortingGroup>().sortingOrder = order + 1;
        // this.downEffect.GetComponent<SortingGroup>().sortingOrder = order - 1;

    }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void InitData()
    {
    }

    public override void OnReset()
    {
        // this.isStop = true;

        base.OnReset();
        this.transform.DOKill();
        this.transform.localEulerAngles = Vector3.zero;
        // this.OnIdle();
        // this.rigid.AddForce(Vector3.zero);
        this.target = null;
        // this.rbody.velocity = Vector3.zero;
        // this.transform.position = this.musterPos;
        this.transform.position = this.livingData.originPos;
        // this.transform.localEulerAngles = this.livingData.originRotation;

        // this.stateController.OnResetAnimation();
        this.livingData.OnResetAttSpeedPer();
        this.gameObject.SetActive(true);
        this.SetState(EFightRoleState.Wait);
        this.OnChangeOrder();

    }
    public virtual void OnMove(Vector3 targetPos)
    {
        // this.transform.position = Vector3.MoveTowards(this.transform.position, targetPos, speed);
        this.rb2D.AddForce(targetPos);

    }

    protected override void OnUpdate(float deltaTime)
    {
        base.OnUpdate(deltaTime);



        // this.transform.Find("Round").localEulerAngles += new Vector3(0, 0, 10);

        // this.heroTail.OnUpdate(deltaTime);
    }
    protected override void OnAttack()
    {
        base.OnAttack();
        this.livingData.oldAttSpeed = this.stopTime;

    }
    protected override void OnMove(float deltaTime)
    {
        // if (this.trackPoints.Count <= this.trackNum)
        // {
        //     Debug.Log("轨迹点不足");
        // }


        base.OnMove(deltaTime);

    }


}
