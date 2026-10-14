using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主界面的基类
/// 长工
/// 2025-05-15 11:05
/// </summary>
public class MainHomeBaseItem : BaseUI
{
    //
    public MainHomeBaseData itemData;
    public Button upBtn;

    public override void Init()
    {
        base.Init();
        this.upBtn = this.transform.Find("UpBtn").GetComponent<Button>();
        this.upBtn.onClick.AddListener(this.OnUp);

    }
    public override void Show<T>(T t)
    {
        this.itemData = t as MainHomeBaseData;
        base.Show(t);
        this.InitData();

    }
    public override void Hide()
    {
        base.Hide();

    }
    /// <summary>
    /// 
    /// </summary>
    public void InitData()
    {
        // this.transform.Find("nameTxt").GetComponent<TextMeshProUGUI>().text = itemData.currRef.name;
        // this.transform.Find("desTxt").GetComponent<TextMeshProUGUI>().text = itemData.currRef.des;
        // this.transform.Find("lvBox/txt").GetComponent<TextMeshProUGUI>().text = "Lv" + itemData.currRef.level;

        Transform InfoBox = this.transform.Find("InfoBox");
        // if (this.itemData.nextRef != null)
        // {
        //     this.InitInfo(InfoBox.Find("Hp"), this.itemData.currRef.hp, this.itemData.nextRef.hp);
        // }
        // else
        // {
        //     this.InitInfo(InfoBox.Find("Hp"), this.itemData.currRef.hp, 0);
        // }

        // bool flag = this.itemData.nextRef != null;
        // if (flag)
        // {
        //     this.upBtn.GetComponentInChildren<TextMeshProUGUI>().text = NumberUtils.FormatNumber(this.itemData.currRef.coinNum);
        // }
        // this.upBtn.gameObject.SetActive(flag);

        this.InitUnlockSoliderDes();
        this.OnChangeMoney();
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitInfo(Transform box, int currNum, int nextNum)
    {
        box.Find("txt").GetComponent<TextMeshProUGUI>().text = NumberUtils.FormatNumber(currNum);
        if (nextNum != 0)
        {
            box.Find("nextTxt").GetComponent<TextMeshProUGUI>().text = "+" + NumberUtils.FormatNumber(nextNum - currNum);
        }
        else
        {
            box.Find("nextTxt").GetComponent<TextMeshProUGUI>().text = "";
        }

    }
    /// <summary>
    /// 
    /// </summary>
    private void InitUnlockSoliderDes()
    {
        // SoliderRef soliderRef = SoliderMgr.Instance.GetNextUnlockSolider();
        // string str = "";
        // if (soliderRef != null)
        // {
        //     str = "Unlock " + soliderRef.name + " when Lv" + soliderRef.baseLevel;
        // }
        // this.transform.Find("desTxt").GetComponent<TextMeshProUGUI>().text = str;
    }
    /// <summary>
    /// 
    /// </summary>
    public void OnChangeMoney()
    {
        // int val = this.itemData.currRef.coinNum;
        // this.upBtn.GetComponentInChildren<TextMeshProUGUI>().color = PlayerMgr.Instance.HasMoney(val, false) ? Color.green : Color.red;
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnUp()
    {
        // int val = this.itemData.currRef.coinNum;
        // if (!PlayerMgr.Instance.HasMoney(val))
        // {
        //     return;
        // }
        // PlayerMgr.Instance.UpdataMoney(-val);
        // SoliderMgr.Instance.OnUpHomeBase(this);
        // SoundMgr.Instance.Play(SoundId.SoliderUp);

        this.OnEffect();
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnEffect()
    {
        string url = "Effect/Upgrate";
        Transform icon = this.transform.Find("icon");
        if (icon == null) return;
        _ = this.PlayEffectAsync(url, icon.gameObject);
    }

    private async System.Threading.Tasks.Task PlayEffectAsync(string url, GameObject parent)
    {
        if (parent == null) return;
        GameObject obj = await UIMgr.Instance.AddPrefabAsync(url, parent);
        if (obj != null)
        {
            obj.transform.localScale = Vector3.one * 30f;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public void OnChangeRed()
    {
        // this.upBtn.transform.Find("Red").gameObject.SetActive(SoliderMgr.Instance.IsHomeBaseRed(this.itemData));
    }

}