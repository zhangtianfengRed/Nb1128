using UnityEngine;

/// <summary>
/// 眩晕：禁止移动与攻击。
/// </summary>
public class StunBuff : BaseBuff
{
    protected override void OnStart()
    {
        base.OnStart();
        if (this.data == null || this.data.target == null || this.data.target.livingData == null)
        {
            return;
        }
        this.data.target.livingData.stunControl += 1;
        this.data.target.SetState(EFightRoleState.Wait);
    }

    public override void Hide()
    {
        if (this.data != null && this.data.target != null && this.data.target.livingData != null)
        {
            this.data.target.livingData.stunControl = Mathf.Max(0, this.data.target.livingData.stunControl - 1);
        }
        base.Hide();
    }
}
