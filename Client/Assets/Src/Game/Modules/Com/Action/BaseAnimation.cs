using System.Collections.Generic;

/// <summary>
/// 
/// 长工
/// 2024-09-26 21:51
/// </summary>
public class BaseAnimation : BaseUI
{
    protected Dictionary<RoleActionType, List<BaseRoleAction>> roleActionDic;
    //
    protected RoleActionType currentActionType;
    public override void Init()
    {
        base.Init();
        BaseRoleAction[] actions = this.GetComponentsInChildren<BaseRoleAction>();
        this.roleActionDic = new Dictionary<RoleActionType, List<BaseRoleAction>>();
        BaseRoleAction action;
        for (int i = 0; i < actions.Length; i++)
        {
            action = actions[i];
            if (!this.roleActionDic.ContainsKey(action.actionType))
            {
                this.roleActionDic.Add(action.actionType, new List<BaseRoleAction>());
            }
            this.roleActionDic[action.actionType].Add(action);
        }
        this.currentActionType = RoleActionType.idle;
    }
    public void PlayAnim(ERoleStateType animName, FunctionUtils.Handler completeCallback)
    {
        this.PlayAnim(animName);
    }
    /// <summary>
    /// 
    /// </summary>
    public void PlayAnim(RoleActionType actionType)
    {
        if (this.currentActionType == actionType)
        {
            return;
        }

        this.OnChangeActionType(currentActionType, false);
        this.OnChangeActionType(actionType, true);
        this.currentActionType = actionType;
    }
    /// <summary>
    /// 
    /// </summary>
    public void PlayAnim(ERoleStateType animName)
    {
        // this.Clear();
        RoleActionType actionType = RoleActionType.walk;
        switch (animName)
        {
            case ERoleStateType.Dead:
                actionType = RoleActionType.die;
                break;
            default:
                actionType = RoleActionType.walk;
                break;
        }
        this.PlayAnim(actionType);
    }

    /// <summary>
    /// 
    /// </summary>
    private void OnChangeActionType(RoleActionType actionType, bool flag)
    {
        if (!this.roleActionDic.ContainsKey(actionType)) return;
        List<BaseRoleAction> actions = this.roleActionDic[actionType];
        foreach (var item in actions)
        {
            item.enabled = flag;
        }
    }
}