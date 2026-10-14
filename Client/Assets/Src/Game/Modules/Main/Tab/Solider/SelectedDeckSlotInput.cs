using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 缩放卡牌的根 Button 尺寸仍是原始卡牌尺寸，可能越过自己的 Grid 槽位。
/// 此代理只接受所属槽位内的普通点击，再转交到卡牌详情处理链路。
/// </summary>
public sealed class SelectedDeckSlotInput : MonoBehaviour, IPointerClickHandler
{
    private MainSoliderItem item;
    private RectTransform slotRect;

    public void Bind(MainSoliderItem value, RectTransform valueSlotRect)
    {
        this.item = value;
        this.slotRect = valueSlotRect;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!this.IsValidSlotPointer(eventData) || this.IsUpgradePointer(eventData)) return;
        this.item.OnSelectedDeckSlotClick();
    }

    private bool IsValidSlotPointer(PointerEventData eventData)
    {
        return this.item != null && this.item.gameObject.activeInHierarchy && this.slotRect != null
            && RectTransformUtility.RectangleContainsScreenPoint(this.slotRect, eventData.position, eventData.pressEventCamera);
    }

    private bool IsUpgradePointer(PointerEventData eventData)
    {
        GameObject hit = eventData.pointerPressRaycast.gameObject ?? eventData.pointerCurrentRaycast.gameObject;
        return hit != null && this.item != null && this.item.IsSelectedDeckUpgradeTarget(hit.transform);
    }

}
