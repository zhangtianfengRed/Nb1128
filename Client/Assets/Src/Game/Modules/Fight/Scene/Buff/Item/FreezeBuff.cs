using UnityEngine;

/// <summary>
/// 冰冻：禁止移动与攻击。
/// </summary>
public class FreezeBuff : BaseBuff
{
    protected override void OnStart()
    {
        base.OnStart();
        if (this.data == null || this.data.target == null || this.data.target.livingData == null)
        {
            return;
        }
        this.data.target.livingData.freezeControl += 1;
        this.data.target.SetState(EFightRoleState.Wait);
    }

    public override void Hide()
    {
        if (this.data != null && this.data.target != null && this.data.target.livingData != null)
        {
            this.data.target.livingData.freezeControl = Mathf.Max(0, this.data.target.livingData.freezeControl - 1);
        }
        base.Hide();
    }
}
