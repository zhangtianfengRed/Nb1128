
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 描述：近战怪
/// 长工
/// 2025-05-04 15:25
/// </summary>
public class CombatMonster : Monsters
{
    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    protected override void OnStartAttack()
    {
        // this.skeletonAnimation.AnimationName = ERoleStateType.Attack.ToString();
        base.OnStartAttack();
        if (this.state != EFightRoleState.Attack)
        {
            return;
        }
        if (this.IsDie(this.target))
        {
            this.SetState(EFightRoleState.Wait);
            return;
        }
        this.OnChangeAngles(this.target.transform.position - this.transform.position);
        this.OnHurt();
        this.SetState(EFightRoleState.attackWait);
    }


    /// <summary>
    /// 
    /// </summary>
    private void OnHurt()
    {
        // HurtData hurtData = new HurtData();
        // hurtData.hurtVal = this.GetAtt();
        // hurtData.hurtType = EHurtType.All;
        // hurtData.soundType = this.ItemData.Ref.hitSound;
        // hurtData.power = this.GetData().power;
        HurtData val;
        if (this.livingData != null && this.livingData.basicAttackTrueDamage)
        {
            EHurtType ht = this.livingData.basicAttackTrueIgnoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
            val = FightValMgr.GetHurt(this.livingData, target.livingData, ht);
        }
        else
        {
            val = FightValMgr.GetHurt(this.livingData, target.livingData);
        }
        // 标记：普攻主段伤害（用于按普攻次数计数的被动）
        val.isBasicAttack = true;
        val.attackSerial = this.AttackSerial;
        val.soundType = this.ItemData.Ref.hitSound;
        this.OnHurt(target, val);

        // hurtData.sourceLiving = this;
        // this.target.ChangeHp(val);
        this.OnSputterHurt();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnSputterHurt()
    {
        if (this.ItemData.Ref.sputterAtt != 0)
        {
            Vector3 vector3 = this.target.transform.position;
            float range = this.ItemData.Ref.sputterRange / 1000f * this.livingData.skillRangePer;
            List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(this.target.Camp, vector3, range);
            int len = targets.Count;
            HurtData val;
            BaseLiving target;
            float per = this.ItemData.Ref.sputterAtt / 1000f;
            for (int i = 0; i < len; i++)
            {
                target = targets[i];
                if (this.target.id == target.id)
                {
                    continue;
                }
                val = FightValMgr.GetHurt(this.livingData, target.livingData);
                val.hurtVal *= per;
                // 标记：溅射属于同一次普攻动作，不应额外计数
                val.isBasicAttack = true;
                val.attackSerial = this.AttackSerial;
                this.OnHurt(target, val);
                // val.sourceLiving = this;
                // target.ChangeHp(val);

                // this.OnHurt(target, val);
                // Debug.Log("分裂target:" + target.id + " hurt:" + val.hurtVal);
            }

            // int att = Mathf.FloorToInt(this.ItemData.Ref.sputterAtt / 1000f * this.ItemData.att);
            // for (int i = 0; i < len; i++)
            // {
            //     target = targets[i];
            //     if (this.target.id == target.id)
            //     {
            //         continue;
            //     }
            //     val = FightValMgr.GetHurt(att, target.livingData);
            //     target.ChangeHp(val);
            // }
        }

    }
    protected virtual void OnHurt(BaseLiving target, HurtData val)
    {
        val.sourceLiving = this;
        this.DealDamageTo(target, val);
    }


}