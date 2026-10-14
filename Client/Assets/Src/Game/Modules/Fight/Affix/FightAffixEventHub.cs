/// <summary>
/// 词缀事件总线：统一转发战斗事件给 AffixMgr。
/// </summary>
public class FightAffixEventHub
{
    public event System.Action<FightAffixEventContext> EventRaised;

    public void Raise(FightAffixEventContext ctx)
    {
        if (ctx == null)
        {
            return;
        }
        this.EventRaised?.Invoke(ctx);
    }
}
