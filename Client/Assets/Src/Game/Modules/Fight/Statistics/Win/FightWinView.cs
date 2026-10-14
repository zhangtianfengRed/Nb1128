using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 
/// 长工
/// 2023-10-10 10:27
/// </summary>
public class FightWinView : BaseView
{
    //
    private MapData date;

    public override void Init()
    {
        base.Init();

        this.panelId = PanelId.FightWin;
        this.date = FightMgr.Instance.data;

        Button btn;

        // btn = this.transform.Find("returnBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnClose);
        // btn = this.transform.Find("nextBtn").GetComponent<Button>();
        // btn.onClick.AddListener(this.OnNext);
        btn = this.transform.Find("bottom/cancelBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnCancel);

    }
    public override void Show()
    {
        base.Show();
        this.InitTxt();
    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitTxt()
    {
        // this.date.cellNum;
        Transform box = this.transform.Find("box/infoBox");
        TextMeshProUGUI txt;

        int val = FightStatisticsMgr.Instance.GetInterest() + this.date.enemyData.levelRef.gold;
        txt = box.Find("txt").GetComponent<TextMeshProUGUI>();
        txt.text = "GOLD+" + val + "G";

        FightStatisticsMgr.Instance.OnChangeFightMoney(val);
        // txt = box.Find("eliteText").GetComponent<Text>();
        // txt.text = "击杀精英怪物X" + this.date.eliteNum;
        // txt = box.Find("monsterTxt").GetComponent<Text>();
        // txt.text = "击杀普通怪物X" + this.date.monsterNum;
        // txt = box.Find("bossTxt").GetComponent<Text>();
        // txt.text = "击杀BOSSX" + this.date.bossNum;

        // txt = box.Find("cellTxt").GetComponent<Text>();
        // txt.text = "探索格子(" + this.date.cellNum + "/" + ThreeConsumptionsEnum.GRID_All + ")";

        // txt = this.transform.Find("title/nameTxt").GetComponent<Text>();
        // txt.text = FightMgr.Instance.data.mainCopyData.levelEnterRef.name;

    }
    /// <summary>
    /// 
    /// </summary>
    private void OnNext()
    {
        this.OnClose();
        // if (FightMgr.Instance.data.mainCopyData.type == ELevelEnterType.Type4)
        // {
        //     PanelOpen.MainIntegralCopy();
        // }
        // else
        // {
        //     PanelOpen.MainCopy();
        // }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnCancel()
    {
        this.OnClose();
    }
    /// <summary>
    /// 
    /// </summary>
    protected override void OnClose()
    {
        base.OnClose();

        // RoundRecruit/RoundSkill UI 使用 Addressables 资源；退出战斗时若释放预加载资源而面板仍被缓存复用，
        // WebGL 下可能出现“引用丢失/白图”。这里先销毁面板实例再释放资源。
        PanelMgr.Instance.DisposePanelIfExists(PanelId.RoundRecruit);

        // 退出战斗：先销毁/清空战斗对象池实例，再释放预加载资源并触发 UnloadUnusedAssets。
        // 否则对象池里残留的实例（inactive）可能因 UnloadUnusedAssets 被卸载掉 AnimatorController 等依赖，
        // 下次复用时出现 Animator.controller 为空/动画不播等“真机偶发”问题。
        FightPoolMgr.Instance.ClearAll(true);
        FightUnitAddressablesPreloader.ReleaseFightPreloadedAssets(true);
        PanelMgr.Instance.DisposePanelIfExists(PanelId.Fight);
        PanelOpen.Main();

    }
}