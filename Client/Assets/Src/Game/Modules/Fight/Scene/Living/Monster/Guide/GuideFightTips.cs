using Unity.VisualScripting;
using UnityEngine.UI;

/// <summary>
/// 战斗提示
/// 长工
/// 2025-05-25 16:19
/// </summary>
public class GuideFightTips : BaseUI
{
    public override void Init()
    {
        base.Init();
        this.transform.Find("cancelBtn").GetComponent<Button>().onClick.AddListener(this.OnClick);
    }
    public override void Show()
    {
        base.Show();
        FightMgr.Instance.OnFightPause(true);
    }
    public override void Hide()
    {
        base.Hide();
        this.Dispose();
        FightMgr.Instance.OnFightPause(false);

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnClick()
    {
        this.Hide();
    }
}