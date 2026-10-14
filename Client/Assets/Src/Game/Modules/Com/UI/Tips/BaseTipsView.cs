using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-30 11:34
/// </summary>
public class BaseTipsView : BaseUI
{
    //
    private BaseTipsData tipsData;
    private Transform box;

    public override void Init()
    {
        base.Init();
        this.box = this.transform.Find("box");
    }
    public override void Show<T>(T t)
    {
        this.tipsData = t as BaseTipsData;
        base.Show(t);

    }
    public override void Hide()
    {
        base.Hide();
        this.Dispose();
    }
    void Update()
    {
        if (Input.GetMouseButtonUp(0))
        {
            this.Hide();
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt()
    {
       Text txt = this.box.Find("txt").GetComponent<Text>();
       txt.text = this.tipsData.dec;
    }
}