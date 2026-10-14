using System.Collections.Generic;

/// <summary>
/// 弹射
/// 长工
/// 2024-11-28 21:30
/// </summary>
public class PunctureTrackBullet : TrackBullet
{
    private PunctureBulletData Data => this.data as PunctureBulletData;

    public override void Init()
    {
        base.Init();
        this.sortingGroup.sortingOrder = 2000;

    }
    public override void Show()
    {
        base.Show();

    }

    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnChangeOrder()
    {
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnRemove()
    {
        if (this.Data.puncture == 0)
        {
            base.OnRemove();
            return;
        }
        this.OnPuncture();
    }
    protected override void HitTarget()
    {
        // base.HitTarget();
        if (this.data.target != null)
        {
            HurtData val = FightValMgr.GetHurt(this.Data.bulletAttribute, this.data.target.livingData);
            val.sourceLiving = this.data.fromTarget;
            this.data.target.ChangeHp(val);
        }


    }
    /// <summary>
    /// 穿刺
    /// </summary>
    private void OnPuncture()
    {
        // if (this.Data.puncture == 0)
        // {
        //     return;
        // }
        // SkillRef thunderstrike = this.Data.skillAttribute.thunderstrike;
        // if (!NumberUtils.GetSuccessProbability(thunderstrike.para1))
        // {
        //     return;
        // }
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTargets(this.data.targetCamp, this.data.hurtPos);
        if (targets.Count == 0)
        {
            return;
        }
        BaseLiving target = targets[targets.Count - 1];

        this.Data.puncture--;
        data.startPos = target.GetAttPos();
        // this.data.hurtPos = this.data.hurtPos;

        // data.target = target;
        data.SetTarget(target);
        this.targetPos = data.hurtPos;
        // data.type = EBulletType.Puncture;
        // BulletMgr.Instance.OnAddBullet(data);

    }

}