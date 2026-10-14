using DG.Tweening;
using UnityEngine;

/// <summary>
/// 角色动作基类
/// 长工
/// 2024-09-22 11:23
/// </summary>
public class BaseRoleAction : MonoBehaviour
{
    //
    public RoleActionType actionType;

    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnDisable()
    {
        this.transform.DOKill();
    }
    /// <summary>
    /// 
    /// </summary>
    protected virtual void OnDestroy()
    {
        this.transform.DOKill();
    }
}
public enum RoleActionType
{
    walk,
    attack,
    die,
    idle,
    hit,
    dance,

}