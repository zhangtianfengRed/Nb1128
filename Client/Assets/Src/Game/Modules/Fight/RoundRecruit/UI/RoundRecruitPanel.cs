/// <summary>
/// 回合招募选择（战斗内）面板：通过 Addressables key 加载 UI prefab。
/// </summary>
public class RoundRecruitPanel : BasePanel
{
    public override void Init()
    {
        base.Init();
        // UI prefab 已更名为 RoundSkill（Addressables key 也对应更名）；RoundRecruitAddressables 仍做兼容映射
        this.InitViewAddressable<RoundSkillView>(RoundSkillAddressables.UI_RoundSkill);
    }

    public override async System.Threading.Tasks.Task InitAsync()
    {
        base.Init();
        await this.InitViewAddressableAsync<RoundSkillView>(RoundSkillAddressables.UI_RoundSkill);
    }
}

