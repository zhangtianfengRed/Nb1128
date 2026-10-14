using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 
/// 长工
/// 2025-12-07 10:49
/// </summary>
public class GuideFightBgItemDrag : FightBgItemDrag
{
    private bool isFirstFight;

    public override void Init()
    {
        base.Init();

    }
    public override void Show()
    {
        base.Show();
        // this.isFirstFight = GuideMgr.Instance.IsFirstFight();

    }
    public override void Hide()
    {
        base.Hide();
        // this.isFirstFight = false;
    }
    public override void OnDrag(PointerEventData eventData)
    {
        base.OnDrag(eventData);
        if (this.bgItem == null) { return; }

        if (GuideMgr.Instance.IsGuideById(EGuideId.ID_10003) || GuideMgr.Instance.IsGuideById(EGuideId.ID_10004))
        {
            if (!this.bgItem.itemData.IsMy(GuideEnum.rolePos))
            {
                this.OnResetRoles();
                this.OnReset();
            }
        }

    }
    public override void OnEndDrag(PointerEventData eventData)
    {
        if (!this.isDrag)
        {
            return;
        }
        if (!GuideMgr.Instance.IsGuideById(EGuideId.ID_10003) && !GuideMgr.Instance.IsGuideById(EGuideId.ID_10004))
        {
            // this.OnResetRoles();
            // this.OnReset();
            base.OnEndDrag(eventData);
            return;
        }

        Debug.Log("----拖动结束");
        // throw new System.NotImplementedException();
        Vector3 vector3 = this.GetMousePosition();
        // vector3.y += this.moveChangeY;
        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(vector3);
        RaycastHit hit;
        // if (Physics.Raycast(ray, out hit))
        // if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        FightBgItem selectRole = null;

        FightBgItem solider = this.bgItem;
        bool flag = false;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
        {
            FightBgItem role = hit.collider.gameObject.GetComponent<FightBgItem>();
            if (role != null && role.itemData.camp == ERoleCamp.A)
            {
                if (!role.itemData.IsMy(GuideEnum.cardPos))
                {
                    this.OnResetRoles();
                    this.OnReset();
                    return;
                }

            }
        }
        base.OnEndDrag(eventData);
        GuideMgr.Instance.OnFinish(GuideMgr.Instance.data.itemData);
    }
}