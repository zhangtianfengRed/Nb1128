using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2024-03-16 10:32
/// </summary>
public class BasePropUI : BaseUI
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
    /// <summary>
    /// 
    /// </summary>
    public virtual void ShowIcon(string iconUrl)
    {
        Image icon = this.transform.Find("box/icon").GetComponentInChildren<Image>();
        SpriteLoader.SetSpriteAsync(icon, iconUrl);
    }
}