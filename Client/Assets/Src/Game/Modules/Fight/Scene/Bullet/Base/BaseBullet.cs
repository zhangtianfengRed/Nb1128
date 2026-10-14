using DG.Tweening;
using UnityEngine;
/// <summary>
/// 
/// 长工
/// 2022-10-03 16:05
/// </summary>
public class BaseBullet : BaseRole
{
    // protected EBulletStateType state;
    // protected GameObject target;//目标
    // protected GameObject makers;//制造者
    protected BulletData data;//数据
    // public float moveSpeed = 3;
    //
    protected Vector3 targetPos;
    // protected ERoleCamp camp;
    // public ERoleCamp Camp { get => camp; set => camp = value; }

    public override void Init()
    {
        base.Init();
        // FunctionUtils.SetLayerContainsChildren(this.transform, FightEnum.SceneLayer);

    }
    public override void Show<T>(T t)
    {
        this.data = t as BulletData;
        base.Show(t);

    }
    public override void Hide()
    {
        base.Hide();
        FightPoolMgr.Instance.Despawn(this.gameObject);
    }
    // public virtual void SetTarget(GameObject target)
    // {
    //     this.target = target;
    // }
    // public virtual void OnPlayerJoyStickUpdate(Vector2 dir)
    // {
    //     if (dir.x == 0 && dir.y == 0)
    //     {
    //         // this.anim.SetState((int)PlayerState.Free);
    //         return;
    //     }

    //     // this.anim.SetState((int)PlayerState.Walk);
    //     float speed = 5.0f;
    //     float r = Mathf.Atan2(dir.y, dir.x);
    //     // r -= (Mathf.PI / 4.0f);
    //     float sx = speed * Mathf.Cos(r) * Time.deltaTime;
    //     float sz = speed * Mathf.Sin(r) * Time.deltaTime;
    //     // this.move.Move(new Vector3(sx, 0, sz));
    //     Vector3 vector3 = new Vector3(sx, 0, sz);

    //     this.transform.localPosition += vector3;

    //     float degree = r * 180 / Mathf.PI;
    //     degree = -degree + 90;
    //     this.transform.localEulerAngles = new Vector3(0, degree, 0);

    //     GameApp.Instance.mainCamera.transform.localPosition += vector3;
    // }

    /// <summary>
    /// 
    /// </summary>
    protected virtual void HitTarget()
    {
        HurtData val;
        if (this.data.fromTarget != null && this.data.fromTarget.livingData != null && this.data.fromTarget.livingData.basicAttackTrueDamage)
        {
            EHurtType ht = this.data.fromTarget.livingData.basicAttackTrueIgnoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData, ht);
        }
        else
        {
            val = FightValMgr.GetHurt(this.data.fromTarget.livingData, this.data.target.livingData);
        }
        val.sourceLiving = this.data.fromTarget;
        this.data.fromTarget.DealDamageTo(this.data.target, val);
        // this.data.target.ChangeHp(val.hurtVal * this.data.hurtPer);
        // Debug.Log(this.data.fromTarget.name + "伤害" + val.hurtVal * this.data.hurtPer);
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void AddHitEffect(GameObject parent, string url, Vector3 pos)
    {
        if (parent == null)
        {
            return;
        }
        if (url == "") return;
        // string url = "Particles/Hero01Hit";
        GameObject obj = UIMgr.Instance.ShowItem(url, parent);
        obj.transform.position = pos;
        // obj.GetComponent<Renderer>().sortingOrder = parent.GetComponent<Renderer>().sortingOrder;
        // this.Hide();
        // this.Dispose();
    }
    protected virtual void AddHitEffect2(GameObject parent)
    {
        if (parent == null)
        {
            return;
        }
        SpriteRenderer spriteRenderer = parent.GetComponent<SpriteRenderer>();
        spriteRenderer.DOKill();
        spriteRenderer.DOColor(Color.red, 0.1f);
        spriteRenderer.DOColor(Color.white, 0.05f).SetDelay(0.1f);

        // string url = "Particles/Hero01Hit";
        // GameObject obj = UIMgr.Instance.ShowItem(url, parent);
        // obj.GetComponent<Renderer>().sortingOrder = parent.GetComponent<Renderer>().sortingOrder;
        // this.Hide();
        // this.Dispose();
    }

    protected virtual void PlaySound()
    {
        if (this.data.sound != 0)
            SoundMgr.Instance.Play(this.data.sound);
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnRemove()
    {
        BulletMgr.Instance.OnRemoveBullet(this);

    }
}