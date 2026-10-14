using UnityEngine;

/// <summary>
/// 
/// 长工
/// 2025-11-06 20:49
/// </summary>
public class LivingTag : BaseUI
{
    // public SoliderData ItemData => this.livingData as SoliderData;
    protected SoliderData livingData;
    //
    private Transform synergyTF;
    private Transform bondTF;

    public override void Init()
    {
        base.Init();
        this.synergyTF = this.transform.Find("Synergy");
        this.bondTF = this.transform.Find("Bond");
    }
    public override void Show<T>(T t)
    {
        this.livingData = t as SoliderData;
        base.Show();
        this.OnChange();
    }
    public override void Hide()
    {
        base.Hide();
        this.synergyTF.gameObject.SetActive(false);
        this.bondTF.gameObject.SetActive(false);
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChange()
    {
        this.synergyTF.gameObject.SetActive(this.livingData.synergyVal != 0);
        this.bondTF.gameObject.SetActive(this.livingData.seriesVal != 0);
    }
}