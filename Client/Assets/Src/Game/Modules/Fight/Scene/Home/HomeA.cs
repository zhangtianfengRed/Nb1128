/// <summary>
/// 
/// 长工
/// 2025-12-10 11:33
/// </summary>
public class HomeA : BaseHome
{
    public override void Init()
    {
        base.Init();


    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
    }
    public override void ChangeHp(HurtData val)
    {
        base.ChangeHp(val);
        if (this.hitNum == 10 && NumberUtils.GetSuccessProbability())
        {
            EnemyMgr.Instance.OnShowEmote(EFightEmoteType.Happy);
        }

    }
}