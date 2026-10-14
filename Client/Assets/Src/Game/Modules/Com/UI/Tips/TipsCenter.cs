using UnityEngine;

/// <summary>
/// tips中心
/// 长工
/// 2023-10-30 11:41
/// </summary>
public class TipsCenter : BaseUI
{
    //
    private BaseTipsView tipsView;
    public event System.Action<BaseTipsData> ShowTips;//
    public void OnShowTips(BaseTipsData baseTipsData)
    {
        this.ShowTips(baseTipsData);
    }
    public static TipsCenter Instance;

    public override void Init()
    {
        base.Init();

        TipsCenter.Instance = this;
        this.ShowTips += OnAddShowTips;
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnAddShowTips(BaseTipsData baseTipsData)
    {
        GameObject parent = GameUI.Instance.tip;
        if (baseTipsData.type == ETipsType.Skill)
        {
            this.AddTips<SkillTipsView>(baseTipsData, parent);
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private BaseTipsView AddTips<T>(BaseTipsData baseTipsData, GameObject parent = null) where T : BaseTipsView
    {
        BaseTipsView baseTipsView = UIMgr.Instance.ShowItem<T>(UIMgr.URL_UI + "Hero/SkillHeadUI", parent);
        baseTipsView.Show(baseTipsData);
        return baseTipsView;
    }
}