using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 吕布：魔神降世（基于普攻前触发，带CD）
/// 配置（tb_skill_ref.json）：
/// - CD: 冷却(ms)
/// - para1: 跳斩范围（/1000）
/// - para2: 跳斩伤害倍率（/1000，1000=100%）
/// - para3: 真实伤害是否忽略免伤 avoid（1=是）
/// - para7: 跳斩特效（可空）
/// </summary>
public class LuBuMoShenPassive : MonoBehaviour
{
    private float aoeRange = 1.0f;
    private float damageMul = 1.5f;
    private bool ignoreAvoid;
    private float cd = 8f;
    private float castRange = 0f; // 施法距离（优先用于索敌半径）；0 表示不配置，回退到攻击距离
    private float nextTime;
    private string vfx;

    // ===== 跳劈过程参数（可配置）=====
    private float jumpDuration = 0.35f;     // para4(ms)
    private float jumpHeight = 0.6f;        // para5(/1000)
    private float hitDelay = 0.05f;         // para6(ms)
    private string jumpAnim;                // para8
    private string slashAnim;               // para9
    private bool isPlaying;
    private float nextTryTime;
    private BaseLiving owner;
    private bool canTrigger;
    private bool hookedFightMgr;

    public void Init(SkillRef skillRef)
    {
        if (skillRef != null)
        {
            if (skillRef.para1 > 0) aoeRange = skillRef.para1 / 1000f;
            if (skillRef.para2 > 0) damageMul = skillRef.para2 / 1000f;
            ignoreAvoid = skillRef.para3 == 1;
            if (skillRef.CD > 0) cd = skillRef.CD / 1000f;
            if (skillRef.range > 0) castRange = skillRef.range / 1000f;
            vfx = skillRef.para7;

            if (skillRef.para4 > 0) jumpDuration = skillRef.para4 / 1000f;
            if (skillRef.para5 > 0) jumpHeight = skillRef.para5 / 1000f;
            if (skillRef.para6 > 0) hitDelay = skillRef.para6 / 1000f;
            jumpAnim = skillRef.para8;
            slashAnim = skillRef.para9;
        }
        nextTime = 0;
        isPlaying = false;
        nextTryTime = 0;
    }

    private void Awake()
    {
        owner = this.GetComponent<BaseLiving>();
        canTrigger = false;
        hookedFightMgr = false;
    }

    private void OnEnable()
    {
        TryHookFightMgr();
    }

    private void OnDisable()
    {
        UnhookFightMgr();
        canTrigger = false;
    }

    private void TryHookFightMgr()
    {
        if (hookedFightMgr) return;
        var fight = FightMgr.Instance;
        if (fight == null) return;

        fight.StartAttack -= OnFightStartAttack;
        fight.StartAttack += OnFightStartAttack;
        fight.StopAttack -= OnFightStopAttack;
        fight.StopAttack += OnFightStopAttack;
        fight.StartArrange -= OnFightStartArrange;
        fight.StartArrange += OnFightStartArrange;
        fight.StopArrange -= OnFightStopArrange;
        fight.StopArrange += OnFightStopArrange;

        hookedFightMgr = true;

        // 初始状态：只有真正开始“攻击阶段”才允许触发（防止布阵/准备阶段跳劈）
        canTrigger = false;
    }

    private void UnhookFightMgr()
    {
        if (!hookedFightMgr) return;
        var fight = FightMgr.Instance;
        if (fight != null)
        {
            fight.StartAttack -= OnFightStartAttack;
            fight.StopAttack -= OnFightStopAttack;
            fight.StartArrange -= OnFightStartArrange;
            fight.StopArrange -= OnFightStopArrange;
        }
        hookedFightMgr = false;
    }

    private void OnFightStartAttack()
    {
        canTrigger = true;
    }

    private void OnFightStopAttack()
    {
        canTrigger = false;
    }

    private void OnFightStartArrange()
    {
        canTrigger = false;
    }

    private void OnFightStopArrange()
    {
        // StopArrange 不代表已开始攻击，仍保持 false；等待 StartAttack
        canTrigger = false;
    }

    private void Update()
    {
        if (owner == null) return;
        if (isPlaying) return;

        var fight = FightMgr.Instance;
        if (fight == null || fight.data == null) return;
        // 注意：fight.data.isStart 在进入战斗场景（布阵/准备）阶段就可能为 true；
        // 这里必须以 StartAttack 事件作为“真正开打”的门闩，避免非战斗阶段触发。
        if (!hookedFightMgr) TryHookFightMgr();
        if (!canTrigger) return;
        if (fight.data.isPause) return;      // 暂停时不触发
        if (owner.State == EFightRoleState.Die) return;

        float now = Time.time;
        if (now < nextTime) return;
        if (now < nextTryTime) return;

        // 索敌距离：优先使用“施法距离”（SkillRef.range），未配置则回退到攻击距离
        float searchRange = castRange > 0 ? castRange : owner.GetAttRange();
        BaseLiving best = SelectArmorMaxTargetInRange(owner, searchRange);
        if (best == null)
        {
            // 目标不足时做轻微节流，避免每帧扫描
            nextTryTime = now + 0.2f;
            return;
        }

        nextTime = now + cd;
        PlayJumpSlash(owner, best);
    }

