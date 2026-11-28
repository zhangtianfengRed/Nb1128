using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2023-11-09 20:12
/// </summary>
public class BaseCollisionalMgr
{
    public MapData data;
    protected EnemyFindTarget findTarget;

    protected List<BaseLiving> livingsA;//等待活物A
    private List<BaseLiving> awitlivingsA;//等待活物A
    private List<BaseLiving> movelivingsA;//移动活物A
    private List<BaseLiving> attWaitlivingsA;//攻击移动活物A
    private List<BaseLiving> attlivingsA;//攻击活物A
    // private List<BaseLiving> pickuplivingsA;//拾取活物A
    public BaseHome campA;//大本营

    // private List<BaseBarbette> barbettesA;//炮塔
    // private BaseHome carA;//主基地
    // private List<BaseWeapon> weaponsA;//武器
    // private List<BaseWeapon> attWeaponsA;//攻击武器

    // private List<BaseLife> lifesA;//建筑物


    protected List<BaseLiving> livingsB;//等待活物B
    private List<BaseLiving> awitlivingsB;//等待活物B
    private List<BaseLiving> movelivingsB;//移动活物B
    private List<BaseLiving> attWaitlivingsB;//攻击移动活物B
    private List<BaseLiving> attlivingsB;//攻击活物B
    // private List<BaseWeapon> weaponsB;//武器
    public BaseHome campB;//大本营
    public int frameNum;//帧数

    //
    // private List<IAttackRole> attackRolesA;//攻击A
    // private List<IdefenseRole> defenseRolesA;//防守A
    // private List<IAttackRole> attackRolesA;//攻击A
    // private List<IdefenseRole> defenseRolesA;//防守A
    // private List<BaseProp> props;//道具

    public BaseCollisionalMgr()
    {
        this.Init();
        this.findTarget = EnemyFindTarget.Instance;
    }

    public virtual void Init()
    {
        // this.livings = new List<BaseLiving>();
        this.awitlivingsA = new List<BaseLiving>();
        this.movelivingsA = new List<BaseLiving>();
        this.attlivingsA = new List<BaseLiving>();
        this.attWaitlivingsA = new List<BaseLiving>();
        // this.pickuplivingsA = new List<BaseLiving>();

        this.awitlivingsB = new List<BaseLiving>();
        this.movelivingsB = new List<BaseLiving>();
        this.attlivingsB = new List<BaseLiving>();
        this.attWaitlivingsB = new List<BaseLiving>();
    }
    /// <summary>
    /// 准备战斗
    /// </summary>
    public void OnPrepare()
    {
        this.livingsA = this.data.livingsA;
        this.livingsB = this.data.livingsB;
        // this.barbettesA = this.data.barbetteA;
        // this.carA = this.data.carA;
        // this.props = this.data.porps;
    }
    public void OnStartFight()
    {
        // this.campA = this.data.campA;
        // this.campB = this.data.campB;

        // this.carA = this.data.carA;
        this.campA = this.data.homeA;
        this.campB = this.data.homeB;

        this.frameNum = 0;
    }
    // public void OnStartAttack()
    // {
    //     this.campA = this.data.homeA;
    //     this.campB = this.data.homeB;
    // }

