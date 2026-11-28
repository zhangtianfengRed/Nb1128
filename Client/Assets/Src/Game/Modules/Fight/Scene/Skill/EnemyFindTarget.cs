using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2024-10-24 10:57
/// </summary>
public class EnemyFindTarget
{
    //
    public static EnemyFindTarget Instance;

    public MapData data;
    /// <summary>
    /// 
    /// </summary>
    public EnemyFindTarget()
    {
        Instance = this;
    }
    /// <summary>
    /// 获取对手列表
    /// </summary>
    public List<BaseLiving> GeAntagonistLiving(ERoleCamp camp)
    {
        return camp == ERoleCamp.A ? this.data.livingsB : this.data.livingsA;
    }

    /// <summary>
    /// 获取范围内的怪
    /// </summary>
    public List<BaseLiving> GetAreaTarget(ERoleCamp camp, Vector3 vector3, float area = 1)
    {
        List<BaseLiving> livings = camp == ERoleCamp.B ? this.data.livingsB : this.data.livingsA;
        List<BaseLiving> targets = new List<BaseLiving>();
        if (livings.Count == 0)
        {
            return targets;
        }
        int len = livings.Count;
        BaseLiving living;
        for (int i = 0; i < len; i++)
        {
            living = livings[i];
            if (living != null && living.IsCanBeAtt() && Vector2.Distance(living.transform.position, vector3) <= area)
            {
                targets.Add(living);
            }
        }
        return targets;
    }

    /// <summary>
    /// 获取所有范围的怪并由近到远排序
    /// </summary>
    public List<BaseLiving> GetAreaTargets(ERoleCamp camp, Vector3 vector3)
    {
        List<BaseLiving> livings = camp == ERoleCamp.B ? this.data.livingsB : this.data.livingsA;
        List<BaseLiving> targets = new List<BaseLiving>();
        if (livings.Count == 0)
        {
            return targets;
        }
        int len = livings.Count;
        BaseLiving living;
        for (int i = 0; i < len; i++)
        {
            living = livings[i];
            if (living == null || !living.IsCanBeAtt())
            {
                continue;
            }

            if (living.State == EFightRoleState.Die)
            {
                continue;
            }

            // if (Vector3.Distance(living.transform.position, vector3) > area)
            {
                targets.Add(living);
            }
        }
        targets.Sort((a, b) =>
        {
            float aVal = Vector3.Distance(vector3, a.transform.position);
            float bVal = Vector3.Distance(vector3, b.transform.position);
            return aVal > bVal ? 1 : -1;//距离最近在前面
        });
        return targets;
    }
    public BaseLiving GetTarget(BaseLiving a)
    {
        return a == null ? null : this.GetTarget(a, this.GeAntagonistLiving(a.Camp));
    }
    /// <summary>
    /// 获取所有范围的怪并由近到远排序
    /// </summary>
    public BaseLiving GetTarget(BaseLiving a, List<BaseLiving> listB)
    {
        BaseLiving targetRole = null;

        if (a == null || a.livingData == null || listB == null) return null;

        ETargetType targetType = a.livingData.targetType;
        switch (targetType)
        {
            case ETargetType.Nearest:
                targetRole = this.GetNearestTarget(a, listB);
                break;
            case ETargetType.RemoteFarthest:
                targetRole = this.GetRemoteFarthestTarget(a, listB);
                if (targetRole == null)
                {
                    targetRole = this.GetNearestTarget(a, listB);
                }
                break;
            case ETargetType.Random:
                targetRole = this.GetRandomTarget(a, listB);
                break;
            case ETargetType.HPMax:
                targetRole = this.GetHPMaxTarget(a, listB);
                break;
            case ETargetType.RemoteNearest:
                targetRole = this.GetRemoteNearestTarget(a, listB);
                if (targetRole == null)
                {
                    targetRole = this.GetNearestTarget(a, listB);
                }
                break;
            case ETargetType.RemoteRandom:
                targetRole = this.GetRemoteRandomTarget(a, listB);
                if (targetRole == null)
                {
                    targetRole = this.GetNearestTarget(a, listB);
                }
                break;

            case ETargetType.NearestX:
                targetRole = this.GetNearestXTarget(a, listB);
                break;
        }
        return targetRole;
    }
    /// <summary>
    /// 获取最近目标
    /// </summary>
    private BaseLiving GetNearestTarget(BaseLiving a, List<BaseLiving> listB)
    {
        // float attRange = a.GetAttRange();
        // float attRangeLimit = a.GetAttRangeLimit();
        int len1 = listB.Count;
        BaseLiving b;
        float distance;
        // float attDistance;
        float minDistance = 99999;
        BaseLiving targetRole = null;
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }

