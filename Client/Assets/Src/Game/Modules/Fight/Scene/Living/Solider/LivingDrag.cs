using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// 
/// 长工
/// 2025-11-04 15:16
/// </summary>
public class LivingDrag : BaseUI, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    private bool isDrag = false;
    //
    private Vector3 initPos;
    //
    private Solider solider;
    private float moveChangeY = 10;

    public override void Init()
    {
        base.Init();
        this.solider = this.transform.GetComponent<Solider>();
        this.moveChangeY = PlayerMgr.Instance.GetGlobalVal(1000006) * GameConfig.Instance.uiSizeY;

    }
    public override void Show()
    {
        base.Show();
        this.isDrag = false;
    }
    public override void Hide()
    {
        base.Hide();
        this.OnEndDrag(null);
    }
    public virtual void OnEndDrag(PointerEventData eventData)
    {
        if (!this.isDrag)
        {
            return;
        }

        Debug.Log("----拖动结束");
        // throw new System.NotImplementedException();
        Vector3 vector3 = Input.mousePosition;
        vector3.y += this.moveChangeY;
        Ray ray = GameUI.Instance.mainCamera.ScreenPointToRay(vector3);
        RaycastHit hit;
        // if (Physics.Raycast(ray, out hit))
        // if (Physics.Raycast(ray, out hit, Mathf.Infinity))
        Solider selectRole = null;

        Solider solider = this.solider;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.RoleLM))
        {
            Solider role = hit.collider.gameObject.GetComponent<Solider>();
            if (role != null && role.Camp == ERoleCamp.A)
            {
                selectRole = role;
                // Debug.Log("命中物体2: " + hit.collider.gameObject.name + "== targetType=" + targetType);
            }
        }
        bool flag = false;
        if (selectRole == null)
        {
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.MapLM))
            {
                FightBgItem item = hit.collider.gameObject.GetComponent<FightBgItem>();
                if (item != null && item.itemData.IsEmpty() == false && item.itemData.camp == ERoleCamp.A)
                {
                    solider.ItemData.SetBgItemData(item.itemData);
                    // selectRole = role;
                    this.transform.position = item.itemData.GetPoint();
                    // Debug.Log("命中物体2: " + hit.collider.gameObject.name);
                    // return;
                    flag = true;
                }

            }
        }
        else
        {//合成
            if (SoliderMgr.Instance.CanUpSolider(selectRole.ItemData.Ref)
            && solider.ItemData.Ref.soliderType == selectRole.ItemData.Ref.soliderType
            && solider.ItemData.Ref.level == selectRole.ItemData.Ref.level
            )
            {
                EnemyMgr.Instance.OnRemoveData(solider.ItemData);
                FightMgr.Instance.data.skillData.OnUpgradeSoliderData(selectRole.ItemData);
                SoliderMgr.Instance.OnUpdataSolider(selectRole);

                SoliderMgr.Instance.OnRemoveSolider(solider);
                return;
            }
        }
        if (!flag)
        // if (!Physics.Raycast(ray, out hit, Mathf.Infinity, FightEnum.SoliderRangeALM))
        {
            this.transform.position = this.initPos;
        }

        isDrag = false;
        FunctionUtils.SetLayer(this.gameObject, FightEnum.Role);
        solider.OnChangeOrder();
        solider.ItemData.currPos = this.transform.position;


        //开始拖动
        // if (UpCall != null)
        // {
        //     UpCall(transform, eventData);
        // }
    }

    public virtual void OnBeginDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();

        Debug.Log("----开始拖动");
        isDrag = true;
        FunctionUtils.SetLayer(this.gameObject, FightEnum.DragRole);
        // 拖拽态需要永远在最前：使用统一常量，避免与角色层级范围冲突
        this.transform.GetComponentInChildren<SortingGroup>().sortingOrder = FightEnum.OrdeDragRole;
        this.initPos = this.transform.position;

        //开始拖动
        // startDragHorizontal = rect.horizontalNormalizedPosition;  //horizontalNormalizedPosition这个参数是scrollRect滑动期间变化的x坐标值，在（0， 1）之间
        // eventData.
        // this.startDragVec = Input.mousePosition;
    }

    public virtual void OnDrag(PointerEventData eventData)
    {
        // throw new System.NotImplementedException();
        if (!isDrag)
        {
            return;
        }
        // Vector3 vector3 = Input.mousePosition;

        Vector3 pos = Input.mousePosition;
        pos.y += this.moveChangeY;

        // pos.z = 10;
        // pos = Camera.main.ScreenToWorldPoint( pos);

        pos = Vector3Utils.UIToScenesPoint(pos);
        pos.z -= 0.1f;
        // pos.z = 0;
        // float scale = 10 / (pos.z + 10);
        // Vector3 newPos = new Vector3(
        //     pos.x * scale,
        //     pos.y * scale,
        //     0
        // );

        this.transform.position = pos;

        // if (MoveCall != null)
        // {
        //     MoveCall(transform, eventData);
        // }
    }

}