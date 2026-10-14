using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 将拖拽入口放在士兵身上：任意士兵被拖拽 => 视为所在小队被拖拽
/// 拖拽结算/奇遇触发逻辑仍然复用 FightBgItemDrag
/// </summary>
public class SquadDragOnSolider : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Solider solider;
    private FightBgItemDrag dragCtrl;

    private void Awake()
    {
        this.solider = this.GetComponent<Solider>();

        // 确保能被 PhysicsRaycaster 命中（部分预制体可能没有Collider）
        // 这里尽量保守：只有在完全没有 Collider 时才补一个触发器
        if (this.GetComponentInChildren<Collider>() == null)
        {
            var box = this.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.6f, 0.6f, 0.6f);
            box.center = Vector3.zero;
        }
    }

    private FightBgItemDrag GetDragCtrl()
    {
        if (this.dragCtrl != null)
        {
            return this.dragCtrl;
        }
        // FightBgCenter 会挂 FightBgItemDrag 或 GuideFightBgItemDrag（继承自 FightBgItemDrag）
        this.dragCtrl = Object.FindObjectOfType<FightBgItemDrag>();
        return this.dragCtrl;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (this.solider == null || this.solider.Camp != ERoleCamp.A)
        {
            return;
        }

        var ctrl = this.GetDragCtrl();
        if (ctrl == null)
        {
            return;
        }
        ctrl.TryBeginDragBySolider(this.solider);
    }

    public void OnDrag(PointerEventData eventData)
    {
        var ctrl = this.GetDragCtrl();
        if (ctrl == null)
        {
            return;
        }
        ctrl.OnDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        var ctrl = this.GetDragCtrl();
        if (ctrl == null)
        {
            return;
        }
        ctrl.OnEndDrag(eventData);
    }
}

