using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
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
    private void InitRole(SoliderRef soliderRef)
    {
        this.RemoveRole();
        // if (this.roleObj != null)
        // {
        //     return;
        // }
        string url = soliderRef.link;
        GameObject obj = UIMgr.Instance.AddPrefab(url, this.box.Find("RoleBox").gameObject);
        // obj.transform.localScale = Vector3.one * 100;
        obj.transform.localScale *= 300;

        bool badNorth = BadNorthUIPreview.PrepareWorldPreview(obj);
        if (badNorth) obj.transform.localScale = new Vector3(obj.transform.localScale.x, obj.transform.localScale.y, obj.transform.localScale.x);
        obj.transform.localPosition = new Vector3(0, 0, 1000);
        obj.AddComponent<SortingGroup>().sortingOrder = 10;

        FunctionUtils.SetLayerContainsChildren(obj.transform, FightEnum.UI);
        // Transform spear = obj.transform.Find("body/Ani/GreenGoblin_Body/WeaponSocket/spear");
        // if (spear != null)
        //     spear.transform.localPosition = Vector3.zero;
        // SpriteRenderer[] sprites = obj.GetComponentsInChildren<SpriteRenderer>();
        // foreach (var item in sprites)
        // {
        //     item.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        // }
        this.roleObj = obj;
        this.box.transform.Find("desTxt").GetComponent<TextMeshProUGUI>().text = "解锁了 " + soliderRef.name;

        this.currRef = soliderRef;
    }
    /// <summary>
    /// 
    /// </summary>
    private void RemoveRole()
    {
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