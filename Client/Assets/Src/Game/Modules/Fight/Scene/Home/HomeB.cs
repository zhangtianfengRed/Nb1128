/// <summary>
/// 
/// 长工
/// 2025-12-09 20:02
/// </summary>
public class HomeB : BaseHome
{
    //
    private FightEmote emote;
    //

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
        if (this.emote != null)
            this.emote.Hide();
        base.Hide();
    }
    public override void ChangeHp(HurtData val)
    {
        base.ChangeHp(val);
        if (this.hitNum == 10 && NumberUtils.GetSuccessProbability())
        {
            EnemyMgr.Instance.OnShowEmote(EFightEmoteType.Sad);
        }

    }
    /// <summary>
    /// 
    /// </summary>
    public override void ShowEmote(EFightEmoteType type)
    {
        if (this.emote == null)
        {
            string url = "Prefab/Fight/FightEmote";
            this.emote = UIMgr.Instance.AddPrefab<FightEmote>(url, this.transform.Find("Emote").gameObject);
            this.emote.Show();
        }
        this.emote.SetType(type);
    }
    public override void OnStartFight()
    {
        base.OnStartFight();
    }

}