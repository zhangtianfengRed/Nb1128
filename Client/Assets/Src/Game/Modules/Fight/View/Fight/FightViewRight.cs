using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-12 15:37
/// </summary>
public class FightViewRight : BaseFightView
{
    //
    private PropsData propsData;

    public override void Init()
    {
        this.ui = this.transform.Find("right").gameObject;
        base.Init();
        this.outVec = this.initVec + Vector3.right * 300;

        // Button btn;
        // btn = this.ui.transform.Find("GMBtn").GetComponent<Button>();
        // btn.onClick.AddListener(PanelOpen.GM);

        // Transform box = this.ui.transform.Find("box");
        // btn = box.Find("recover").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnRecover);

        // btn = box.Find("rebirth").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnRebirth);

        // btn = box.Find("clean").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnClean);

        // this.propsData = PropMgr.Instance.data;

        // this.mapData.fightUIData.recoverBtnPos = box.Find("recover").position;
        // this.mapData.fightUIData.rebirthBtnPos = box.Find("rebirth").position;

        
    }
    public override void Show()
    {
        base.Show();

    }
    public override void Hide()
    {
        base.Hide();

    }

    public override void OnStartFight()
    {
        base.OnStartFight();
        // this.ShowNum();
    }
    public override void OnEndFight()
    {
        base.OnEndFight();

    }
}