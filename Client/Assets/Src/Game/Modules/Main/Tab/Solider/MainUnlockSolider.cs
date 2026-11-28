using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主界面解锁士兵
/// 长工
/// 2025-05-21 17:21
/// </summary>
public class MainUnlockSolider : BaseUI
{
    //
    private List<SoliderRef> list;
    //
    private Transform box;
    private Button upBtn;
    private GameObject roleObj;
    private SoliderRef currRef;
    private int roleLoadToken;
    public override void Init()
    {
        base.Init();
        this.box = this.transform.Find("Box");

        Button btn;
        btn = this.box.Find("ConfirmBtn").GetComponent<Button>();
        btn.onClick.AddListener(this.OnClose);
        this.upBtn = btn;

    }
    public override void Show<T>(T t)
    {
        this.list = t as List<SoliderRef>;
        base.Show(t);

        this.gameObject.SetActive(true);


        this.InitData();

        GuideMgr.Instance.OnStartGuideById(EGuideId.ID_20003, this.upBtn.gameObject);
    }
    public override void Hide()
    {
        base.Hide();
        this.gameObject.SetActive(false);
        this.RemoveRole();

        if (GuideMgr.Instance.data.itemData.id == (int)EGuideId.ID_20004)
            GuideMgr.Instance.OnChangeGuide(EGuideId.ID_20004);
    }
    /// <summary>
    /// 
    /// </summary>
    private void InitData()
    {
        SoliderRef soliderRef = this.list[0];
        this.list.RemoveAt(0);
        this.InitRole(soliderRef);

    }
    /// <summary>
    /// 
    /// </summary>
    private async void InitRole(SoliderRef soliderRef)
    {
        RemoveRole();
        currRef = soliderRef;
        box.Find("desTxt").GetComponent<TextMeshProUGUI>().text = "解锁了 " + soliderRef.name;
        int token = roleLoadToken;
        bool IsCurrent() => this != null && token == roleLoadToken && gameObject.activeInHierarchy;
        GameObject image = await RecoveredRoleImage.CreateAsync(box.Find("RoleBox"), soliderRef.soliderType,
            soliderRef.level, new Vector2(360f, 360f), Vector2.zero, false, IsCurrent);
        if (!IsCurrent())
        {
            if (image != null) Destroy(image);
            return;
        }
        roleObj = image;
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveRole()
    {
        roleLoadToken++;
        if (this.roleObj != null)
        {
            GameObject.Destroy(this.roleObj);
            this.roleObj = null;
        }
    }
    /// <summary>
    /// 
    /// </summary>
    private void OnClose()
    {
        if (this.list.Count > 0)
        {
            this.InitData();
        }
        else
        {
            this.Hide();
        }

        SoliderMgr.Instance.OnChangeSoliderByRef(this.currRef);
    }
}