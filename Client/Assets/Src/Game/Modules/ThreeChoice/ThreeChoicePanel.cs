using UnityEngine;

/// <summary>
/// 三选一
/// 长工
/// 2024-09-27 10:06
/// </summary>
public class ThreeChoicePanel : BasePanel
{
    //
    // protected BaseView viewWeapon;

    public override void Init()
    {
        base.Init();
        // this.viewWeapon = this.InitView<ThreeChoiceView>("ThreeChoice/ThreeChoiceUI01");
        this.InitView<ThreeChoiceView>("ThreeChoice/ThreeChoiceUI");

    }
    public override void Show()
    {
        SoliderInfoOverlay.HideIfOpen();
        base.Show();
        // this.ShowFun();
        // Debug.Log(this.viewWeapon.name);
        // Debug.Log(this.view.name);
        // ThreeChoiceMgr.Instance.OnCanWeapon();
        // if (FightMgr.Instance.data.fightStatisticsDate.isWeapon)
        // {
        //     // this.viewWeapon.Show();
        //     this.view.Hide();
        // }
        // else
        // {
        //     // this.viewWeapon.Hide();
        //     this.view.Show();
        // }
        // FightMgr.Instance.OnFightPause(true);
        // FightMgr.Instance.OnLevelStepEnd();

    }
    public override void Hide()
    {
        // Debug.Log("ThreeChoicePanel Hide");
        base.Hide();
        // this.viewWeapon.Hide();
        // FightMgr.Instance.OnFightPause(false);

    }
}
