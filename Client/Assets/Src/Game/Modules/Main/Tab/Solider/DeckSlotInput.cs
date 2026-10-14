using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 编辑队伍界面的候选槽位点击代理。
/// 缩放卡牌的根 Button 尺寸可能越过自身 Grid 槽位，此代理只接受槽位范围内的
/// 点击并转交 ChangeSoliderView 处理选中逻辑。
/// </summary>
public sealed class DeckSlotInput : MonoBehaviour, IPointerClickHandler
{
    private ChangeSoliderView view;
    private MainSoliderItem item;
    private RectTransform slotRect;
    private int slotIndex;

    public void Bind(ChangeSoliderView value, MainSoliderItem valueItem, int valueSlotIndex)
    {
        this.view = value;
        this.item = valueItem;
        this.slotIndex = valueSlotIndex;
        this.slotRect = this.transform.parent as RectTransform;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (this.view == null || this.item == null || !this.item.gameObject.activeInHierarchy) return;
        if (this.slotRect != null
            && !RectTransformUtility.RectangleContainsScreenPoint(this.slotRect, eventData.position, eventData.pressEventCamera))
        {
            return;
        }
        this.view.OnDeckSlotClick(this.slotIndex);
    }
}
