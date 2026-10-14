using UnityEngine;

/// <summary>
/// 无敌
/// 长工
/// 2023-11-22 16:22
/// </summary>
public class InvincibleBuff : BaseBuff
{
    //
    private GameObject effect;

    protected override void OnStart()
    {
        base.OnStart();
        this.data.target.livingData.OnChangeInvincible(true);
        this.effect = this.data.target.AddEffect("Particles/Invincible");
    }
    public override void Hide()
    {
        this.data.target.livingData.OnChangeInvincible(false);
        Destroy(this.effect);
        this.effect = null;
        base.Hide();
    }

}