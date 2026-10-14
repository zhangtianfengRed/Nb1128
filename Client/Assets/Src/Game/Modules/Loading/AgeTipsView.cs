using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2022-09-05 10:21
/// </summary>
public class AgeTipsView : BaseUI
{
    public override void Init()
    {
        base.Init();

        // this.panelId = PanelId.AgeTips;
        Button close = this.transform.Find("closeBtn").GetComponent<Button>();
        close.onClick.AddListener(this.Hide);
        // close.onClick.AddListener(this.OnClose);
        
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();
        this.Dispose();
    }
}