    private void DoAoe(BaseLiving attacker, Vector3 center)
    {
        ERoleCamp enemyCamp = attacker.Camp == ERoleCamp.A ? ERoleCamp.B : ERoleCamp.A;
        List<BaseLiving> targets = EnemyFindTarget.Instance.GetAreaTarget(enemyCamp, center, aoeRange * attacker.livingData.skillRangePer);
        for (int i = 0; i < targets.Count; i++)
        {
            BaseLiving t = targets[i];
            if (t == null || t.State == EFightRoleState.Die) continue;
            EHurtType ht = ignoreAvoid ? EHurtType.TrueIgnoreAvoid : EHurtType.True;
            HurtData hd = FightValMgr.GetHurt(attacker.livingData, t.livingData, ht);
            hd.hurtVal *= damageMul;
            hd.sourceLiving = attacker;
            attacker.DealDamageTo(t, hd);
        }
    }

    private BaseLiving SelectArmorMaxTargetInRange(BaseLiving attacker, float searchRange)
    {
        List<BaseLiving> enemies = EnemyFindTarget.Instance.GeAntagonistLiving(attacker.Camp);
        BaseLiving best = null;
        int bestArmor = int.MinValue;
        for (int i = 0; i < enemies.Count; i++)
        {
            BaseLiving e = enemies[i];
            if (e == null || e.State == EFightRoleState.Die) continue;
            if (!e.IsCanBeAtt()) continue;
            if (searchRange > 0)
            {
                float d = Vector2.Distance(attacker.transform.position, e.transform.position);
                if (d > searchRange) continue;
            }
            int armor = FightValMgr.GetArmorValue(e.livingData);
            if (armor > bestArmor)
            {
                bestArmor = armor;
                best = e;
            }
        }
        return best;
    }

    private void PlayJumpSlash(BaseLiving attacker, BaseLiving best)
    {
        isPlaying = true;

        // 在动作期间尽量锁住内部“攻击节奏”，避免AI立刻切回普通攻击
        attacker.stopTime = Mathf.Max(attacker.stopTime, jumpDuration + 0.2f);
        if (attacker.livingData != null)
        {
            attacker.livingData.lockTargetBySkill = true;
        }

        // 立即打断当前普攻（避免动画事件回调里继续结算普攻伤害）
        attacker.Target = null;
        attacker.SetState(EFightRoleState.attackWait);

        Vector3 endPos = best.transform.position + (attacker.Camp == ERoleCamp.A ? Vector3.left : Vector3.right) * 0.2f;

        // 面向
        attacker.OnChangeAnim(RoleActionType.walk); // 先保证非 idle
        attacker.PlayAnim(jumpAnim);

        // 抛物线跳跃（DOJump 内部是曲线，numJumps=1）
        // DOJump 在部分 DOTween 版本返回 Sequence，这里用 Tween 基类接住，避免类型不匹配
        Tween jumpTween = attacker.transform
            .DOJump(endPos, jumpHeight, 1, jumpDuration)
            .SetEase(Ease.OutQuad)
            .OnUpdate(attacker.OnChangeOrder);

        Sequence seq = DOTween.Sequence();
        seq.Append(jumpTween);

        // 落地：直接播放特效（如果有）并结算 AOE（不播放劈砍动画）
        seq.AppendCallback(() =>
        {
            if (!string.IsNullOrEmpty(vfx))
            {
                GameObject fx = UIMgr.Instance.ShowItem(vfx, FightMgr.Instance.data.enemyData.sceneContainer);
                if (fx != null)
                {
                    fx.transform.position = best.transform.position;
                    TimeDestroy.Add(fx, 1.5f);
                }
            }
            DoAoe(attacker, best.transform.position);
        });

        void OnEnd()
        {
            isPlaying = false;
            if (attacker != null && attacker.livingData != null)
            {
                attacker.livingData.lockTargetBySkill = false;
            }
            if (attacker != null && attacker.State != EFightRoleState.Die)
            {
                attacker.Target = null;
                attacker.SetState(EFightRoleState.Wait);
            }
        }

        seq.OnComplete(OnEnd);
        seq.OnKill(OnEnd);
    }
}