    /// <summary>
    /// 检测战斗
    /// </summary>
    public void OnCheckFight(float delta)
    {
        frameNum++;

        // this.OnCheckSpeed(delta);
        this.OnCheckStates(delta);
        this.OnCheckTargets();
        if (frameNum % 5 == 0)
        {
            this.OnCheckTargets2();
        }
        // this.OnCheckStates();
        // this.OnCheckAttackMoves();
        // this.OnCheckProps(this.props, this.carA);

        // float delta = Time.deltaTime;
        foreach (var item in this.awitlivingsA)
        {
            item.OnUpdateWait(delta);
        }
        foreach (var item in this.movelivingsA)
        {
            item.OnUpdateMove(delta);
        }
        foreach (var item in this.attlivingsA)
        {
            item.OnUpdateAttack(delta);
        }
        foreach (var item in this.attWaitlivingsA)
        {
            item.OnUpdateAttackWait(delta);
        }
        // foreach (var item in this.pickuplivingsA)
        // {
        //     item.OnUpdatePickup(delta);
        // }

        // foreach (var item in this.barbettesA)
        // {
        //     if (item.State == EFightRoleState.Attack)
        //         item.OnUpdateAttack(delta);
        // }


        foreach (var item in this.awitlivingsB)
        {
            item.OnUpdateWait(delta);
        }
        foreach (var item in this.movelivingsB)
        {
            item.OnUpdateMove(delta);
        }
        foreach (var item in this.attlivingsB)
        {
            item.OnUpdateAttack(delta);
        }
        foreach (var item in this.attWaitlivingsB)
        {
            item.OnUpdateAttackWait(delta);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCheckSpeed(float delta)
    {
        if (this.data.IsMaxSpeed())
        {
            return;
        }
        this.data.time += delta;
        if (this.data.time > 7)
        {
            float time = this.data.time - 7;
            float speed = ((int)time) * 0.5f + 1;
            if (this.data.fightTimeSpeed < speed)
            {
                FightMgr.Instance.OnFightTimeSpeed(speed);
            }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCheckStates(float delta)
    {
        this.OnCheckState(this.livingsA, this.awitlivingsA, this.movelivingsA, this.attlivingsA, this.attWaitlivingsA, this.livingsB, delta);
        this.OnCheckState(this.livingsB, this.awitlivingsB, this.movelivingsB, this.attlivingsB, this.attWaitlivingsB, this.livingsA, delta);
        // this.OnCheckState(this.awitlivingsA, this.movelivingsA, this.attlivingsA, this.livingsA);
    }
    /**
    *	检测状态
    */
    private void OnCheckState(List<BaseLiving> livings, List<BaseLiving> awitlivings, List<BaseLiving> movelivings, List<BaseLiving> attlivings, List<BaseLiving> attWaitlivings, List<BaseLiving> enemies, float delta)
    {
        awitlivings.Clear();
        movelivings.Clear();
        attlivings.Clear();
        attWaitlivings.Clear();
        int len = livings.Count;
        for (int i = 0; i < len; i++)
        {
            BaseLiving element = livings[i];
            if (element is Solider soldier && soldier.TickShadowOpening(delta, enemies)) continue;
            if (FightMgr.Instance.finalStarSkills.IsCasting(element)) continue;
            switch (element.State)
            {
                // case EFightRoleState.Idle:
                // case EFightRoleState.MoveWait:
                //     awitlivings.Add(element);
                //     break;
                case EFightRoleState.Wait:
                    awitlivings.Add(element);
                    break;
                case EFightRoleState.Run:
                    movelivings.Add(element);
                    break;
                // case EFightRoleState.Pickup:
                //     pickuplivings.Add(element);
                //     break;
                case EFightRoleState.attackWait:
                    attWaitlivings.Add(element);
                    break;
                case EFightRoleState.Attack:
                    // case EFightRoleState.attackWait:
                    // aAttackRoles.push(element);
                    attlivings.Add(element);
                    break;
                case EFightRoleState.Die:
                    // dieRoles.push(element);
                    if (FightMgr.Instance != null && FightMgr.Instance.affixMgr != null)
                    {
                        FightMgr.Instance.affixMgr.OnUnitDead(element, element.LastDamageSource);
                    }
                    livings.Remove(element);
                    if (data.isStart && element && (element is BaseMonster || element is BaseHero))
                    {
                        var stains = element.GetComponentInParent<FightBloodStains>();
                        if (stains) stains.ShowAt(element.transform.position);
                    }
                    // aRoles.splice(index, 1);
                    element.OnDie();
                    len--;
                    i--;
                    break;
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnCheckTargets()
    {
        // this.OnCheckTarget(this.livingsA, this.livingsB);
        this.OnCheckTarget(this.awitlivingsA, this.livingsB, this.campB);
        this.OnCheckTarget(this.attWaitlivingsA, this.livingsB, this.campB);
        this.OnCheckTarget(this.movelivingsA, this.livingsB);
        this.OnCheckTarget(this.attlivingsA, this.livingsB);
        // this.OnCheckTarget(this.weaponsA, this.livingsB);
        // this.OnCheckTarget(this.weaponsB, this.livingsA);
        this.OnCheckTarget(this.awitlivingsB, this.livingsA, this.campA);
        this.OnCheckTarget(this.attWaitlivingsB, this.livingsA, this.campA);
        this.OnCheckTarget(this.movelivingsB, this.livingsA);
        this.OnCheckTarget(this.attlivingsB, this.livingsA);
        // this.OnCheckTarget(this.carA, this.livingsB);

        // this.OnCheckTarget(this.movelivingsB, this.carA);
        // this.onCheckTarget(this.livingsB, this.lifesA);
    }

    private void OnCheckTarget(List<BaseLiving> listA, List<BaseLiving> listB, BaseHome baseCamp)
    {
        int len = listA.Count;
        int len1 = listB.Count;
        BaseLiving a;
        for (int i = 0; i < len; i++)
        {
            a = listA[i];

            // if (a.State != EFightRoleState.Wait)
            // {
            //     continue;
            // }
            if (a.Target == null || a.Target.State == EFightRoleState.Die || !a.Target.IsCanBeAtt())
            {
                this.OnFindTarget(a, listB);
            }

            if (a.Target == null)
            {
                // a.SetState(EFightRoleState.Wait);
                a.SetTarget(baseCamp);
            }
        }
    }
    private void OnCheckTarget(List<BaseLiving> listA, List<BaseLiving> listB)
    {

        int len = listA.Count;
        int len1 = listB.Count;
        if (len1 == 0)
        {
            return;
        }
        BaseLiving a;
        for (int i = 0; i < len; i++)
        {
            a = listA[i];
            if (a.Target == null)
            {
                continue;
            }
            if (a.Target.IsCanBeAtt() && a.Target.livingData.livingType != ELivingType.Camp)
            {
                continue;
            }
            this.OnFindTarget(a, listB);
            // if (a.State != EFightRoleState.Wait)
            // {
            //     continue;
            // }
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCheckTargets2()
    {
        this.OnCheckTarget2(this.movelivingsA, this.livingsB);
        this.OnCheckTarget2(this.movelivingsB, this.livingsA);
    }
    private void OnCheckTarget2(List<BaseLiving> listA, List<BaseLiving> listB)
    {

        int len = listA.Count;
        int len1 = listB.Count;
        if (len1 == 0)
        {
            return;
        }
        BaseLiving a;
        for (int i = 0; i < len; i++)
        {
            a = listA[i];
            if (a.Target == null)
            {
                continue;
            }
            if (a.Target.livingData.livingType == ELivingType.Camp)
            {
                continue;
            }
            this.OnFindTarget(a, listB);
            // if (a.State != EFightRoleState.Wait)
            // {
            //     continue;
            // }
        }
    }

    // private void OnCheckTarget2(List<BaseLiving> listA, List<BaseLiving> listB)
    // {
    //     int len = listA.Count;
    //     int len1 = listB.Count;
    //     BaseLiving a;
    //     for (int i = 0; i < len; i++)
    //     {
    //         a = listA[i];

    //         // if (a.State != EFightRoleState.Wait)
    //         // {
    //         //     continue;
    //         // }
    //         // if (!a.IsCanAtt())
    //         // {
    //         //     continue;
    //         // }
    //         if (a.Target == null || a.Target.State == EFightRoleState.Die)
    //         {
    //             this.OnFindTarget2(a, listB);

    //         }

    //         // if (a.Target == null)
    //         // {
    //         //     if (EFightRoleState.Wait != a.State)
    //         //         a.SetState(EFightRoleState.Wait);
    //         // }

    //     }
    // }

    /// <summary>
    /// 拾取
    /// </summary>
    // private void OnCheckPickupsTarget(List<BaseLiving> listA)
    // {
    //     int len = this.props.Count;
    //     int len1 = listA.Count;
    //     BaseProp prop;
    //     float distance;
    //     BaseHero a;
    //     BaseHero targetRole = null;
    //     float minDistance = 99999;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         a = listA[j] as BaseHero;
    //         if (a == null) continue;
    //         a.Props.Clear();
    //     }
    //     for (int i = 0; i < len; i++)
    //     {
    //         targetRole = null;
    //         minDistance = 99999;
    //         prop = this.props[i];
    //         for (int j = 0; j < len1; j++)
    //         {
    //             a = listA[j] as BaseHero;
    //             if (a == null) continue;
    //             distance = Vector3.Distance(a.transform.position, prop.transform.position);
    //             if (distance < minDistance)
    //             {
    //                 minDistance = distance;
    //                 targetRole = a;
    //             }
    //         }

    //         if (targetRole != null)
    //             targetRole.SetProp(prop);
    //     }
    //     for (int j = 0; j < len1; j++)
    //     {
    //         a = listA[j] as BaseHero;
    //         if (a == null) continue;
    //         if (a.Props.Count == 0)
    //         {
    //             continue;
    //         }
    //         // if (a.State == EFightRoleState.Wait || a.State == EFightRoleState.Idle || a.State == EFightRoleState.Run)
    //         {
    //             a.SetState(EFightRoleState.Pickup);
    //         }
    //     }
    // }
    private void OnFindTarget(BaseLiving a, List<BaseLiving> listB)
    {
        // BaseLiving targetRole = this.GetTarget(a, listB);
        BaseLiving targetRole = EnemyFindTarget.Instance.GetTarget(a, listB);
        a.SetTarget(targetRole);
    }
    // private void OnFindTarget2(BaseLiving a, List<BaseLiving> listB)
    // {
    //     BaseLiving targetRole = EnemyFindTarget.Instance.GetTarget(a, listB);
    //     a.SetTarget(targetRole);
    // }
    // private BaseLiving GetTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     BaseLiving targetRole = null;

    //     ETargetType targetType = a.livingData.targetType;
    //     switch (targetType)
    //     {
    //         case ETargetType.Nearest:
    //             targetRole = this.GetNearestTarget(a, listB);
    //             break;
    //         case ETargetType.Remote:
    //             targetRole = this.GetRemoteTarget(a, listB);
    //             if (targetRole == null)
    //             {
    //                 targetRole = this.GetNearestTarget(a, listB);
    //             }
    //             break;
    //         case ETargetType.Random:
    //             targetRole = this.GetRandomTarget(a, listB);
    //             break;
    //     }
    //     return targetRole;
    // }

    // private void OnFindTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     BaseLiving targetRole = this.GetTarget(a, listB);
    //     a.SetTarget(targetRole);
    // }

    /// <summary>
    /// 
    /// </summary>
    // private void OnFindTarget(BaseLiving a, BaseHome b)
    // {
    //     BaseLiving targetRole = this.GetTarget(a, b);
    //     a.SetTarget(targetRole);
    // }
    /// <summary>
    /// 
    /// </summary>
    // private BaseLiving GetTarget(BaseBarbette a, List<BaseLiving> listB, BaseRole barbetteBody)
    // {
    //     int len1 = listB.Count;
    //     if (len1 == 0)
    //     {
    //         return null;
    //     }
    //     BaseLiving targetRole = listB[NumberUtils.GetRange(0, len1)];
    //     return targetRole;
    // }
    // private BaseLiving GetTarget(BaseLiving a, BaseHome b)
    // {
    //     // if (a == null)
    //     // {
    //     //     return null;
    //     // }
    //     float distance;
    //     if (b.State == EFightRoleState.Die)
    //     {
    //         return null;
    //     }
    //     distance = b.GetAttPos().x - a.transform.position.x;
    //     if (distance < 0)
    //     {
    //         distance = -distance;
    //     }
    //     // distance = Vector3.Distance(a.transform.position, b.transform.position);
    //     // Debug.Log("distance:" + distance);
    //     // Debug.Log("a.GetAttRange():" + a.GetAttRange());
    //     if (a.GetAttRange() >= distance)
    //     {
    //         return b;
    //     }
    //     return null;
    // }
    // private BaseBarbette GetTarget(BaseLiving a, List<BaseBarbette> listB)
    // {
    //     BaseBarbette targetRole = null;
    //     int len1 = listB.Count;
    //     BaseBarbette b;
    //     float distance;
    //     // float attDistance;
    //     float minDistance = 99999;
    //     // BaseLiving targetRole = null;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (b.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         // distance = Vector3.Distance(baseLiving.transform.position, b.transform.position);
    //         distance = b.transform.position.x - a.transform.position.x;
    //         if (distance < 0)
    //         {
    //             distance = -distance;
    //         }
    //         // Debug.Log("distance:" + distance);
    //         // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
    //         // if (distance > attRange || distance < attRangeLimit)
    //         // {
    //         //     continue;
    //         // }
    //         if (distance < minDistance)
    //         {
    //             minDistance = distance;
    //             targetRole = b;
    //         }
    //     }
    //     return targetRole;
    // }

    // private BaseLiving GetTarget(BaseBarbette a, List<BaseLiving> listB, BaseRole barbetteBody)
    // {
    //     BaseLiving targetRole = null;

    //     ETargetType targetType = a.BarbetteData.targetType;
    //     switch (targetType)
    //     {
    //         case ETargetType.Nearest:
    //             targetRole = this.GetNearestTarget(a, listB);
    //             break;
    //         case ETargetType.Remote:
    //             targetRole = this.GetRemoteTarget(a, listB);
    //             if (targetRole == null)
    //             {
    //                 targetRole = this.GetNearestTarget(a, listB);
    //             }
    //             break;
    //         case ETargetType.Random:
    //             targetRole = this.GetRandomTarget(a, listB);
    //             break;
    //     }
    //     return targetRole;
    // }
    /// <summary>
    /// 获取最近目标
    /// </summary>
    // private BaseLiving GetNearestTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     // float attRange = a.GetAttRange();
    //     // float attRangeLimit = a.GetAttRangeLimit();
    //     int len1 = listB.Count;
    //     BaseLiving b;
    //     float distance;
    //     // float attDistance;
    //     float minDistance = 99999;
    //     BaseLiving targetRole = null;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (!b.IsCanBeAtt())
    //         {
    //             continue;
    //         }

    //         if (b.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         distance = Vector2.Distance(a.transform.position, b.transform.position);
    //         // distance = b.transform.position.x - a.transform.position.x;
    //         // if (distance < 0)
    //         // {
    //         //     distance = -distance;
    //         // }
    //         // Debug.Log("distance:" + distance);
    //         // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
    //         // if (distance > attRange || distance < attRangeLimit)
    //         // {
    //         //     continue;
    //         // }
    //         if (distance < minDistance)
    //         {
    //             minDistance = distance;
    //             targetRole = b;
    //         }
    //     }
    //     return targetRole;

    // }
    /// <summary>
    /// 获取远程目标
    /// </summary>
    // private BaseLiving GetRemoteTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     // float attRange = a.GetAttRange();
    //     // float attRangeLimit = a.GetAttRangeLimit();
    //     int len1 = listB.Count;
    //     BaseLiving b;
    //     float distance;
    //     // float attDistance;
    //     float minDistance = 99999;
    //     BaseLiving targetRole = null;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (!b.IsCanBeAtt())
    //         {
    //             continue;
    //         }

    //         if (b.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         if (b.livingData.attType != EAttackType.Remote)
    //         {
    //             continue;
    //         }
    //         distance = Vector2.Distance(a.transform.position, b.transform.position);
    //         // distance = b.transform.position.x - a.transform.position.x;
    //         // if (distance < 0)
    //         // {
    //         //     distance = -distance;
    //         // }
    //         // Debug.Log("distance:" + distance);
    //         // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
    //         // if (distance > attRange || distance < attRangeLimit)
    //         // {
    //         //     continue;
    //         // }
    //         if (distance < minDistance)
    //         {
    //             minDistance = distance;
    //             targetRole = b;
    //         }
    //     }
    //     return targetRole;

    // }
    /// <summary>
    /// 获取随机目标
    /// </summary>
    // private BaseLiving GetRandomTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     int len1 = listB.Count;
    //     if (len1 == 0)
    //     {
    //         return null;
    //     }
    //     BaseLiving b;
    //     List<BaseLiving> targetRoles = new List<BaseLiving>();
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (!b.IsCanBeAtt())
    //         {
    //             continue;
    //         }
    //         targetRoles.Add(b);
    //         // if (b.State == EFightRoleState.Die)
    //         // {
    //         //     continue;
    //         // }
    //     }
    //     if (targetRoles.Count == 0) return null;
    //     BaseLiving targetRole = targetRoles[NumberUtils.GetRange(0, targetRoles.Count)];
    //     return targetRole;
    // }
    /// <summary>
    /// 
    /// </summary>
    // private BaseLiving GetTarget(BaseLiving a, List<BaseLiving> listB)
    // {
    //     // if (a == null)
    //     // {
    //     //     return null;
    //     // }
    //     int len1 = listB.Count;
    //     BaseLiving b;
    //     float distance;
    //     float minDistance = 99999;
    //     BaseLiving targetRole = null;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (!b.IsCanBeAtt())
    //         {
    //             continue;
    //         }
    //         if (b.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         // if (b.IsTaunt())
    //         // {
    //         //     targetRole = b;
    //         //     break;
    //         // }
    //         // distance = Vector3.Distance(a.GetOriginPos(), b.transform.position);

    //         // if (a.GetWarnRange() < distance)
    //         // {
    //         //     continue;
    //         // }
    //         distance = b.transform.position.x - a.transform.position.x;
    //         if (distance < 0)
    //         {
    //             distance = -distance;
    //         }

    //         if (distance < minDistance)
    //         {
    //             minDistance = distance;
    //             targetRole = b;
    //         }
    //     }
    //     return targetRole;
    // }
    /// <summary>
    /// 
    /// </summary>
    // private BaseLife GetTarget(GameObject a, List<BaseLife> listB)
    // {
    //     int len1 = listB.Count;
    //     BaseLife b;
    //     float distance;
    //     float minDistance = 99999;
    //     BaseLife targetRole = null;
    //     for (int j = 0; j < len1; j++)
    //     {
    //         b = listB[j];
    //         if (b.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         distance = Vector3.Distance(a.transform.position, b.transform.position);
    //         if (distance < minDistance)
    //         {
    //             minDistance = distance;
    //             targetRole = b;
    //         }
    //     }
    //     return targetRole;
    // }
    /// <summary>
    /// 检测等待s
    /// </summary>
    private void OnCheckAttackMoves()
    {
        // this.OnCheckAttackMove(this.awitlivingsA);
        // this.OnCheckAttackMove(this.attMovelivingsA);
        // this.OnCheckAwit(this.barbettesA);
        // this.OnCheckAttackMove(this.attMovelivingsB);
        // this.OnCheckAttackMove(this.carA, this.livingsB);
    }
    /// <summary>
    /// 
    /// </summary>
    // private void OnCheckAwit(List<BaseBarbette> listA)
    // {
    //     int len = listA.Count;
    //     BaseBarbette a;
    //     float distance;
    //     for (int i = 0; i < len; i++)
    //     {
    //         a = listA[i];
    //         if (a.Target == null)
    //         {
    //             continue;
    //         }
    //         if (a.State != EFightRoleState.Attack)
    //         {
    //             distance = Vector3.Distance(a.transform.position, a.Target.transform.position);
    //             if (distance < a.GetAttRange())
    //             {
    //                 a.SetState(EFightRoleState.Attack);
    //             }
    //         }
    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnCheckAttackMove(BaseHome baseCar, List<BaseLiving> listB)
    // {
    //     if (baseCar.State != EFightRoleState.Attack)
    //     {
    //         return;
    //     }
    //     int len = listB.Count;
    //     Vector3 pos = baseCar.GetAttPos();
    //     BaseLiving a;
    //     for (int i = 0; i < len; i++)
    //     {
    //         a = listB[i];
    //         if (a.State == EFightRoleState.Die)
    //         {
    //             continue;
    //         }
    //         // Debug.Log(a.transform.position.x + " " + pos.x);
    //         if (a.transform.position.x < pos.x)
    //         {
    //             // baseCar.OnImpact();
    //             break;
    //         }
    //     }
    // }

    /// <summary>
    /// 
    /// </summary>
    // private void OnCheckAttackMove(List<BaseLiving> listA)
    // {
    //     int len = listA.Count;
    //     // int len1 = listB.Count;
    //     BaseLiving a;
    //     float distance;
    //     for (int i = 0; i < len; i++)
    //     {
    //         a = listA[i];
    //         if (a.Target == null)
    //         {
    //             continue;
    //         }
    //         distance = Vector3.Distance(a.transform.position, a.Target.transform.position);
    //         if (distance < a.GetAttRange())
    //         {
    //             a.SetState(EFightRoleState.Attack);
    //         }
    //         else
    //         {
    //             // a.SetState(EFightRoleState.AttackMove);
    //         }

    //     }
    // }
    /// <summary>
    /// 
    /// </summary>
    // private void OnCheckProps(List<BaseProp> listA, BaseHome target)
    // {
    //     if (target.State != EFightRoleState.Impact)
    //     {
    //         return;
    //     }
    //     int len = listA.Count;
    //     BaseProp a;
    //     float distance;
    //     Vector3 vector3 = target.GetAttPos();
    //     // float pickingRegion = target.GetPickingRegion();

    //     for (int i = 0; i < len; i++)
    //     {
    //         a = listA[i];
    //         if (a.State == EFightRoleState.Die)
    //         {
    //             a.OnDie();
    //             len--;
    //             i--;
    //             continue;
    //         }
    //         // if (a.Target != null)
    //         // {
    //         //     continue;
    //         // }
    //         // if (a.State != EFightRoleState.attack)
    //         {
    //             // distance = Vector3.Distance(a.transform.position, vector3);
    //             // if (distance < pickingRegion)
    //             if (a.transform.position.x < vector3.x)
    //             {
    //                 a.SetTarget(target);
    //             }
    //         }
    //     }

    // }

    /// <summary>
    /// 检测结果
    /// </summary>
    public virtual void OnCheckResult()
    {
        // 主动退出（levelResult=3）时，不再触发胜/负结算，
        // 否则会出现：先弹“退出结算(Out)”，随后又因死亡判定弹“胜利/失败结算”。
        try
        {
            if (FightMgr.Instance != null &&
                FightMgr.Instance.data != null &&
                FightMgr.Instance.data.fightStatisticsDate != null &&
                FightMgr.Instance.data.fightStatisticsDate.levelResult == 3)
            {
                return;
            }
        }
        catch
        {
            // ignore
        }
        if (this.campA.State == EFightRoleState.Die)
        {
            FightMgr.Instance.OnEndFight(EFightBalanceType.Fail);
            FightMgr.Instance.OnEnterLevelResult(false);
            PanelOpen.FightBalance(EFightBalanceType.Fail);
            // PanelOpen.FightFail();
        }
        else if (this.campB.State == EFightRoleState.Die)
        {
            // FightMgr.Instance.OnCheckResult();

            FightMgr.Instance.OnEndFight(EFightBalanceType.Win);
            FightMgr.Instance.OnEnterLevelResult(true);
            PanelOpen.FightBalance(EFightBalanceType.Win);
        }
        else
        {
            if (this.livingsA.Count == 0 || this.livingsB.Count == 0)
            {
                // Debug.Log("表情");
                // FightMgr.Instance.OnStopAttack();
                if (this.data.enemyData.isShowEmote)
                {
                    this.data.enemyData.isShowEmote = false;
                    if (NumberUtils.GetSuccessProbability())
                    {
                        return;
                    }
                    if (this.livingsA.Count >= 10 || this.livingsB.Count >= 10)
                        this.campB.ShowEmote(this.livingsB.Count != 0 ? EFightEmoteType.Happy : EFightEmoteType.Sad);
                }

            }
        }
    }
    /// <summary>
    /// 检测结果
    /// </summary>
    public virtual void OnCheckResult2()
    {
        if (this.livingsA.Count == 0 && this.livingsB.Count == 0)
        {
            FightMgr.Instance.OnStopAttack();
            return;
        }

        // 一方被清场后，记录幸存方的攻塔状态，以便该方小兵加速赶往防御塔；
        // 回合仍严格等到双方小兵全灭后才结束。
        if (this.data == null || this.data.enemyData == null)
        {
            return;
        }

        if (this.livingsA.Count == 0 || this.livingsB.Count == 0)
        {
            ERoleCamp winnerCamp = this.livingsA.Count > 0 ? ERoleCamp.A : ERoleCamp.B;
            this.data.enemyData.BeginTowerAssault(winnerCamp);
        }
    }

    /// <summary>
    /// 所有英雄归位
    /// </summary>
    // private bool AllIsHoming()
    // {
    //     int len = this.livingsA.Count;
    //     bool isHoming = true;
    //     Hero hero;
    //     for (int i = 0; i < len; i++)
    //     {
    //         hero = this.livingsA[i] as Hero;
    //         if (hero != null && !hero.GetData().isHoming)
    //         {
    //             isHoming = false;
    //             break;
    //         }
    //     }
    //     return isHoming;
    // }
}