            if (b.State == EFightRoleState.Die)
            {
                continue;
            }
            distance = Vector2.Distance(a.transform.position, b.transform.position);
            // distance = b.transform.position.x - a.transform.position.x;
            // if (distance < 0)
            // {
            //     distance = -distance;
            // }
            // Debug.Log("distance:" + distance);
            // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
            // if (distance > attRange || distance < attRangeLimit)
            // {
            //     continue;
            // }
            if (distance < minDistance)
            {
                minDistance = distance;
                targetRole = b;
            }
        }
        return targetRole;

    }
    /// <summary>
    /// 获取远程最远目标
    /// </summary>
    private BaseLiving GetRemoteFarthestTarget(BaseLiving a, List<BaseLiving> listB)
    {
        // float attRange = a.GetAttRange();
        // float attRangeLimit = a.GetAttRangeLimit();
        int len1 = listB.Count;
        BaseLiving b;
        float distance;
        // float attDistance;
        float minDistance = 0;
        BaseLiving targetRole = null;
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }

            if (b.State == EFightRoleState.Die)
            {
                continue;
            }
            if (b.livingData.attType != EAttackType.Remote)
            {
                continue;
            }
            distance = Vector2.Distance(a.transform.position, b.transform.position);
            // distance = b.transform.position.x - a.transform.position.x;
            // if (distance < 0)
            // {
            //     distance = -distance;
            // }
            // Debug.Log("distance:" + distance);
            // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
            // if (distance > attRange || distance < attRangeLimit)
            // {
            //     continue;
            // }
            if (distance > minDistance)
            {
                minDistance = distance;
                targetRole = b;
            }
        }
        return targetRole;

    }
    /// <summary>
    /// 获取远程最近目标
    /// </summary>
    private BaseLiving GetRemoteNearestTarget(BaseLiving a, List<BaseLiving> listB)
    {
        // float attRange = a.GetAttRange();
        // float attRangeLimit = a.GetAttRangeLimit();
        int len1 = listB.Count;
        BaseLiving b;
        float distance;
        // float attDistance;
        float minDistance = 99999;
        BaseLiving targetRole = null;
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }

            if (b.State == EFightRoleState.Die)
            {
                continue;
            }
            if (b.livingData.attType != EAttackType.Remote)
            {
                continue;
            }
            distance = Vector2.Distance(a.transform.position, b.transform.position);
            // distance = b.transform.position.x - a.transform.position.x;
            // if (distance < 0)
            // {
            //     distance = -distance;
            // }
            // Debug.Log("distance:" + distance);
            // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
            // if (distance > attRange || distance < attRangeLimit)
            // {
            //     continue;
            // }
            if (distance < minDistance)
            {
                minDistance = distance;
                targetRole = b;
            }
        }
        return targetRole;

    }
    /// <summary>
    /// 获取远程随机目标
    /// </summary>
    private BaseLiving GetRemoteRandomTarget(BaseLiving a, List<BaseLiving> listB)
    {
        int len1 = listB.Count;
        BaseLiving b;
        List<BaseLiving> targetRoles = new List<BaseLiving>();
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }

            if (b.State == EFightRoleState.Die)
            {
                continue;
            }
            if (b.livingData.attType != EAttackType.Remote)
            {
                continue;
            }
            targetRoles.Add(b);
        }
        if (targetRoles.Count > 0)
        {
            return NumberUtils.GetRange(targetRoles);
        }
        return null;

    }
    /// <summary>
    /// 获取随机目标
    /// </summary>
    private BaseLiving GetRandomTarget(BaseLiving a, List<BaseLiving> listB)
    {
        int len1 = listB.Count;
        if (len1 == 0)
        {
            return null;
        }
        BaseLiving b;
        List<BaseLiving> targetRoles = new List<BaseLiving>();
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }
            targetRoles.Add(b);
            // if (b.State == EFightRoleState.Die)
            // {
            //     continue;
            // }
        }
        if (targetRoles.Count == 0) return null;
        BaseLiving targetRole = targetRoles[NumberUtils.GetRange(0, targetRoles.Count)];
        return targetRole;
    }
    /// <summary>
    /// 
    /// </summary>
    private BaseLiving GetHPMaxTarget(BaseLiving a, List<BaseLiving> listB)
    {
        int len1 = listB.Count;
        if (len1 == 0)
        {
            return null;
        }
        BaseLiving b;
        List<BaseLiving> targetRoles = new List<BaseLiving>();
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }
            targetRoles.Add(b);
            // if (b.State == EFightRoleState.Die)
            // {
            //     continue;
            // }
        }
        if (targetRoles.Count == 0) return null;
        targetRoles.Sort((a1, b1) =>
        {
            return b1.LifeData.currHP.CompareTo(a1.LifeData.currHP);//倒序
        });
        // Debug.Log("targetRoles.Count:" + targetRoles[targetRoles.Count - 1].LifeData.currHP);
        // Debug.Log("targetRoles.0:" + targetRoles[0].LifeData.currHP);

        BaseLiving targetRole = targetRoles[0];
        return targetRole;

    }
    /// <summary>
    /// 获取最近目标
    /// </summary>
    private BaseLiving GetNearestXTarget(BaseLiving a, List<BaseLiving> listB)
    {
        // float attRange = a.GetAttRange();
        // float attRangeLimit = a.GetAttRangeLimit();
        int len1 = listB.Count;
        BaseLiving b;
        float distance;
        // float attDistance;
        float minDistance = 99999;
        BaseLiving targetRole = null;
        for (int j = 0; j < len1; j++)
        {
            b = listB[j];
            if (b == null || !b.IsCanBeAtt())
            {
                continue;
            }

            if (b.State == EFightRoleState.Die)
            {
                continue;
            }
            // distance = Vector2.Distance(a.transform.position, b.transform.position);
            distance = b.transform.position.x - a.transform.position.x;
            if (distance < 0)
            {
                distance = -distance;
            }
            // Debug.Log("distance:" + distance);
            // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
            // if (distance > attRange || distance < attRangeLimit)
            // {
            //     continue;
            // }
            if (distance < minDistance)
            {
                minDistance = distance;
                targetRole = b;
            }
        }
        return targetRole;

    }
    /// <summary>
    ///  固定朝向
    /// </summary>
    // public BaseLiving GetFaceTarget(BaseBarbette a, List<BaseLiving> listB)
    // {
    //     float attRange = a.GetAttRange();
    //     float attRangeLimit = a.GetAttRangeLimit();
    //     int len1 = listB.Count;
    //     BaseLiving b;
    //     float distance;
    //     // float attDistance;
    //     // float minDistance = 99999;
    //     BaseLiving targetRole = null;
    //     // Quaternion vector;
    //     Vector3 startPos = a.GetAttackStartPoint();
    //     float aa = angle_360(startPos, a.GetAttackEndPoint());
    //     float ba;
    //     // Debug.Log("aa:" + aa);
    //     // Debug.Log("attRange:" + attRange);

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
    //         ba = angle_360(startPos, b.transform.position);

    //         // Debug.Log("ba:" + ba);
    //         if (Mathf.Abs(aa - ba) > 5) continue;
    //         // vector = Quaternion.LookRotation(a.transform.position, b.transform.position);
    //         distance = Vector2.Distance(a.transform.position, b.transform.position);
    //         // distance = b.transform.position.x - a.transform.position.x;
    //         // if (distance < 0)
    //         // {
    //         //     distance = -distance;
    //         // }
    //         // Debug.Log("distance:" + distance);
    //         // attDistance = Vector3.Distance(a.transform.position, b.transform.position);
    //         if (distance > attRange || distance < attRangeLimit)
    //         {
    //             continue;
    //         }
    //         // if (distance < minDistance)
    //         // {
    //         //     minDistance = distance;
    //         targetRole = b;
    //         // }
    //     }
    //     return targetRole;
    // }
    // float angle_360(Vector3 from_, Vector3 to_)
    // {
    //     //两点的x、y值  
    //     float x = from_.x - to_.x;
    //     float y = from_.y - to_.y;

    //     //斜边长度  
    //     float hypotenuse = Mathf.Sqrt(Mathf.Pow(x, 2f) + Mathf.Pow(y, 2f));

    //     //求出弧度  
    //     float cos = x / hypotenuse;
    //     float radian = Mathf.Acos(cos);

    //     //用弧度算出角度  
    //     float angle = 180 / (Mathf.PI / radian);

    //     if (y < 0)
    //     {
    //         angle = -angle;
    //     }
    //     else if ((y == 0) && (x < 0))
    //     {
    //         angle = 180;
    //     }
    //     return angle;
    // }
    public BaseLiving GetLossMaxHpLivingByCamp(ERoleCamp camp)
    {
        // BaseLiving lossA = null;
        List<BaseLiving> list;
        if (camp == ERoleCamp.A)
        {
            list = this.GetLossMaxHpLiving(this.data.livingsA);
        }
        else
        {
            list = this.GetLossMaxHpLiving(this.data.livingsB);
        }
        if (list.Count == 0)
        {
            return null;
        }
        return list[0];
    }
    /// <summary>
    /// 获取损失最大血量
    /// </summary>
    protected List<BaseLiving> GetLossMaxHpLiving(List<BaseLiving> livings)
    {
        List<BaseLiving> list = new List<BaseLiving>();
        int len = livings.Count;
        BaseLiving a;
        // BaseLiving lossA = null;
        // float lossMaxHp = 0;
        // float currlossHp;
        for (int i = 0; i < len; i++)
        {
            a = livings[i];
            if (a == null || a.State == EFightRoleState.Die)
            {
                continue;
            }
            // currlossHp = a.LifeData.maxHP - a.LifeData.currHP;
            if (a.LifeData.maxHP > a.LifeData.currHP)
            {
                list.Add(a);
            }
            // if (currlossHp > lossMaxHp)
            // {
            //     lossMaxHp = currlossHp;
            //     lossA = a;
            // }
        }

        list.Sort((a, b) =>
        {
            float aHP = a.LifeData.maxHP - a.LifeData.currHP;
            float bHP = b.LifeData.maxHP - b.LifeData.currHP;
            return aHP > bHP ? -1 : 1;
        });
        return list;
    }

}
