/// <summary>
/// 战斗伤害钩子：用于实现“第N下必暴击/首击范围/叠层/普攻附毒”等英雄技能。
/// </summary>
public interface IFightDamageHook
{
    /// <summary>
    /// 造成伤害前（可修改 hurtData，例如强制暴击、真实伤害等）。
    /// </summary>
    void OnBeforeDealDamage(BaseLiving attacker, BaseLiving target, ref HurtData hurtData);

    /// <summary>
    /// 造成伤害后（用于叠层、附加范围伤害、上 Buff 等）。
    /// </summary>
    void OnAfterDealDamage(BaseLiving attacker, BaseLiving target, HurtData hurtData);
}

